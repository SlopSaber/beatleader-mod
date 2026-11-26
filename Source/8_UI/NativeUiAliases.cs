#if LEGATO_BEFORE_MULTIPLAYER
global using BeatLeaderFlowBase = Legato.UI.LegacyFlowCoordinator;
global using BeatLeaderViewBase = Legato.UI.LegacyViewController;
#else
global using BeatLeaderFlowBase = HMUI.FlowCoordinator;
global using BeatLeaderViewBase = HMUI.ViewController;
#endif

using HMUI;

namespace BeatLeader.UI.Hub;

internal static class FlowPresentation
{
    internal static void PresentVertical(FlowCoordinator parent, FlowCoordinator child)
    {
#if LEGATO_BEFORE_MULTIPLAYER
        parent.PresentFlowCoordinator(child);
#else
        parent.PresentFlowCoordinator(child, animationDirection: ViewController.AnimationDirection.Vertical);
#endif
    }

    internal static void DismissVertical(FlowCoordinator parent, FlowCoordinator child)
    {
#if LEGATO_BEFORE_MULTIPLAYER
        parent.DismissFlowCoordinator(child);
#else
        parent.DismissFlowCoordinator(child, animationDirection: ViewController.AnimationDirection.Vertical);
#endif
    }
}
