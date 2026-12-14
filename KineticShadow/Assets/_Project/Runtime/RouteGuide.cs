using TMPro;
using UnityEngine;

namespace KineticShadow.Escape
{
    public enum GuideKind { None, Hint, Result, Physics, Obstacle, Focus, Editor, Lesson, Paused }
    public readonly struct GuideMessage
    {
        public readonly GuideKind Kind;
        public readonly string Text;
        public readonly float Until;
        public GuideMessage(GuideKind kind,string text,float until=float.PositiveInfinity)
        { Kind=kind; Text=text; Until=until; }
    }

    public sealed partial class EscapeGame
    {
        GuideMessage notice;
        float guideTime;
        public float ActiveSeconds { get; private set; }
        public float PausedSeconds { get; private set; }
        public float EditorSeconds { get; private set; }
        public float CoachingSeconds { get; private set; }
        public float FilmSeconds { get; private set; }

        void CountTime()
        {
            if (Paused) PausedSeconds+=RealStep;
            else if (LessonPaused || ReflexLessonActive) CoachingSeconds+=RealStep;
            else if (Editing) EditorSeconds+=RealStep;
            else if (InIntro || Ending) FilmSeconds+=RealStep;
            else if (Active)
            {
                ActiveSeconds+=RealStep;
                if (!reflex.Live && !ImmediateObstacle) guideTime+=RealStep;
            }
        }

        public void Notify(GuideKind kind,string text,float duration=1.6f)
            => notice=new GuideMessage(kind,text,guideTime+duration);

        public void RollReport(float recovered)
        {
            if (notice.Kind==GuideKind.Physics && guideTime<notice.Until && LastLanding.HasValue)
            {
                Cue($"{LastLanding.Value.Detail}    Roll +{recovered:0.0} kJ");
                return;
            }
            Notify(GuideKind.Physics,$"Roll recovered {recovered:0.0} kJ",1.15f);
        }

        float WarningRange => Mathf.Clamp(runner.Body.linearVelocity.x*clock.Pace*1.2f,8,16);
        bool ImmediateObstacle
        {
            get
            {
                if (InRoom) return RoomUrgent;
                float x=Distance;
                if (NextJumpEdge(x)-x<6 || NextField && NextField.startPos.x-x<8) return true;
                if (x>7 && x<16 || x>GlassX-5 && x<GlassX || x>86 && x<92 || x>103 && x<112 ||
                    x>118 && x<124 || x>125 && x<134) return true;
                foreach(float gate in Course.Gates) if (x>gate-WarningRange && x<gate+1.35f) return true;
                foreach(float pane in Course.Panes) if (x>pane-6 && x<pane) return true;
                return false;
            }
        }

        public GuideMessage ResolveGuide()
        {
            if (Paused || InIntro || Ending || !Playing) return new GuideMessage(GuideKind.Paused,"");
            if (LessonPaused || ReadingWarning) return new GuideMessage(GuideKind.Lesson,"");
            if (Editing) return new GuideMessage(GuideKind.Editor,NextAction());
            if (reflex.Live) return new GuideMessage(GuideKind.Focus,"");
            if (ReflexLessonActive) return new GuideMessage(GuideKind.Lesson,"Watch for the line.    Enter   Skip");
            if (Guidance && runner.Rail && !runner.InFlight) return new GuideMessage(GuideKind.Hint,"Rail ride. Tap Space to trade speed for height");
            if (Guidance && runner.InFlight) return new GuideMessage(GuideKind.Hint,NextAction());
            if (ImmediateObstacle && Guidance) return new GuideMessage(GuideKind.Obstacle,NextAction());
            if (guideTime<notice.Until) return notice;
            return new GuideMessage(GuideKind.Hint,NextAction());
        }

        // Ordinary gaps only. Launch fields take over the trajectory separately.
        public float NextJumpEdge(float x)
        {
            if (InRoom) return !BridgeDown && x<=Room.Edge ? Room.Edge : float.PositiveInfinity;
            if (x<=FirstEdge) return FirstEdge;
            float shift=sector*1.25f;
            if (x<=86+shift) return 86+shift;
            if (x<=117+shift) return 117+shift;
            foreach (float edge in Course.Edges)
                if (x<=edge) return edge;
            return float.PositiveInfinity;
        }

        string DashInstruction(float distance)
        {
            var state=runner.GetDashState();
            if (state==DashState.StandFirst) return "Release S before the glass";
            if (state==DashState.Cooling) return "Glass ahead. Wait for the dash to recharge";
            if (state==DashState.Anchored) return "Release the anchor before dashing";
            return distance<=3.9f ? "Tap C now to break the glass" : "Glass ahead. Get ready to dash";
        }

        string RunUpHint => NextField && NextField.startPos.x-Distance<6 &&
            runner.KineticEnergyKJ*2000+2*runner.RecoveredJ<runner.MassKg*(-Physics2D.gravity.y)*(NextField.Gap+.5f) &&
            runner.GetDashState()==DashState.Ready ? "Low speed. Tap C before the field" : "Hold D to build launch speed";

