using System.Net.Http;
using BeatLeader.Models;
using BeatLeader.Utils;
using BeatLeader.WebRequests;

namespace BeatLeader.API {
    public class NewsRequest : PersistentSingletonWebRequestBase<NewsRequest, Paged<NewsPost>, JsonResponseParser<Paged<NewsPost>>> {
        private static string Url => $"{BLConstants.BEATLEADER_API_URL}/mod/news";

        public static void SendRequest() {
            SendRet(Url, HttpMethod.Get);
        }

        internal static IWebRequest<Paged<NewsPost>> Fetch() =>
            WebRequestFactory.Send(
                () => CreateAndValidateRequestMessage(Url, HttpMethod.Get),
                new JsonResponseParser<Paged<NewsPost>>());
    }
}
