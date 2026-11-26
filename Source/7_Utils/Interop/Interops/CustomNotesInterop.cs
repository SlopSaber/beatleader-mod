using BeatLeader.Attributes;
using BeatLeader.Utils;
using System;
using System.Reflection;

namespace BeatLeader.Interop {
    [PluginInterop("CustomNotes")]
    internal static class CustomNotesInterop {
        #region Init

        [PluginType("CustomNotes.Components.CustomNoteController")]
        private static readonly Type _customNoteControllerType;

        [PluginType("CustomNotes.Components.CustomBombController")]
        private static readonly Type _customBombControllerType;

#if !LEGATO_BEFORE_MULTIPLAYER
        [PluginType("CustomNotes.Components.CustomBurstSliderController")]
        private static readonly Type _customSliderControllerType;
#endif

        [PluginState]
        private static readonly bool _isInitialized;

        private static MethodInfo _missNoteControllerMethod;
#if !LEGATO_BEFORE_MULTIPLAYER
        private static MethodInfo _missSliderControllerMethod;
#endif
        private static MethodInfo _finishBombControllerMethod;
        private static FieldInfo _bombControllerContainerField;

        [InteropEntry]
        private static void Init() {
            _missNoteControllerMethod = _customNoteControllerType
                .GetMethod("HandleNoteControllerNoteWasMissed", ReflectionUtils.DefaultFlags);
#if !LEGATO_BEFORE_MULTIPLAYER
            _missSliderControllerMethod = _customSliderControllerType
                .GetMethod("HandleNoteControllerNoteWasMissed", ReflectionUtils.DefaultFlags);
#endif
            _finishBombControllerMethod = _customBombControllerType
                .GetMethod("DidFinish", ReflectionUtils.DefaultFlags);
            _bombControllerContainerField = _customBombControllerType
                .GetField("siraContainer", ReflectionUtils.DefaultFlags);
        }

        #endregion

        #region Despawn

        public static bool TryDespawnCustomObject(NoteController controller) {
            if (!_isInitialized) return false;
            try {
                switch (controller) {
                    case GameNoteController:
                        DespawnCustomNote(controller);
                        break;
                    case BombNoteController:
                        // I don't know why it's needed, but it throws exception with new custom notes. @nsgolova 
                        // DespawnCustomBomb(controller);
                        break;
#if !LEGATO_BEFORE_MULTIPLAYER
                    case BurstSliderGameNoteController:
                        DespawnCustomSlider(controller);
                        break;
#endif
                }
                return true;
            } catch (Exception ex) {
                Plugin.Log.Error("Failed to despawn custom note \r\n" + ex);
                return false;
            }
        }

        private static void DespawnCustomNote(NoteController controller) {
            var component = controller.GetComponent(_customNoteControllerType);
            if (component == null) return;
            _missNoteControllerMethod.Invoke(component, new object[] { controller });
        }
        private static void DespawnCustomBomb(NoteController controller) {
            var component = controller.GetComponent(_customBombControllerType);
            if (component == null || _bombControllerContainerField.GetValue(component) == null) return;
            _finishBombControllerMethod.Invoke(component, null);
        }
#if !LEGATO_BEFORE_MULTIPLAYER
        private static void DespawnCustomSlider(NoteController controller) {
            var component = controller.GetComponent(_customSliderControllerType);
            if (component == null) return;
            _missSliderControllerMethod.Invoke(component, new object[] { controller });
        }
#endif

        #endregion
    }
}
