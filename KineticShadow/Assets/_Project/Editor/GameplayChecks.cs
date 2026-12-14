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
                yield return WithKeyboard(keyboard=>Novice(g,keyboard));
                yield return MomentumMoves(g);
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

        static IEnumerator MomentumMoves(EscapeGame g)
        {
            yield return PracticeRoof(g);
            var r=g.runner;
            var rail=MagneticAcceleratorRail.Spawn(g,g.stage,5,2.6f,9);
            r.Body.position=new Vector2(2,3.48f);
            r.Body.linearVelocity=Vector2.right*10;
            for(int j=0;j<12;j++) { r.ReadMovement(1,false,false,false,false,true); yield return null; }
            Check(r.Rail==rail,"Holding the approach jump does not release the rail");
            Record(g,"rail-ride");
            float speed=r.Body.linearVelocity.x;
            r.ReadMovement(1,true,false,false,false,true);
            Vector2 kick=r.Body.linearVelocity;
            Check(!r.Rail && Mathf.Abs(speed-kick.magnitude)<.01f && kick.y>4 && kick.x<speed,"Rail kick redirects tangential speed");
            for(int j=0;j<9;j++) yield return null;
            Check(!r.Rail && r.Body.gravityScale>0 && r.Body.position.y>3.8f,"Released rail cannot recapture the runner");
            Record(g,"rail-kick");

            foreach(bool roll in new[]{false,true})
            {
                yield return PracticeRoof(g);
                r=g.runner;
                var field=g.NextField;
                r.Body.position=new Vector2(field.startPos.x,.905f);
                r.Body.linearVelocity=Vector2.right*15.5f;
                g.SelectCurvePlatform(field);
                field.SetAngle(28);
                g.ApplyCurve();
                for(int i=0;i<200 && r.Body.linearVelocity.y> -2;i++) yield return null;
                Vector2 before=r.Body.linearVelocity;
                r.ReadMovement(1,true,false,false,false,false);
                Check(r.InFlight && r.ReboundQueued && r.Body.linearVelocity==before,"Rebound request leaves the free flight unchanged");
                if(roll) r.ReadMovement(1,false,true,true,false,false);
                for(int i=0;i<190 && (r.InFlight || g.Landings==0);i++) yield return null;
                for(int i=0;i<4;i++) yield return null;
                Check(g.Landings==1 && !r.ReboundQueued,"Single recorded landing with a queued response");
                if(roll)
                {
                    Check(r.Motion==KineticRunner.Move.Roll && r.ReboundSpeed==0 && r.LastRollKJ>0,"Holding S overrides rebound and recovers impact once");
                    Record(g,"roll-through");
                }
                else
                {
                    float vy=field.LaunchVelocity.y;
                    Check(r.ReboundSpeed>4 && r.ReboundSpeed<=vy*KineticRunner.Restitution+.35f &&
                        r.Body.linearVelocity.y>0 && r.LastRollKJ==0 && r.RecoveredJ==0,"Elastic return bounded by incoming speed without roll credit");
                    Record(g,"rebound");
                }
            }
            // Approach the real Ironworks rail from the floor and clear the
            // reinforced pane by riding and kicking, without a dash or a hit.
            g.Retry();
            r=g.runner;
            r.ReadKeyboard=false;
            r.Body.position=new Vector2(165,.91f);
            r.Body.linearVelocity=Vector2.right*10;
            for(int i=0;i<3;i++) yield return null;
            r.ReadMovement(1,true,false,false,false,true);
            bool rode=false, kicked=false;
            var pane=Physics2D.OverlapPoint(new Vector2(184,1),1<<Layers.Destructible);
            float clearance=float.PositiveInfinity;
            for(int i=0;i<240 && g.Active && g.Distance<185;i++)
            {
                bool release=r.Rail && !kicked && g.Distance>176;
                if(release) Record(g,"ironworks-rail");
                rode|=r.Rail!=null;
                r.ReadMovement(1,release,false,false,false,true);
                kicked|=release;
                if(Mathf.Abs(g.Distance-184)<=.4f)
                    clearance=Mathf.Min(clearance,r.Body.position.y-.9f-3.1f);
                yield return null;
            }
            Check(rode && kicked && g.Distance>=185 && clearance>0 && !float.IsInfinity(clearance) &&
                pane && pane.gameObject.activeInHierarchy,$"Rail kick cleared intact Ironworks glass by {clearance:F2} m at {r.Body.position}");

            // Pro Parkour checks: Kong Vault, Cat-Hang Ledge Grab -> Climb-Up Mantle,
            // and Grav-Tether swing pump -> jump-release slingshot.
            yield return PracticeRoof(g);
            r=g.runner;
            var block=Art.Node(g.stage,"KongBox",8,.45f).gameObject;
            block.layer=Layers.Ground;
            block.AddComponent<BoxCollider2D>().size=new Vector2(1.1f,.9f);
            r.Body.position=new Vector2(4.2f,.91f);
            r.Body.linearVelocity=Vector2.right*10.2f;
            bool kongDone=false;
            int kongFrames=0;
            for(int i=0;i<48;i++)
            {
                r.ReadMovement(1,false,false,false,false,false);
                if(r.Motion==KineticRunner.Move.Vault && r.VaultStyle==1)
                {
                    kongDone=true;
                    if(++kongFrames==6) Record(g,"kong-vault");
                }
                yield return null;
            }
            Check(kongDone && r.Body.position.x>8.4f,"Kong vault clears low obstacle at sprint speed");

            yield return PracticeRoof(g);
            r=g.runner;
            var ledge=Art.Node(g.stage,"LedgeTest",8.4f,1.65f).gameObject;
            ledge.layer=Layers.Ground;
            ledge.AddComponent<BoxCollider2D>().size=new Vector2(2.6f,3.3f);
            r.Body.position=new Vector2(6.55f,2.65f);
            r.Body.linearVelocity=new Vector2(3.6f,0.6f);
            bool grabbed=false, climbed=false, reachedTop=false;
            for(int i=0;i<72;i++)
            {
                if(!grabbed)
                {
                    r.ReadMovement(1,false,false,false,false,true);
                    if(r.Hanging)
                    {
                        grabbed=true;
                        r.ReadMovement(0,false,false,false,false,false);
                        yield return null;
                        Record(g,"cat-grab");
                    }
                }
                else if(!climbed)
                {
                    r.ReadMovement(1,true,false,false,false,true);
                    if(r.Motion==KineticRunner.Move.Mantle) climbed=true;
                }
                else
                {
                    r.ReadMovement(0,false,false,false,false,false);
                    if(r.Body.position.y>4.0f && r.Grounded) reachedTop=true;
                }
                yield return null;
            }
            Check(grabbed && climbed && reachedTop,"Cat-grab hangs on ledge corner and climbs up on command");

            yield return PracticeRoof(g);
            r=g.runner;
            r.Body.position=new Vector2(10,2.4f);
            r.Body.linearVelocity=new Vector2(6.5f,1.2f);
            r.core.Tick(6);
            bool hooked=r.core.Trigger(4) && r.core.Tethered;
            for(int i=0;i<16;i++)
            {
                r.ReadMovement(1,false,false,false,false,false);
                if(i==8 && hooked) Record(g,"grapple-swing");
                yield return null;
            }
            r.ReadMovement(1,true,false,false,false,true);
            yield return null;
            Check(hooked && !r.core.Tethered && r.Body.linearVelocity.x>6f && r.Body.linearVelocity.y>5f,
                "Grapple swing releases cleanly into tangential slingshot");

            g.ResetStage(false);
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

        static IEnumerator WithKeyboard(Func<Keyboard,IEnumerator> scenario)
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
                yield return scenario(keyboard);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                original.backgroundBehavior=background;
                original.editorInputBehaviorInPlayMode=routing;
                Application.runInBackground=prior;
            }
        }

        static IEnumerator Novice(EscapeGame g,Keyboard keyboard)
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
                    float start=g.NextField.Angle;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    Check(Mathf.Approximately(g.NextField.Angle,start),"Editor waits for a deliberate input");
                }
                g.ResetStage(false);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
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
                r.Body.position=new Vector2(0,.91f);
                r.InputMove(1,false,false,false,false);
                r.Body.linearVelocity=new Vector2(10,0);
                KineticBolt.Spawn(g,r.Body.position+new Vector2(8,.38f),Vector2.left,Shot.Hostile,source);
                for(int j=0;j<60 && !g.reflex.Live;j++) yield return null;
                int id=g.reflex.EncounterId;
                Check(g.reflex.Live && !g.reflex.TryChoose(ReflexWindow.Choice.Counter,id-1),"Reject stale response");
                Check(g.reflex.TryChoose(ReflexWindow.Choice.Counter,id),"Fresh counter accepted");
                for(int j=0;j<170 && g.reflex.Live;j++) yield return null;
                Check(g.reflex.Returns==i+1 && r.Integrity==3,"Counter resolves once");
                for(int j=0;j<45;j++) yield return null;
            }
            r.InputMove(0,false,false,false,false);
            r.Body.linearVelocity=Vector2.zero;
            var slow=KineticBolt.Spawn(g,r.Body.position+new Vector2(6,.38f),Vector2.left,Shot.Hostile,source);
            for(int j=0;j<80 && !g.reflex.Live;j++) yield return null;
            Check(g.reflex.Live && !g.reflex.CanCounter && g.reflex.RequiredMomentum>400,"Stationary counter below threshold");
            g.reflex.Intercept();
            for(int j=0;j<130 && g.reflex.Live;j++) yield return null;
            Check(r.Body.linearVelocity.x<0 && (!slow || !slow.Reflected) && !g.Reserve && g.reflex.Returns==2,"Underpowered counter recoils without award");
            g.ResetStage(false);
        }

        static IEnumerator Launch(EscapeGame g)
        {
            yield return PracticeRoof(g);
            Check(g.ShowTelemetry,"Physics visible at startup");
            var weak=g.NextField;
            g.runner.Body.position=new Vector2(weak.startPos.x,.91f);
            g.runner.Body.linearVelocity=new Vector2(6,0);
            g.SelectCurvePlatform(weak);
            for(int a=4;a<=72;a++) { weak.SetAngle(a); if(weak.ClearsGap) throw new Exception("Impossible low-speed launch"); }
            g.Assist();
            Check(!weak.ClearsGap && weak.FullPreview && Mathf.Abs(weak.Speed-6)<.01f,"Practice never fabricates power");
            g.ApplyCurve();
            for(int j=0;j<200 && g.Playing;j++) yield return null;
            Check(!g.Playing && g.Landings==0 && g.Precision==0,$"Insufficient energy physically falls short at {g.runner.Body.position} time={Time.timeScale}");
            g.ResetStage(false);
            g.sector=1;
            g.StartRun(true);
            g.Retry();
            var near=g.fields[3];
            var probe=g.runner;
            probe.ReadKeyboard=false;
            probe.Body.position=new Vector2(near.startPos.x,.90f);
            probe.Body.linearVelocity=Vector2.right*11.29f;
            near.Latch(probe);
            near.SetAngle(45);
            Check(near.ClearsGap && near.PredictedX>near.Landing && near.PredictedX<near.Landing+.2f,
                "16.08 m clears the 16 m river crossing");
            near.SetAngle(38);
            Check(!near.ClearsGap && near.PredictedX<near.Landing,"Same energy falls short at 38 degrees");
            g.ResetStage(false);
            // Use the identical velocity and angle for both actual flights.
            g.sector=0;
            g.StartRun(true);
            g.Retry();
            g.runner.ReadKeyboard=false;
            foreach(bool furnace in new[]{false,true})
            {
                var body=g.runner.Body;
                var field=g.NextField;
                body.position=new Vector2(field.startPos.x,.905f);
                body.linearVelocity=Vector2.right*16.5f;
                g.SelectCurvePlatform(field);
                field.SetAngle(22);
                Check(g.Editing && field.ClearsGap!=furnace && Mathf.Abs(field.CommittedGravity-(furnace ? 12.26f : 9.81f))<.01f,
                    $"Benchmark g={field.CommittedGravity} at 22 deg range={field.Range:F2} gap={field.Gap}");
                int priorLandings=g.Landings;
                g.ApplyCurve();
                for(int j=0;j<300 && g.Playing && g.Landings==priorLandings;j++) yield return null;
                Check(furnace ? !g.Playing && g.Landings==priorLandings && body.position.y<0 :
                    g.Landings==priorLandings+1, $"Measured 22 degree flight furnace={furnace} at {body.position}");
            }
            g.ResetStage(false);
            for (int sector=0;sector<3;sector++)
            for (int pace=0;pace<2;pace++)
            {
                if (g.Relaxed!=(pace==0)) g.TogglePace();
                g.sector=sector;
                g.StartRun(true);
                g.Retry();
                var r=g.runner;
                r.ReadKeyboard=false;
                for (int i=0;i<Course.Pads.Length;i++)
                {
                    var pad=g.NextField;
                    if (!pad) { Check(false,"Field missing"); break; }
                    r.Body.position=new Vector2(pad.startPos.x,.905f);
                    r.Body.linearVelocity=Vector2.right*16.5f;
                    g.SelectCurvePlatform(pad);
                    for(int k=0;k<12;k++) yield return null;
                    pad.SetAngle(18);
                    float v=pad.LaunchVelocity.magnitude;
                    pad.SetAngle(62);
                    Check(Mathf.Abs(pad.LaunchVelocity.magnitude-v)<.001f &&
                        Mathf.Abs(.5f*r.MassKg*v*v-pad.EntryJ-pad.RecoveredJ)<.02f,"Angle conserves energy");
                    g.Assist();
                    Check(pad.ClearsGap && pad.Assisted,"Safe assist for "+pad.Gap);
                    g.ApplyCurve();
                    Check(Time.timeScale==0 && r.RecoveredJ==0,"Hitstop and spent roll energy");
                    for(int j=0;j<6 && Time.timeScale==0;j++) yield return null;
                    Check(Mathf.Approximately(Time.timeScale,1f),"Launch returns to full speed");
                    for(int j=0;j<320 && g.Landings<=i;j++) yield return null;
                    var report=g.LastLanding;
                    Check(g.Landings==i+1 && report.HasValue && report.Value.Assisted &&
                        Mathf.Abs(report.Value.Error)<=.75f && g.Precision==0 && !g.Reserve,
                        $"Measured field {i} gravity {sector} pace {pace} error {report?.Error} at {r.Body.position} v={r.Body.linearVelocity} active={g.Active} flight={r.InFlight} time={Time.timeScale}");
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

        static IEnumerator StrideTest(EscapeGame g,int hz,bool low)
        {
            g.ReducedFX=low;
            Time.captureDeltaTime=1f/hz;
            yield return PracticeRoof(g);
            var r=g.runner;
            var floor=Art.Node(g.stage,"Stride check",14,10).gameObject;
            floor.layer=Layers.Ground;
            floor.AddComponent<BoxCollider2D>().size=new Vector2(80,1);
            r.Body.position=new Vector2(0,11.42f);
            for(int i=0;i<hz/2;i++) yield return null;
            Transform last=null;
            float worst=0, start=0;
            int samples=0;
            for(int i=0;i<hz*4;i++)
            {
                r.InputMove(1,false,false,false,false);
                yield return null;
                var ankle=r.rig.PlantedAnkle;
                if(ankle)
                {
                    if(ankle!=last) start=ankle.position.x;
                    else { worst=Mathf.Max(worst,Mathf.Abs(ankle.position.x-start)); samples++; }
                }
                last=ankle;
                if(!low && hz==60 && i>=72 && i<113 && i%5==2) Record(g,$"stride-{i}");
            }
            Check(samples>4 && worst<.01f,$"Foot drift {worst:F4} m at {hz} Hz low={low} samples={samples}");
            if(!low && hz==60)
            {
                var trail=r.GetComponent<TrailRenderer>();
                g.fx.Shockwave(r.transform.position,Color.white);
                yield return null;
                SpriteRenderer ring=null;
                foreach(var candidate in g.fx.GetComponentsInChildren<SpriteRenderer>())
                    if(candidate.enabled && candidate.name.StartsWith("Shockwave_")) { ring=candidate; break; }
                bool live=ring && trail && trail.emitting;
                var scale=ring ? ring.transform.localScale : Vector3.zero;
                g.Pause(true);
                for(int i=0;i<8;i++) yield return null;
                bool held=live && ring.enabled && ring.transform.localScale==scale && trail.emitting;
                g.Pause(false);
                yield return null;
                Check(held && ring.transform.localScale.x>scale.x,"Pause freezes live shockwave and trail until resume");
            }

            bool moving=r.Body.linearVelocity.x>4;
            bool airborne=false, landed=false, framed=true;
            r.InputMove(-1,true,false,false,false);
            for(int i=0;i<hz*2;i++)
            {
                yield return null;
                airborne|=!r.Grounded && r.Body.linearVelocity.y>1;
                landed|=airborne && r.Grounded && r.Body.linearVelocity.y<=.1f;
                var point=g.view.WorldToViewportPoint(r.transform.position);
                framed&=point.y>.17f && point.y<.82f && point.x>.12f && point.x<.88f;
                if(i==hz/2 && !low && hz==60) Record(g,"turn-jump");
            }
            Check(moving && landed && r.Grounded && r.Body.linearVelocity.x<0 && r.Facing<0 && g.Active,"Reverse at speed, jump and regain ground");
            Check(framed,"Camera keeps the runner inside the HUD through flight");
            if(low)
            {
                g.fx.ScatterGlass(r.Body.position,Vector2.left*12);
                yield return null;
                Check(g.stage.GetComponentsInChildren<Rigidbody2D>().Length>0,"Live world after shatter");
                g.fx.ClearGlass();
            }
            g.ResetStage(false);
        }

        // Native editor, offscreen 960 x 540. Include a GPU readback and the
        // normal player loop between samples. Never infer FPS from captureDeltaTime.
        static IEnumerator MeasureRender(EscapeGame g,bool low)
        {
            var camera=g.view;
            var rendering=camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            bool post=rendering.renderPostProcessing;
            var canvas=g.ui.GetComponentInChildren<Canvas>();
            var mode=canvas.renderMode;
            var previous=camera.targetTexture;
            var prior=RenderTexture.active;
            var target=RenderTexture.GetTemporary(960,540,24);
            var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
            float distance=canvas.planeDistance;
            var oldCamera=canvas.worldCamera;
            var samples=new double[90];
            g.ReducedFX=low;
            try
            {
                rendering.renderPostProcessing=!low;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;
                canvas.planeDistance=1;
                camera.targetTexture=target;
                var r=g.runner;
                r.Body.position=new Vector2(0,.91f);
                r.Body.linearVelocity=Vector2.zero;
                double last=0;
                for(int i=-20;i<samples.Length;i++)
                {
                    r.InputMove(i<0 ? 0 : 1,false,false,false,false);
                    yield return null;
                    camera.Render();
                    RenderTexture.active=target;
                    pixel.ReadPixels(new Rect(0,0,1,1),0,0,false);
                    RenderTexture.active=prior;
                    double now=Time.realtimeSinceStartupAsDouble;
                    if(i>=0) samples[i]=1000*(now-last);
                    last=now;
                }
                Array.Sort(samples);
                Debug.Log($"FRAME TEST low={low} 960x540 median={samples[45]:F1}ms p95={samples[85]:F1}ms gpu={SystemInfo.graphicsDeviceName}");
                Check(g.Active && r.Grounded && r.Body.position.x>5,"Rendered moving run in quality mode "+low);
            }
            finally
            {
                camera.targetTexture=previous;
                canvas.renderMode=mode;
                canvas.worldCamera=oldCamera;
                canvas.planeDistance=distance;
                rendering.renderPostProcessing=post;
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(pixel);
            }
        }

        static IEnumerator CheckFilm(EscapeGame g,Keyboard keyboard)
        {
            g.ResetStage(false);
            g.StartMission(0);
            for(int i=0;i<10;i++) yield return null;
            var ward=g.ui.GetComponentInChildren<WardWindow>();
            Check(ward && ward.canvasRenderer && ward.canvasRenderer.materialCount>0,"Ward film renders on a live canvas");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(KeyCodeInput.P));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            Vector3 camera=g.view.transform.position;
            for(int i=0;i<8;i++) yield return null;
            Check(g.Paused && g.InIntro && g.view.transform.position==camera,"P freezes the chapter film");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(KeyCodeInput.P));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            Check(!g.Paused && g.InIntro,"P resumes the chapter film");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(KeyCodeInput.Enter));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            for(int i=0;i<90 && !g.Playing;i++) yield return null;
            Check(g.Playing && !g.InIntro,"Film skips into the first lesson");
        }

        static IEnumerator Presentation(EscapeGame g)
        {
            yield return WithKeyboard(keyboard=>CheckFilm(g,keyboard));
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
            bool reduced=g.ReducedFX;
            foreach(int hz in new[]{30,60})
                foreach(bool low in new[]{false,true}) yield return StrideTest(g,hz,low);
            g.ReducedFX=reduced;
            yield return PracticeRoof(g);
            var runner=g.runner;
            int bodies=g.stage.GetComponentsInChildren<Rigidbody2D>().Length;
            for(int i=0;i<12;i++) g.fx.ScatterGlass(runner.Body.position,Vector2.right*14);
            yield return null;
            Check(g.stage.GetComponentsInChildren<Rigidbody2D>().Length==bodies,"Glass effects add no bodies to gameplay");
            g.fx.ClearGlass();
            yield return MeasureRender(g,false);
            yield return MeasureRender(g,true);
            g.ReducedFX=reduced;
            Time.captureDeltaTime=1f/60;
            g.ResetStage(false);
        }
    }
}
