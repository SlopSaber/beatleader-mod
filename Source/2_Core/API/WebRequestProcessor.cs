using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using BeatLeader.API;
using BeatLeader.Models;
using BeatLeader.Utils;

namespace BeatLeader.WebRequests {
    internal delegate Task<HttpResponseMessage?> SendRequestDelegate(HttpRequestMessage request, CancellationToken token);

    internal class WebRequestProcessor<T> : IWebRequest<T>, IIoOperationDescriptor, IDisposable {
        public WebRequestProcessor(
            SendRequestDelegate sendCallback,
            HttpRequestMessage requestMessage,
            WebRequestParams requestParams,
            IWebRequestResponseParser<T>? requestResponseParser,
            CancellationToken token
        ) {
            if (requestParams.RetryCount == 0) ValidateHttpMessage(requestMessage);
            _sendCallback = sendCallback;
            _requestMessage = requestMessage;
            RequestParams = requestParams;
            _requestResponseParser = requestResponseParser;

            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token);
            _cancellationToken = _cancellationTokenSource.Token;

            _requestTask = SendWebRequest(sendCallback, _cancellationToken);
            _processTask = ProcessWebRequest(_cancellationToken);
        }

        public T? Result { get; private set; }

        private readonly IWebRequestResponseParser<T>? _requestResponseParser;

        protected async Task<RequestState?> ProcessResponse(
            HttpResponseMessage message,
            CancellationToken token
        ) {
            Headers = message.Content.Headers;
            var contentLength = message.Content.Headers.ContentLength;

            byte[] contentBuffer;
            if (contentLength == 0) {
                contentBuffer = Array.Empty<byte>();
            } else {
                if (token.IsCancellationRequested) return RequestState.Failed;
                contentBuffer = await Task.Run(() => DownloadContent(message.Content, token));
            }
            if (token.IsCancellationRequested) return RequestState.Failed;
            if (_requestResponseParser != null) {
                Result = await Task.Run(() => _requestResponseParser.ParseResponse(contentBuffer), token);
            }
            return RequestState.Finished;
        }

