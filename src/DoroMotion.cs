using System;

namespace CatCursorWin
{
    // The legacy 16-cell artwork is a reference for the original skin only.
    internal static class DoroReference
    {
        internal static readonly CatAction[] Actions = {
            CatAction.Idle, CatAction.Walk, CatAction.Run, CatAction.Sit,
            CatAction.LieDown, CatAction.Sleep, CatAction.LeftClick, CatAction.RightClick,
            CatAction.MiddleClick, CatAction.Drag, CatAction.Scroll, CatAction.Meow,
            CatAction.Load, CatAction.ShakeGently, CatAction.ShakeHard, CatAction.WakeUp };
        internal static CatState Reference(CatAction action, float t, float time)
        {
            var s = new CatState { Coat = CatCoat.Doro, Facing = -1, SoundEnabled = false };
            s.TriggerDemoAction(action);
            s.TotalTime = time;
            s.ActionTime = t;
            s.ClickProgress = t / s.ClickDuration;
            s.WalkPhase = time * 13;
            s.RunBlend = action == CatAction.Run ? 1 : 0;
            s.SpeedBlend = action == CatAction.Walk || action == CatAction.Run ? 1 : 0;
            s.HeadingRad = 2.64f;
            s.TailPhase = time * 3;
            s.Rig.BuildLocomotionPose(s.HeadingRad, s.WalkPhase, s.RunBlend, s.SpeedBlend, time, 1, 1);
            s.ScrollCurl = 1;
            s.RollAngle = time * 10;
            return s;
        }
    }
}
