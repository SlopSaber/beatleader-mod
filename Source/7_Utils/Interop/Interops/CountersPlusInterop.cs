using BeatLeader.Attributes;
using BeatLeader.Utils;
using System;
using System.Reflection;
using JetBrains.Annotations;
using TMPro;

namespace BeatLeader.Interop {
    [PluginInterop("Counters+")]
    internal class CountersPlusInterop {
        [PluginType("CountersPlus.Counters.MissedCounter"), UsedImplicitly]
        private static Type _missedCounterType = null!;

        [PluginState, UsedImplicitly]
        private static bool _isInitialized;

        private static HarmonyPatchDescriptor _missedCounterInitDescriptor = null!;
        private static HarmonyAutoPatch _missedCounterInitPatch = null!;
        private static MethodInfo _missedCounterNoteCutMtd = null!;
        private static FieldInfo _missedCounterNotesMissedTextFld = null!;
        private static FieldInfo _missedCounterNotesMissedFld = null!;
        private static object? _missedCounterObj;
#if LEGATO_BEFORE_MULTIPLAYER
        private static MethodInfo _missedCounterNoteMissMtd = null!;
        private static HarmonyAutoPatch _nativeCutFilter = null!;
        private static HarmonyAutoPatch _nativeMissFilter = null!;
        private static bool _replayCounterActive;
        private static bool _dispatchingReplayNote;
#endif

        [InteropEntry]
        private static void Init() {
            _missedCounterInitDescriptor = new(_missedCounterType
                    .GetMethod("CounterInit", ReflectionUtils.DefaultFlags)!, postfix:
                typeof(CountersPlusInterop).GetMethod(nameof(
                    MissedCounterInitPostfix), ReflectionUtils.StaticFlags));
            _missedCounterNotesMissedFld = _missedCounterType
                .GetField("notesMissed", ReflectionUtils.DefaultFlags)!;
            _missedCounterNotesMissedTextFld = _missedCounterType
                .GetField("counter", ReflectionUtils.DefaultFlags)!;
            _missedCounterNoteCutMtd = _missedCounterType
                .GetMethod("OnNoteCut", ReflectionUtils.DefaultFlags)!;
            _missedCounterInitPatch = new(_missedCounterInitDescriptor);
#if LEGATO_BEFORE_MULTIPLAYER
            _missedCounterNoteMissMtd = _missedCounterType.GetMethod("OnNoteMiss", ReflectionUtils.DefaultFlags)!;
            var filter = typeof(CountersPlusInterop).GetMethod(nameof(AllowNativeMissedCounter), ReflectionUtils.StaticFlags);
            _nativeCutFilter = new(new HarmonyPatchDescriptor(_missedCounterNoteCutMtd, prefix: filter));
            _nativeMissFilter = new(new HarmonyPatchDescriptor(_missedCounterNoteMissMtd, prefix: filter));
#endif
        }

        public static void ResetMissedCounter() {
            InteractMissedCounter(static x => {
                _missedCounterNotesMissedFld.SetValue(x, 0);
                var text = ((TMP_Text)_missedCounterNotesMissedTextFld
                    .GetValue(_missedCounterObj)).text = 0.ToString();
            });
        }

#if LEGATO_BEFORE_MULTIPLAYER
        internal static void SetReplayCounterActive(bool active) => _replayCounterActive = active;

        private static bool AllowNativeMissedCounter() => !_replayCounterActive || _dispatchingReplayNote;

        internal static void HandleLegacyReplayNote(NoteData data, NoteCutInfo? info) {
            InteractMissedCounter(counter => {
                _dispatchingReplayNote = true;
                try {
                    if (info == null) {
                        _missedCounterNoteMissMtd.Invoke(counter, new object[] { data });
                    } else {
                        _missedCounterNoteCutMtd.Invoke(counter, new object[] { data, info });
                    }
                } finally {
                    _dispatchingReplayNote = false;
                }
            });
        }
#else
        public static void HandleMissedCounterNoteWasCut(NoteCutInfo cutInfo) {
            InteractMissedCounter(x => {
                _missedCounterNoteCutMtd.Invoke(x,
                    new object[] { cutInfo.noteData, cutInfo });
            });
        }
#endif

        private static void InteractMissedCounter(Action<object> callback) {
            if (!_isInitialized) return;
            try {
                if (_missedCounterObj == null) return;
                callback(_missedCounterObj);
            } catch (Exception ex) {
                Plugin.Log.Error("Failed to interact missed counter: " + ex);
            }
        }

        private static void MissedCounterInitPostfix(object __instance) {
            _missedCounterObj = __instance;
        }
    }
}
