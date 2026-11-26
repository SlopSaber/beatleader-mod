using System;
using System.Collections.Generic;
using BeatLeader.Models;
using BeatLeader.Utils;
using HarmonyLib;
using JetBrains.Annotations;

using TMPro;
using UnityEngine;
using ModifiersCore;

namespace BeatLeader {
    [HarmonyPatch(typeof(GameplayModifiersPanelController), "RefreshTotalMultiplierAndRankUI")]
    internal static class GameplayModifiersPanelPatch {
        public static event Action<GameplayModifiers>? ModifiersChangedEvent;

        public static bool isPatchRequired = false;
        public static bool hasModifiers = false;
        public static Dictionary<string, float>? ModifiersMap;
        public static Dictionary<string, float>? ModifiersRating;
        
        [UsedImplicitly]
        private static void Postfix(
            GameplayModifiersPanelController __instance,
#if !LEGATO_BEFORE_MULTIPLAYER
            Color ____positiveColor,
            Color ____negativeColor,
#endif
            GameplayModifiersModelSO ____gameplayModifiersModel,
            GameplayModifiers ____gameplayModifiers,
            TextMeshProUGUI ____totalMultiplierValueText,
            TextMeshProUGUI ____maxRankValueText
        ) {
            DataManager.LeaderboardContextSwitcher.HandleModifiersChanged(____gameplayModifiers);

            if (!isPatchRequired || !hasModifiers) return;
            
#if LEGATO_BEFORE_MULTIPLAYER
            var modifierParams = ____gameplayModifiersModel.GetModifierParams(____gameplayModifiers);
#else
            var modifierParams = ____gameplayModifiersModel.CreateModifierParamsList(____gameplayModifiers);
#endif
            float totalMultiplier = 1;

            foreach (var param in modifierParams) {
#if !LEGATO_BEFORE_MULTIPLAYER
                if (param.multiplierConditionallyValid) continue; // for now only NoFail being ignored
#endif

                if (!ModifierUtils.TryGetBaseModifierIdBySerializedName(param.modifierNameLocalizationKey, out var key)) {
                    key = param.modifierNameLocalizationKey;
                }
    
                if (ModifiersMap != null && ModifiersMap.TryGetValue(key.ToLowerInvariant(), out var multiplier)) {
                    totalMultiplier += multiplier;
                }
#if LEGATO_BEFORE_MULTIPLAYER
                else {
                    totalMultiplier += param.multiplier;
                }
#endif
            }

            // Custom modifiers are not in the base-game params
            foreach (var modifier in ModifiersManager.CustomModifiers) {
                if (ModifiersManager.GetModifierState(modifier.Id)) {
                    totalMultiplier += ModifiersMap.GetMultiplier(modifier);
                }
            }

            if (totalMultiplier < 0) totalMultiplier = 0; // thanks Beat Games for Zen mode -1000%

#if LEGATO_BEFORE_MULTIPLAYER
            ____totalMultiplierValueText.text = string.Format(ModifiersUtils.Culture, "{0:F2}x", totalMultiplier);
#else
            var color = (totalMultiplier >= 1f) ? ____positiveColor : ____negativeColor;
            ____totalMultiplierValueText.text = string.Format(ModifiersUtils.Culture, "{0:P0}", totalMultiplier);
            ____totalMultiplierValueText.color = color;
#endif

            var rank = ModifiersUtils.GetRankForMultiplier(totalMultiplier);
            ____maxRankValueText.text = rank;
#if !LEGATO_BEFORE_MULTIPLAYER
            ____maxRankValueText.color = color;
#endif
            
            ModifiersChangedEvent?.Invoke(____gameplayModifiers);
        }
    }
}
