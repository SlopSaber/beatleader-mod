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

        public static readonly Material UINoGlowRoundEdgeMaterial = Resources
            .FindObjectsOfTypeAll<Material>()
            .First(static x => x.name == "UINoGlowRoundEdge");
        
        public static readonly Material UINoGlowAdditiveMaterial = Resources
            .FindObjectsOfTypeAll<Material>()
            .First(static x => x.name == "UINoGlowAdditive");

        public static readonly Material UINoGlowMaterial = Resources
            .FindObjectsOfTypeAll<Material>()
            .First(static x => x.name == "UINoGlow");

        public static readonly Material UIFogBackgroundMaterial = Resources
            .FindObjectsOfTypeAll<Material>()
            .First(static x => x.name == "UIFogBG");

#if LEGATO_BEFORE_MULTIPLAYER
        public static readonly Material UIFontMaterial = GetResource<TMPro.TMP_FontAsset>("Teko-Medium SDF No Glow").material;
#else
        public static readonly Material UIFontMaterial = Resources
            .FindObjectsOfTypeAll<Material>()
            .Where(static x => x.name == "Teko-Medium SDF Curved Softer")
            .First(static x => x.mainTexture.name == "Teko-Medium SDF Atlas");
#endif

        public static readonly Signal ClickSignal = Resources
            .FindObjectsOfTypeAll<Signal>()
            .First(static x => x.name == "TableCellWasPressed");

        [Obsolete("This field is obsolete, use Sprites.RoundRect instead")]
        public static readonly Sprite RoundRectSprite =
#if LEGATO_BEFORE_MULTIPLAYER
            GetResource<Sprite>("RoundRectNormal");
#else
            GetResource<Sprite>("RoundRect10");
#endif

        private static T GetResource<T>(string name) where T : Object {
            return GetResource<T>(x => x.name == name);
        }

        private static T GetResource<T>(Func<T, bool> predicate) where T : Object {
            return Resources.FindObjectsOfTypeAll<T>().First(predicate);
        }
    }
}