        public string NextAction()
        {
            float x=Distance;
            if (Editing)
            {
                var field=selectedPlatform;
                if (!field.IsLauncher) return "Adjust the lift, then press Space to resume";
                if (InFurnace && !field.FullPreview) return "Furnace gravity bends the flight sooner. Adjust the angle. Space launches.";
                if (field.Wind!=0) return field.Wind>0 ? "Tailwind adds distance. Try a lower angle. Space launches." :
                    "Headwind slows you down. Aim closer to 45 degrees. Space launches.";
                if (!field.FullPreview) return "Aim with Left / Right. Space launches. R restarts the run-up.";
                if (!field.ClearsGap) return field.Speed*field.Speed < field.Gap*field.CommittedGravity ?
                    "Too slow. Press R and sprint onto the field" : "Aim nearer 45 degrees for distance. H helps.";
                return "Space launches. Green boosts speed. Cyan stores a dash.";
            }
            if (!Guidance) return "";
            if (runner.InFlight)
            {
                if (runner.ReboundQueued) return "Rebound ready. Hold S to roll instead";
                return runner.Body.linearVelocity.y<0 ? "Tap Space to rebound or hold S to roll" : "Hold S for a fast landing roll";
            }
            if (Level==1 && runner.Grounded && x>=VentCenter-7 && x<VentCenter+2.35f && !Bypass)
                return AtVent ? "Tap Space for steam lift or C to break glass" : "Orange vents ahead. Jump on the slats";
            if (InRoom) return RoomGuide();
            if (Teaching && Lesson<4)
            {
                if (Lesson==1) return "Hold D. A slide gate is ahead";
                if (Lesson==2) return x<16 ? "Keep holding S under the gate" : "Release S. Keep running toward the gap";
                if (Lesson==3) return "Keep holding D toward the glass";
            }
            if (NextField && NextField.startPos.x-x<=10)
                return RunUpHint;
            if (runner.JumpQueued) return "Jump ready. Keep holding D";
            if (x<16 && x>=4 || x>=102 && x<112 || x>=125 && x<133.5f)
                return "Hold S to slide under the gate";
            foreach(float gate in Course.Gates)
                if (x>=gate-WarningRange && x<gate+1.35f) return "Hold S to slide under the gate";
            float until=NextJumpEdge(x)-x;
            if (until<WarningRange && (runner.Grounded || runner.Low))
            {
                if (runner.Low) return "Release S before the jump";
                return until<=5.5f ? "Press Space now to jump" : "Gap ahead. Get ready to jump";
            }
            float glass=x<GlassX ? GlassX : x<91.5f ? 91.5f : x<123.5f ? 123.5f : float.PositiveInfinity;
            foreach(float pane in Course.Panes)
                if (pane>x) { glass=Mathf.Min(pane,glass); break; }
            if (glass-x<7) return DashInstruction(glass-x);
            if (x>164.35f && x<170 && runner.Grounded)
                return "Jump onto the rail to clear the glass";
            if (x>=94 && x<100) return "Hold Space to climb over the wall";
            if (Level==3 && !HighLine && x>=429 && x<437) return "Jump to the high rail for a spare dash";
            if (Level==4 && Reserve && SafetyMargin<13) return "G spends your spare dash to push the dark back";
            if (Level==4 && SafetyMargin<10 && runner.GetDashState()==DashState.Ready) return "Blackout close. Tap C to get ahead";
            if (runner.FallImpactKJ>=2) return "Hold S to roll when you land";
            if (!runner.Grounded) return "Keep holding D through the landing";
            if (LevelEnd-x<10) return Story ? "Run into the relay room" : "Run through the beacon";
            if (Pursuit && director.Gap<6) return "Hunter close. Compare momentum before tapping F";
            return "Hold D to run";
        }
    }

    public sealed partial class UIManager
    {
        TMP_Text guide, paceLabel, dashLabel;

        void PaceLink(Page page,float y)
        {
            Link(game.Relaxed ? "Pace    Relaxed" : "Pace    Classic",y,()=>{
                game.TogglePace();
                Show(page);
            },true,28);
        }

        void BuildGuide()
        {
            guide=Label("",315,973,1290,92,34,White,true,TextAlignmentOptions.Midline);
            paceLabel=Label("",36,973,275,92,24,Art.NeonLavender,true);
            dashLabel=Label("",1606,973,278,92,24,White,true,TextAlignmentOptions.MidlineRight);
        }

        void ReadableHud(bool focusing)
        {
            bool simple=game.Relaxed && !game.Training;
            bool guideVisible=simple && !game.Ending && !game.LessonPaused && !focusing;
            guide.enabled=paceLabel.enabled=dashLabel.enabled=guideVisible;
            if (!simple) return;

            energy.enabled=energyTrack.enabled=loadout.enabled=hudWeaponIcon.enabled=flowBadge.enabled=false;
            foreach(var slot in slotRoots)
                if (slot.gameObject.activeSelf) slot.gameObject.SetActive(false);
            sandyOverlayGroup.alpha=speedLinesGroup.alpha=0;
            fallWarning.text=prompt.text="";
            if (!game.Ending) bannerText.text="";
            if (!guideVisible) return;
            var message=game.ResolveGuide();
            guide.text=message.Text;
            guide.color=message.Kind==GuideKind.Result || game.runner.JumpQueued || (game.Editing && game.selectedPlatform.FullPreview && game.selectedPlatform.ClearsGap) ? Art.SafeGreen : White;
            paceLabel.text=game.Editing ? (game.selectedPlatform.IsLauncher ? "Aim" : "Time paused") : game.clock.Slow ? "Slipstream" : "Relaxed";
            if (game.Editing) dashLabel.text=game.selectedPlatform.IsLauncher ? "Esc   Pause" : "Esc   Back";
            else if (game.runner.GetDashState()==DashState.Cooling)
                dashLabel.SetText("Dash   {0:1} s",game.runner.DashRemaining);
            else dashLabel.text=game.runner.DashHint;
            if(game.ShowTelemetry)
            {
                physicsReadout.enabled=true;
                physicsReadout.color=White;
                return;
            }
            physicsReadout.enabled=true;
            physicsReadout.color=White;
            physicsReadout.SetText("{0:0} m to relay",game.RemainingToRelay);
        }
    }
}
