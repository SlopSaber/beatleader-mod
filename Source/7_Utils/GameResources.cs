using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BeatLeader {
    internal static class GameResources {
        public static class Sprites {
#if LEGATO_BEFORE_MULTIPLAYER
            public static readonly Sprite? SearchIcon = Resources.FindObjectsOfTypeAll<Sprite>()
                .FirstOrDefault(static sprite => sprite.name == "SearchIcon");
            public static readonly Sprite? FilterIcon = Resources.FindObjectsOfTypeAll<Sprite>()
                .FirstOrDefault(static sprite => sprite.name == "FilterIcon");
            public static readonly Sprite LoadingIndicator = GetResource<Sprite>("LoadingIndicator");
#else
            public static readonly Sprite SearchIcon = GetResource<Sprite>("SearchIcon");

            public static readonly Sprite FilterIcon = GetResource<Sprite>("FilterIcon");
#endif
            
            public static readonly Sprite EditIcon = GetResource<Sprite>("EditIcon");
            
            public static readonly Sprite ArrowIcon = GetResource<Sprite>("ArrowIcon");
            
#if LEGATO_BEFORE_MULTIPLAYER
            public static readonly Sprite Caret = GetResource<Sprite>("WhitePixel");
            public static readonly Sprite VerticalRoundRect = GetResource<Sprite>("RoundRectSmall");
            public static readonly Sprite RoundRect = GetResource<Sprite>("RoundRectNormal");
            public static readonly Sprite Circle = GetResource<Sprite>("FullCircle128");
#else
            public static readonly Sprite Caret = GetResource<Sprite>("Caret");

            public static readonly Sprite VerticalRoundRect = GetResource<Sprite>("VerticalRoundRect8");
            
            public static readonly Sprite RoundRect = GetResource<Sprite>("RoundRect10");
            
            public static readonly Sprite Circle = GetResource<Sprite>("FullCircle64");
#endif
        }

        public static Material UINoGlowRoundEdgeMaterial => Materials.NoGlowRoundEdge;
        public static Material UINoGlowAdditiveMaterial => Materials.NoGlowAdditive;
        public static Material UINoGlowMaterial => Materials.NoGlow;
        public static Material UIFogBackgroundMaterial => Materials.FogBackground;
        public static Material UIFontMaterial => Materials.Font;

        private static class Materials {
            internal static readonly Material NoGlowRoundEdge;
            internal static readonly Material NoGlowAdditive;
            internal static readonly Material NoGlow;
            internal static readonly Material FogBackground;
            internal static readonly Material Font;

            static Materials() {
                var materials = Resources.FindObjectsOfTypeAll<Material>();
                NoGlowRoundEdge = materials.First(static x => x.name == "UINoGlowRoundEdge");
                NoGlowAdditive = materials.First(static x => x.name == "UINoGlowAdditive");
                NoGlow = materials.First(static x => x.name == "UINoGlow");
                FogBackground = materials.First(static x => x.name == "UIFogBG");
#if LEGATO_BEFORE_MULTIPLAYER
                Font = GetResource<TMPro.TMP_FontAsset>("Teko-Medium SDF No Glow").material;
#else
                Font = materials.First(static x => x.name == "Teko-Medium SDF Curved Softer"
                    && x.mainTexture != null && x.mainTexture.name == "Teko-Medium SDF Atlas");
#endif
            }
        }

        private static readonly Lazy<Signal> TableClick = new(() => GetResource<Signal>("TableCellWasPressed"));
        public static Signal ClickSignal => TableClick.Value;

        private static readonly Lazy<Sprite> LegacyRoundRect = new(() => GetResource<Sprite>(
#if LEGATO_BEFORE_MULTIPLAYER
            "RoundRectNormal"
#else
            "RoundRect10"
#endif
        ));
        [Obsolete("Use Sprites.RoundRect instead")]
        public static Sprite RoundRectSprite => LegacyRoundRect.Value;

        private static T GetResource<T>(string name) where T : Object {
            return GetResource<T>(x => x.name == name);
        }

        private static T GetResource<T>(Func<T, bool> predicate) where T : Object {
            return Resources.FindObjectsOfTypeAll<T>().First(predicate);
        }
    }
}
