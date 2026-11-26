#if LEGATO_BEFORE_MULTIPLAYER
using UnityEngine;
using UnityEngine.UI;

namespace BeatLeader {
    internal sealed class LegacyLeaderboardHeaderGradient : BaseMeshEffect {
        internal Color First { get; private set; }
        internal Color Second { get; private set; }

        internal void SetColors(Color first, Color second) {
            First = first;
            Second = second;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertices) {
            if (!IsActive()) return;
            var rect = graphic.rectTransform.rect;
            UIVertex vertex = default;
            for (var index = 0; index < vertices.currentVertCount; index++) {
                vertices.PopulateUIVertex(ref vertex, index);
                var t = Mathf.InverseLerp(rect.xMin, rect.xMax, vertex.position.x);
                vertex.color = Color.Lerp(First, Second, t);
                vertices.SetUIVertex(vertex, index);
            }
        }
    }
}
#endif
