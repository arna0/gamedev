#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace KineticShadow.Escape
{
    // Standalone regression tour. Only an explicit headless command enables it.
    // Starts through the same mode entry points as the menu. Batch mode
    // already isolates saves, records, accessibility settings and unlocks.
    static class WindowsTour
    {
        static EscapeGame g;
        static double start;
        static int errors;
        static bool timed;
        static double Elapsed => Time.realtimeSinceStartupAsDouble-start;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if(!Application.isBatchMode) return;
            var args=Environment.GetCommandLineArgs();
            timed=Array.IndexOf(args,"-juryRehearsal")>=0;
            if(!timed && Array.IndexOf(args,"-verifyCourse")<0) return;
            g=UnityEngine.Object.FindAnyObjectByType<EscapeGame>();
            if(!g) { Application.Quit(2); return; }
            Application.logMessageReceived+=(s,t,type)=>{
                if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) errors++;
            };
            g.StartCoroutine(Run());
        }
        static void Check(bool ok,string message)
        {
            if(!ok) { Debug.LogError($"TOUR FAILED {Elapsed:F1}s {message} at {g.Distance:F1}"); Application.Quit(3); }
            else Debug.Log($"TOUR {Elapsed:F1}s {message}");
        }
        static IEnumerator CueAt(int seconds)
        {
            if(!timed) yield break;
            Check(Elapsed<seconds+1,"Within cue "+seconds);
            while(Elapsed<seconds) yield return null;
        }
        static IEnumerator Run()
        {
            yield return null;
            Time.captureDeltaTime=1f/30;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=timed ? 30 : -1;
            start=Time.realtimeSinceStartupAsDouble;
            Check(g.ui.Current==UIManager.Page.Main && g.Unlocked==0,"Clean startup");
            g.sector=2;
            g.StartRun(true);
            yield return Drive(true,22);
            Check(!g.Playing && g.Landings==0 && g.Distance>55,"Furnace at 22 degrees falls short");
            g.StartRun(true);
            yield return Drive(true,38);
            Check(g.Landings==1,"Practice repeat clears at 38 degrees");
            g.ResetStage(false);
            g.sector=0;
            yield return CueAt(45);
            g.StartTraining();
            for(int i=0;i<1100 && g.Playing;i++)
            {
                if(g.reflex.Live)
                {
                    if(g.Exercise==0) g.runner.InputMove(0,false,true,true,false);
                    else if(g.Exercise==1) g.reflex.Intercept();
                    else g.reflex.Capture();
                }
                yield return null;
            }
            Check(g.Exercise==3 && g.Misses==0,"Duck, momentum redirect and reserve");
            g.ResetStage(false);
            yield return CueAt(80);
            g.StartMission(0);
            yield return Drive(false,0);
            Check(g.Won && g.Unlocked==1,"Story chapter and relay complete");
            g.ResetStage(false);
            yield return CueAt(150);
            g.StartRun(false);
            yield return Drive(false,0);
            Check(g.Won && g.Landings==Course.Pads.Length && g.ui.Current==UIManager.Page.Result,"Full Run 640 m and all crossings");
            yield return CueAt(300);
            Check(errors==0,"No logged runtime errors");
            Debug.Log($"TOUR COMPLETE {Elapsed:F1}s");
            Application.Quit(errors==0 ? 0 : 4);
        }

        static IEnumerator Drive(bool first,float angle)
        {
            for(int i=0;i<360 && !g.Playing;i++) yield return null;
            Check(g.Playing,"Entered "+(g.Story ? "Story" : g.Practice ? "Practice" : "Full Run"));
            bool jumped=false;
            int held=0;
            for(int frame=0;frame<5400 && g.Playing;frame++)
            {
                var r=g.runner;
                r.ReadKeyboard=false;
                if(g.Ending || g.InIntro) { yield return null; continue; }
                if(g.LessonPaused) { g.CompleteLesson(); yield return null; continue; }
                if(g.Editing)
                {
                    var pad=g.selectedPlatform;
                    if(held++<9) { yield return null; continue; }
                    held=0;
                    float sine=(pad.Gap+2.7f)*pad.CommittedGravity/(pad.Speed*pad.Speed);
                    pad.SetAngle(first ? angle : .5f*Mathf.Rad2Deg*Mathf.Asin(Mathf.Clamp01(sine)));
                    g.ui.SyncCurveEditor(pad);
                    Debug.Log($"FIELD {pad.label} v={pad.Speed:F2} g={pad.CommittedGravity:F2} angle={pad.Angle:F1} range={pad.Range:F2}");
                    if(timed) for(int pause=0;pause<60;pause++) yield return null;
                    g.ApplyCurve();
                }
                if(first && g.Landings>0) yield break;
                float x=g.Distance;
                if(g.reflex.Ready)
                {
                    if(g.reflex.CanCounter || !g.reflex.IsBolt || g.Reserve) r.combat.Melee();
                    else g.reflex.Capture();
                }
                if(g.InRoom)
                {
                    var spec=g.Room;
                    r.InputMove(1,r.Grounded && x>spec.Edge-.85f && x<spec.Edge+.25f,
                        x>spec.Gate-5 && x<spec.Gate+1.4f,false,x>spec.Pane-2.7f && x<spec.Pane);
                    yield return null;
                    continue;
                }
                bool jump=!jumped && x>=g.FirstEdge-.8f;
                jumped|=jump;
                float shift=g.sector*1.25f;
                jump|=r.Grounded && (x>84+shift && x<87+shift || x>115+shift && x<118+shift);
                bool slide=x>10 && x<16 || x>106 && x<112 || x>129 && x<134;
                bool dash=x>88+shift && x<92 || x>120 && x<124 || x>137 && x<141;
                foreach(float gate in Course.Gates) slide|=x>gate-5 && x<gate+1;
                foreach(float pane in Course.Panes) dash|=x>pane-2.4f && x<pane;
                foreach(float edge in Course.Edges) jump|=r.Grounded && x>edge-1 && x<edge+.5f;
                if(g.NextField && g.NextField.startPos.x-x<4 && r.SpeedMs<15 && !r.InFlight) dash=true;
                if(x>89 && x<92 || x>121 && x<124) r.combat.Melee();
                if(x>74 && x<77 || x>112 && x<115 || x>198 && x<200 || x>396 && x<398 || x>486 && x<488 || x>580 && x<582) r.core.Trigger(0);
                if(x>87 && !r.InFlight && !g.reflex.Live)
                {
                    foreach(var npc in g.director.units)
                    {
                        if(!npc || npc.Dead) continue;
                        Vector2 delta=npc.Body.position-r.Body.position;
                        if(delta.x>=0 && delta.x<2.4f && Mathf.Abs(delta.y)<1.6f) { r.combat.Melee(); break; }
                    }
                    foreach(float pane in Course.Panes)
                        if(x>pane-1.3f && x<pane && r.SpeedMs<11) r.combat.Melee();
                }
                r.InputMove(1,jump,slide,false,dash);
                yield return null;
            }
        }
    }
}
#endif