        private async Task<byte[]> DownloadContent(
            HttpContent content,
            CancellationToken token
        ) {
            _treatReceivedProgressAsDownload = true;

            var descriptor = (IIoOperationDescriptor)this;
            var knownLength = content.Headers.ContentLength;
            if (knownLength != null) {
                descriptor.ContentSize = knownLength.Value;
                return await TransferContent(content, descriptor, knownLength.Value, token);
            }

            using var stream = await content.ReadAsStreamAsync();
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream, 81920, token);
            return memoryStream.ToArray();
        }

        private static async Task<byte[]> TransferContent(
            HttpContent content,
            IIoOperationDescriptor descriptor,
            long totalBytes,
            CancellationToken token
        ) {
            using var stream = await content.ReadAsStreamAsync();
            using var memoryStream = new MemoryStream();
            await StreamUtils.CopyToByBufferAsync(stream, memoryStream, descriptor, totalBytes, token);
            return memoryStream.ToArray();
        }

        

        #region Validation

        private void ValidateHttpMessage(HttpRequestMessage requestMessage) {
            var content = requestMessage.Content;
            if (content is null) return;
            requestMessage.Content = new HttpContentWithProgress(content, this);
        }

        #endregion

        #region Request Progress

        public float DownloadProgress => _downloadProgress;
        public float OverallProgress => (UploadProgress + DownloadProgress) / 2;

        private bool _treatReceivedProgressAsDownload;
        private float _downloadProgress;

        protected void OnProgressChanged(float progress) {
            if (_treatReceivedProgressAsDownload) {
                _downloadProgress = progress;
            } else {
                UploadProgress = progress;
            }
        }

        protected long AdjustBufferSize(long size) {
            if (_treatReceivedProgressAsDownload) {
                return (long)(size / RequestParams.DownloadTrackingPrecision);
            } else {
                return (long)(size / RequestParams.UploadTrackingPrecision);
            }
        }

        public float UploadProgress {
            get => _uploadProgress;
            private set {
                _uploadProgress = value;
                InvokeProgressEvent();
            }
        }

        private float _uploadProgress;

        #endregion

        #region Request State

        public RequestState RequestState {
            get => _requestState;
            protected set {
                _requestState = value;
                InvokeStateEvent();
            }
        }

        public HttpStatusCode RequestStatusCode { get; private set; }
        public string? FailReason { get; private set; }

        private RequestState _requestState = RequestState.Uninitialized;

        public async Task<IWebRequest<T>> Join() {
            await _processTask;
            return this;
        }

        public void Cancel() {
            _cancellationTokenSource.Cancel();
        }

        public int RetryAttempt = 0;

        #endregion

        #region Request Events

        public event WebRequestStateChangedDelegate<IWebRequest<T>>? StateChangedEvent;
        public event WebRequestProgressChangedDelegate<IWebRequest<T>>? ProgressChangedEvent;

        private void InvokeStateEvent() {
            StateChangedEvent?.Invoke(this, RequestState, FailReason);
        }

        private void InvokeProgressEvent() {
            ProgressChangedEvent?.Invoke(this, DownloadProgress, UploadProgress, OverallProgress);
        }

        #endregion

        #region SendWebRequest

        private async Task<HttpResponseMessage?> SendWebRequest(SendRequestDelegate sendCallback, CancellationToken token) {
            var timeout = RequestParams.TimeoutSeconds;
            using var timeoutTokenSource = GetTimeoutTokenSource(TimeSpan.FromSeconds(timeout), token);
            var linkedToken = timeoutTokenSource?.Token ?? token;
            try {
                if (RequestParams.RetryCount == 0
#if BEAT_SABER_1_11_1
                    && !CanRetryLegacyRead
#endif
                ) {
                    return await sendCallback(_requestMessage, linkedToken);
                }

                // HttpClient permits each message to be sent only once. Keep the
                // original as a template and replay a buffered body for each attempt.
                using var attempt = new HttpRequestMessage(_requestMessage.Method, _requestMessage.RequestUri) {
                    Version = _requestMessage.Version
                };
                foreach (var header in _requestMessage.Headers) {
                    attempt.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
                foreach (var property in _requestMessage.Properties) {
                    attempt.Properties[property.Key] = property.Value;
                }
                if (_requestMessage.Content != null) {
                    _retryBody ??= await _requestMessage.Content.ReadAsByteArrayAsync();
                    linkedToken.ThrowIfCancellationRequested();
                    attempt.Content = new ByteArrayContent(_retryBody);
                    foreach (var header in _requestMessage.Content.Headers) {
                        attempt.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                    ValidateHttpMessage(attempt);
                }
                return await sendCallback(attempt, linkedToken);
            } catch (OperationCanceledException) when (!token.IsCancellationRequested) {
                throw new TimeoutException($"The request has failed after {timeout}s");
            } catch (WebException ex) when (
                !token.IsCancellationRequested &&
                ex.Status == WebExceptionStatus.RequestCanceled
            ) {
                throw new TimeoutException($"The request has failed after {timeout}s");
            }
        }

        private static CancellationTokenSource? GetTimeoutTokenSource(TimeSpan timeout, CancellationToken cancellationToken) {
            if (timeout == Timeout.InfiniteTimeSpan) return null;
            var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(timeout);
            return cts;
        }

        #endregion

        #region ProcessWebRequest

        protected WebRequestParams RequestParams { get; }

        private Task<HttpResponseMessage?> _requestTask;
        private readonly HttpRequestMessage _requestMessage;
#if BEAT_SABER_1_11_1
        private bool CanRetryLegacyRead => _requestMessage.Content == null &&
            (_requestMessage.Method == HttpMethod.Get || _requestMessage.Method == HttpMethod.Head);
#endif
        private byte[]? _retryBody;
        private readonly SendRequestDelegate _sendCallback;
        private readonly Task _processTask;
        
        private readonly CancellationToken _cancellationToken;
        private readonly CancellationTokenSource _cancellationTokenSource;

        private async Task ProcessWebRequest(CancellationToken token) {
            HttpResponseMessage? result = null;
            try {
                Plugin.Log.Debug($"[Request({_requestTask.GetHashCode()})]: {_requestMessage.RequestUri}");

                RequestState = RequestState.Started;
                result = await _requestTask;
                if (_requestTask.IsFaulted || result is null) {
                    if (RetryAttempt < RequestParams.RetryCount) {
                        await Retry();
                        return;
                    } else {
                        throw _requestTask.Exception ?? new Exception("Request task faulted for unknown reason");
                    }
                }

                UploadProgress = 1;
                RequestStatusCode = result.StatusCode;
                if (result.IsSuccessStatusCode) {
                    var newState = await ProcessResponse(result, token);

                    RequestState = newState ?? RequestState.Finished;

                    Plugin.Log.Debug($"[Request({_requestTask.GetHashCode()})] Status code: {RequestStatusCode}");
                } else {
                    await ProcessFailure(result, null);
                }
#if BEAT_SABER_1_11_1
            } catch (HttpRequestException ex) when (
                CanRetryLegacyRead && RetryAttempt == 0 && !token.IsCancellationRequested &&
                ex.InnerException is WebException {
                    Status: WebExceptionStatus.SendFailure,
                    InnerException: ObjectDisposedException
                }
            ) {
                await Retry();
                return;
#endif
            } catch (Exception ex) {
                await ProcessFailure(null, ex);
            } finally {
                result?.Dispose();   // important
                _requestMessage.Dispose();
            }

            Dispose();
        }

        private async Task ProcessFailure(HttpResponseMessage? httpResponse, Exception? ex) {
            if (ex != null) {
                if (ex is OperationCanceledException && _cancellationToken.IsCancellationRequested) {
                    FailReason = "Request cancelled";
                    Plugin.Log.Debug($"[Request({_requestTask.GetHashCode()})] Cancelled");
                } else {
                    FailReason = "Exception occurred, please report on Discord";
                    Plugin.Log.Error($"[Request({_requestTask.GetHashCode()})] Exception: {ex}");
                }
                RequestState = RequestState.Failed;
            } else if (httpResponse != null) {
                NetworkingUtils.GetRequestFailReason(httpResponse, out string failReason, out bool shouldRetry);

                if (shouldRetry && RetryAttempt < RequestParams.RetryCount) {
                    await Retry();
                    return;
                } else {
                    FailReason = failReason;
                    if (httpResponse.StatusCode == HttpStatusCode.NotFound) {
                        Plugin.Log.Debug($"[Request({_requestTask.GetHashCode()})] Fail reason: {failReason}");
                    } else {
                        Plugin.Log.Warn($"[Request({_requestTask.GetHashCode()})] HTTP {(int)httpResponse.StatusCode}: {failReason}");
                    }
                    RequestState = RequestState.Failed;
                }
            }
        }

        private async Task Retry() {
            RetryAttempt++;

            _requestTask = SendWebRequest(_sendCallback, _cancellationToken);
            await ProcessWebRequest(_cancellationToken);
        }

        #endregion

        #region IO Buffer

        private static readonly List<byte[]> bufferPool = new();

        byte[] IIoOperationDescriptor.Buffer {
            get => _buffer ?? throw new InvalidOperationException("Unable to access buffer");
        }

        long IIoOperationDescriptor.ContentSize {
            set => ReloadBuffer(value);
        }

        public HttpContentHeaders? Headers { get; private set; }

        private byte[]? _buffer;

        private void ReloadBuffer(long size) {
            lock (bufferPool) {
                ReleaseBufferIfNeeded();
                size = AdjustBufferSize(size);
                var buffer = bufferPool.FirstOrDefault(x => x.LongLength >= size);
                if (buffer is not null) {
                    bufferPool.Remove(buffer);
                } else {
                    buffer = new byte[size];
                }
                _buffer = buffer;
            }
        }

        private void ReleaseBufferIfNeeded() {
            lock (bufferPool) {
                if (_buffer is null) return;
                bufferPool.Add(_buffer);
                _buffer = null;
            }
        }

        public void Dispose() => ReleaseBufferIfNeeded();

        #endregion

        #region IO Progress

        void IIoOperationDescriptor.OnProgressChanged(long bytesRead, long totalBytes) {
            var progress = bytesRead / (float)totalBytes;
            OnProgressChanged(progress);
        }

        #endregion
    }
}
