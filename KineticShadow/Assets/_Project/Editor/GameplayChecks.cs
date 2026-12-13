using System;
using KeyCodeInput=UnityEngine.InputSystem.Key;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace KineticShadow.Escape
{
    public static partial class EscapeChecks
    {
        static IEnumerator Selected(EscapeGame g,string group)
        {
            bool all=group=="All";
            if (all) yield return Suite(g);
            if (all || group=="Controls")
            {
                yield return Controls(g);
                yield return Novice(g);
            }
            if (all || group=="Reflex") yield return Reflex(g);
            if (all || group=="Launch") yield return Launch(g);
            if (all || group=="Records") yield return Records(g);
            if (all || group=="Presentation") yield return Presentation(g);
            if (all || group=="Story")
            {
                g.ResetStage(false);
                yield return Routes(g,!all);
            }
        }

        static IEnumerator PracticeRoof(EscapeGame g)
        {
            g.ResetStage(false);
            if (!g.Relaxed) g.TogglePace();
            g.Guidance=true;
            g.sector=0;
            g.StartRun(true);
            g.Retry();
            g.runner.ReadKeyboard=false;
            for(int i=0;i<18;i++) yield return null;
            Check(g.Active && g.runner.Grounded && g.Practice,"Isolated practice roof");
        }

        static IEnumerator Controls(EscapeGame g)
        {
            yield return PracticeRoof(g);
            var r=g.runner;
            Check(r.GetDashState()==DashState.Ready,"Standing dash");
            r.InputMove(0,false,true,true,false);
            for(int j=0;j<6;j++) yield return null;
            Check(r.Low && r.GetDashState()==DashState.StandFirst,"No false ready while low");
            r.ReadMovement(1,false,false,false,true,false);
            for(int j=0;j<6;j++) yield return null;
            Check(r.GetDashState()==DashState.Cooling,"One buffered press");
            g.BankDash();
            Check(r.GetDashState()==DashState.SpareReady && g.Reserve,"Queries preserve reserve");
            r.InputMove(1,false,false,false,true);
            Check(!g.Reserve && r.GetDashState()==DashState.Cooling,"Spend spare exactly once");
            g.Pause(true);
            Check(r.GetDashState()==DashState.Blocked,"Pause blocks dash");
            g.Pause(false);
            r.Launch(new Vector2(10,10));
            Check(r.GetDashState()==DashState.Launching,"Field flight blocks dash");
            g.ResetStage(false);
        }

        static IEnumerator Novice(EscapeGame g)
        {
            var original=InputSystem.settings;
            var background=original.backgroundBehavior;
            var routing=original.editorInputBehaviorInPlayMode;
            bool prior=Application.runInBackground;
            Application.runInBackground=true;
            original.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            original.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            try
            {
                foreach(int delay in new[]{11,21,33})
                {
                    g.StartMission(0);
                    g.SkipFilm=true;
                    int lastLesson=-1;
                    bool low=false;
                    for(int frame=0;frame<990 && !g.Editing;frame++)
                    {
                        yield return null;
                        if (!g.Playing) continue;
                        if (g.LessonPaused && lastLesson!=g.Lesson)
                        {
                            lastLesson=g.Lesson;
                            for(int i=0;i<delay;i++) yield return null;
                            low=lastLesson==1;
                            var action=lastLesson switch {
                                1 => new KeyboardState(KeyCodeInput.D,KeyCodeInput.S),
                                2 => new KeyboardState(KeyCodeInput.D,KeyCodeInput.Space),
                                3 => new KeyboardState(KeyCodeInput.D,KeyCodeInput.C),
                                _ => new KeyboardState(KeyCodeInput.D)
                            };
                            InputSystem.QueueStateEvent(keyboard,action);
                        }
                        else if (g.Active)
                        {
                            if (g.NextAction().Contains("Release S")) low=false;
                            InputSystem.QueueStateEvent(keyboard,low ? new KeyboardState(KeyCodeInput.D,KeyCodeInput.S) : new KeyboardState(KeyCodeInput.D));
                        }
                    }
                    Check(g.Editing && lastLesson==3,$"Prompt-only approach after {delay} frames at {g.Distance:F1}");
                    if (g.Editing)
                    {
                        float start=g.NextField.midTime;
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        yield return null;
                        Check(Mathf.Approximately(g.NextField.midTime,start),"Editor waits for a deliberate input");
                    }
                    g.ResetStage(false);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                original.backgroundBehavior=background;
                original.editorInputBehaviorInPlayMode=routing;
                Application.runInBackground=prior;
            }
        }

        static IEnumerator Reflex(EscapeGame g)
        {
            yield return PracticeRoof(g);
            var r=g.runner;
            var source=g.director.Spawn(Role.Turret,10,4);
            source.enabled=false;
            for(int i=0;i<2;i++)
            {
                KineticBolt.Spawn(g,r.Body.position+new Vector2(6,.38f),Vector2.left,Shot.Hostile,source);
                for(int j=0;j<60 && !g.reflex.Live;j++) yield return null;
                int id=g.reflex.EncounterId;
                Check(g.reflex.Live && !g.reflex.TryChoose(ReflexWindow.Choice.Counter,id-1),"Reject stale response");
                Check(g.reflex.TryChoose(ReflexWindow.Choice.Counter,id),"Fresh counter accepted");
                for(int j=0;j<170 && g.reflex.Live;j++) yield return null;
                Check(g.reflex.Returns==i+1 && r.Integrity==3,"Counter resolves once");
                for(int j=0;j<45;j++) yield return null;
            }
            g.ResetStage(false);
        }

        static IEnumerator Launch(EscapeGame g)
        {
            yield return PracticeRoof(g);
            for (int sector=0;sector<3;sector++)
            for (int pace=0;pace<2;pace++)
            {
                if (g.Relaxed!=(pace==0)) g.TogglePace();
                g.sector=sector;
                g.ResetStage(true);
                g.Retry();
                var r=g.runner;
                r.ReadKeyboard=false;
                for (int i=0;i<4;i++)
                {
                    var pad=g.NextField;
                    if (!pad) { Check(false,"Field missing"); break; }
                    r.Body.position=new Vector2(pad.startPos.x,.905f);
                    r.Body.linearVelocity=Vector2.zero;
                    g.SelectCurvePlatform(pad);
                    g.Assist();
                    Check(pad.ClearsGap && pad.Assisted,"Safe assist for "+pad.Gap);
                    g.ApplyCurve();
                    for(int j=0;j<230 && g.Landings<=i;j++) yield return null;
                    var report=g.LastLanding;
                    Check(g.Landings==i+1 && report.HasValue && report.Value.Assisted &&
                        Mathf.Abs(report.Value.Error)<=.75f && g.Precision==0 && !g.Reserve,
                        $"Measured field {i} gravity {sector} pace {pace} error {report?.Error}");
                    if (!g.Active) break;
                }
                g.ResetStage(false);
            }
            g.sector=0;
            if (!g.Relaxed) g.TogglePace();
        }

        static IEnumerator Records(EscapeGame g)
        {
            yield return PracticeRoof(g);
            Check(!g.PersonalBest && !g.Ranked,"Practice has no awards");
            var keys=new System.Collections.Generic.HashSet<string>();
            for(int chapter=-1;chapter<5;chapter++)
            for(int gravity=0;gravity<3;gravity++)
            for(int mode=0;mode<4;mode++)
                keys.Add(EscapeGame.BestKey(chapter,gravity,(mode&1)==0,(mode&2)==0));
            Check(keys.Count==72 && !keys.Contains("KS.640.best.0"),"Distinct record buckets");
            string before=g.RecordKey;
            g.Pause(true);
            g.TogglePace();
            g.TogglePace();
            g.Pause(false);
            float elapsed=g.RunSeconds;
            g.Retry();
            Check(g.MixedPace && g.RecordKey==before && !g.Ranked && g.RunSeconds==elapsed,"Mixed flag and clock survive retry");
            g.ResetStage(false);
            g.StartRun(false);
            Check(!g.MixedPace && !g.Ranked,"Batch saves remain isolated");
            g.ResetStage(false);
        }

        static IEnumerator Presentation(EscapeGame g)
        {
            yield return PracticeRoof(g);
            Record(g,"native-hud");
            var audio=g.audioFx;
            Check(audio.Pulse.clip && audio.Bells.clip && audio.Pulse.clip.length==10 && audio.Bells.clip.length==10,"Two four-bar layers");
            bool enabled=audio.Enabled;
            audio.Enabled=false;
            Check(audio.Pulse.mute && audio.Bells.mute && audio.Score.mute,"Mute includes musical layers");
            audio.Enabled=enabled;
            g.Pause(true);
            yield return null;
            yield return null;
            Check(!audio.Pulse.isPlaying && !audio.Bells.isPlaying,"Pause includes layers");
            g.Pause(false);
            yield return null;
            Check(g.ui.Current==UIManager.Page.Run && g.audioFx.Score.clip,"Live HUD and score");
            g.ResetStage(false);
        }
    }
}
