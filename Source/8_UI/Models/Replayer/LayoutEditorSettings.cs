using System.Collections.Generic;
using System.Linq;
using BeatLeader.Components;
using BeatLeader.Utils;
using JetBrains.Annotations;
using UnityEngine;

namespace BeatLeader.Models {
    [PublicAPI]
    public class LayoutEditorSettings {
        public SerializableVector2 ReferenceResolution { get; set; }
        public float ReferenceScaleFactor { get; set; }
        public Dictionary<string, LayoutData> ComponentData { get; set; } = new();

        public void Migrate(Vector2 resolution, float scaleFactor) {
            if (ReferenceResolution == resolution && ReferenceScaleFactor == scaleFactor) {
                return;
            }

            if (ReferenceScaleFactor > 0f && ReferenceResolution.x > 0f && ReferenceResolution.y > 0f) {
                var delta = (resolution / scaleFactor - (Vector2)ReferenceResolution / ReferenceScaleFactor) / 2f;
                if (delta != Vector2.zero) {
                    foreach (var pair in ComponentData.ToArray()) {
                        ComponentData[pair.Key] = Reposition(pair.Value, delta);
                    }
                }
            }
            
            ReferenceResolution = resolution;
            ReferenceScaleFactor = scaleFactor;
        }

        internal static LayoutData Reposition(LayoutData data, Vector2 halfSizeChange) {
            data.position += halfSizeChange * Sign(data.position);
            return data;
        }

        private static Vector2 Sign(Vector2 vec) {
            return new Vector2(SignOrZero(vec.x), SignOrZero(vec.y));
        }

        private static float SignOrZero(float val) {
            return val == 0 ? 0 : Mathf.Sign(val);
        }
    }
}
