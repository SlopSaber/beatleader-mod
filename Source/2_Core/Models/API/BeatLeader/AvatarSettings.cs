#nullable disable

#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.BeatAvatarSDK;
#endif

namespace BeatLeader.Models {
#if LEGATO_BEFORE_MULTIPLAYER
    public class AvatarSettings {
#else
    internal class AvatarSettings {
#endif
        public AvatarPartSettings headTop;
        public AvatarPartSettings glasses;
        public AvatarPartSettings eyes;
        public AvatarPartSettings facialHair;
        public AvatarPartSettings mouth;
        public AvatarPartSettings hands;
        public AvatarPartSettings clothes;
        public string skinColorId;
        
#if LEGATO_BEFORE_MULTIPLAYER
        public AvatarData ToAvatarData() {
            return new AvatarSettings {
                headTop = CopyPart(headTop),
                glasses = CopyPart(glasses),
                eyes = CopyPart(eyes),
                facialHair = CopyPart(facialHair),
                mouth = CopyPart(mouth),
                hands = CopyPart(hands),
                clothes = CopyPart(clothes),
                skinColorId = skinColorId
            };
        }

        public static AvatarSettings FromAvatarData(AvatarData data) => data.ToAvatarData();

        private static AvatarPartSettings CopyPart(AvatarPartSettings part) => new() {
            modelId = part?.modelId,
            primaryColor = part?.primaryColor ?? default,
            secondaryColor = part?.secondaryColor ?? default,
            detailColor = part?.detailColor ?? default
        };
#else
        public AvatarData ToAvatarData() {
            return new AvatarData {
                headTopId = headTop.modelId,
                headTopPrimaryColor = headTop.primaryColor,
                headTopSecondaryColor = headTop.secondaryColor,
                glassesId = glasses.modelId,
                glassesColor = glasses.primaryColor,
                eyesId = eyes.modelId,
                facialHairId = facialHair.modelId,
                facialHairColor = facialHair.primaryColor,
                mouthId = mouth.modelId,
                handsId = hands.modelId,
                handsColor = hands.primaryColor,
                clothesId = clothes.modelId,
                clothesPrimaryColor = clothes.primaryColor,
                clothesSecondaryColor = clothes.secondaryColor,
                clothesDetailColor = clothes.detailColor,
                skinColorId = skinColorId
            };
        }

        public static AvatarSettings FromAvatarData(AvatarData data) {
            return new AvatarSettings {
                headTop = new() {
                    modelId = data.headTopId,
                    primaryColor = data.headTopPrimaryColor,
                    secondaryColor = data.headTopSecondaryColor
                },
                glasses = new() {
                    modelId = data.glassesId,
                    primaryColor = data.glassesColor
                },
                eyes = new() {
                    modelId = data.eyesId
                },
                facialHair = new() {
                    modelId = data.facialHairId,
                    primaryColor = data.facialHairColor
                },
                mouth = new() {
                    modelId = data.mouthId
                },
                hands = new() {
                    modelId = data.handsId,
                    primaryColor = data.handsColor
                },
                clothes = new() {
                    modelId = data.clothesId,
                    primaryColor = data.clothesPrimaryColor,
                    secondaryColor = data.clothesSecondaryColor,
                    detailColor = data.clothesDetailColor
                },
                skinColorId = data.skinColorId
            };
        }
#endif
    }
}
