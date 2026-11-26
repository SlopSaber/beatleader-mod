#if LEGATO_BEFORE_MULTIPLAYER
global using GameplayCoreInstaller = GameplayCoreSceneSetup;
#elif BEAT_SABER_1_45_1 || BEAT_SABER_1_45_3
global using FeatureAsyncInstaller = BGLib.AppFlow.Initialization.FeatureAsyncInstaller;
#elif !BEAT_SABER_1_29_0
global using FeatureAsyncInstaller = BGLib.AppFlow.FeatureAsyncInstaller;
#endif
