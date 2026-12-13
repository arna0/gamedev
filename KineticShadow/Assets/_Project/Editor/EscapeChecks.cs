using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace KineticShadow.Escape
{
    public static class EscapeChecks
    {
        const string Key="Extraction.RunTests";

        public static void Run()
        {
            EditorSceneManager.OpenScene(EscapeSetup.Scene);
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key,false)) return;
                SessionState.SetBool(Key,false);
                var game=Object.FindAnyObjectByType<EscapeGame>();
                if(!game) { EditorApplication.Exit(2); return; }
                game.StartCoroutine(Execute(game));
            };
        }

        static IEnumerator Execute(EscapeGame game)
        {
            Time.captureDeltaTime=1f/60;
            Application.targetFrameRate=-1;
            QualitySettings.vSyncCount=0;
            int errors=0;
            Application.logMessageReceived+=(text,trace,kind)=>
            {
                if(kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert) errors++;
            };
            var tests=Suite(game);
            while(true)
            {
                bool more;
                try { more=tests.MoveNext(); }
                catch(Exception error)
                {
                    Debug.LogException(error);
                    EditorApplication.Exit(3);
                    yield break;
                }
                if(!more) break;
                yield return tests.Current;
            }
            if(errors>0)
            {
                Debug.LogError("FAILED: runtime reported "+errors+" errors");
                EditorApplication.Exit(4);
                yield break;
            }
            Debug.Log("EXTRACTION CHECKS COMPLETE");
            EditorApplication.Exit(0);
        }
        static void Check(bool ok,string assertion)
        {
            // Collect independent failures in one pass. Execute exits nonzero on any error.
            if(!ok) { Debug.LogError("FAILED: "+assertion); return; }
            Debug.Log("PASS: "+assertion);
        }

        // Optional local gameplay recording. Render real simulation frames, including the HUD.
        // Batch mode renders faster or slower than wall time. Mix the actual
        // AudioClips against recorded frames so impacts stay tied to the action.
        const int CaptureRate=32000, CaptureFps=30;
        static int captureIndex, effectCount;
        static float[] effects, wind, music;
        static int SampleAt(int frame) => frame*CaptureRate/CaptureFps;

        static float[] ReadClip(AudioClip clip)
        {
            var samples=new float[clip.samples*clip.channels];
            clip.GetData(samples,0);
            return samples;
        }

        static void CaptureEffect(AudioClip clip,float volume,float pitch)
        {
            effectCount++;
            var data=ReadClip(clip);
            int start=SampleAt(captureIndex);
            double step=(double)clip.frequency*pitch/CaptureRate;
            for(int i=0; i*step<data.Length-1 && i+start<effects.Length;i++)
            {
                double at=i*step;
                int j=(int)at;
                effects[i+start]+=Mathf.Lerp(data[j],data[j+1],(float)(at-j))*volume;
            }
        }

        static float scoreLevel, windLevel, windPhase;
        static void CaptureMix(KineticAudio audio)
        {
            int start=SampleAt(captureIndex), end=SampleAt(captureIndex+1);
            if(end>effects.Length) throw new InvalidOperationException("Capture exceeded the length of the score.");
            for(int i=start;i<end;i++)
            {
                float t=(i-start)/(float)(end-start);
                float gain=Mathf.Lerp(scoreLevel,audio.Score.volume,t);
                float ambience=wind[(int)windPhase]*Mathf.Lerp(windLevel,audio.Wind.volume,t);
                windPhase=(windPhase+audio.Wind.pitch*audio.Wind.clip.frequency/CaptureRate)%wind.Length;
                for(int channel=0;channel<2;channel++)
                {
                    int k=2*i+channel;
                    music[k]=music[k]*gain+ambience;
                }
            }
            scoreLevel=audio.Score.volume;
            windLevel=audio.Wind.volume;
        }

        static void FinishCapture(KineticAudio audio)
        {
            audio.EffectPlayed-=CaptureEffect;
            int length=SampleAt(captureIndex);
            if(length>effects.Length) throw new InvalidOperationException("Capture exceeded the length of the score.");
            Check(effectCount>50,"Recorded effects and score in sync");
            using var file=System.IO.File.Create("Builds/Footage/mix.wav");
            using var writer=new System.IO.BinaryWriter(file);
            writer.Write("RIFF".ToCharArray()); writer.Write(36+length*4);
            writer.Write("WAVEfmt ".ToCharArray()); writer.Write(16);
            writer.Write((short)1); writer.Write((short)2);
            writer.Write(CaptureRate); writer.Write(CaptureRate*4);
            writer.Write((short)4); writer.Write((short)16);
            writer.Write("data".ToCharArray()); writer.Write(length*4);
            for(int i=0;i<length;i++)
            {
                float fade=Mathf.Clamp01((length-i)/8000f);
                for(int c=0;c<2;c++)
                {
                    float mix=music[2*i+c]+effects[i];
                    writer.Write((short)(31000*fade*Math.Tanh(mix*1.75f)));
                }
            }
            Debug.Log($"CAPTURE {captureIndex} frames, {effectCount} effects");
            wind=music=effects=null;
        }

        static void Record(EscapeGame g, string still=null)
        {
            const int w=960,h=540;
            var canvas=g.ui.GetComponentInChildren<Canvas>();
            var camera=g.view;
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var original=RenderTexture.active;
            var previous=camera.targetTexture;
            int order=canvas.sortingOrder;
            var renderer=camera.GetUniversalAdditionalCameraData();
            bool post=renderer.renderPostProcessing;
            var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                // The live HUD is drawn after camera effects. Avoid applying
                // chromatic aberration to the text in this offscreen camera.
                renderer.renderPostProcessing=false;
                camera.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;
                canvas.planeDistance=1;
                canvas.sortingOrder=1000;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,w,h),0,0,false);
                System.IO.Directory.CreateDirectory("Builds/Footage");
                if(still!=null)
                {
                    System.IO.File.WriteAllBytes($"Logs/{still}.jpg",texture.EncodeToJPG(92));
                    return;
                }
                CaptureMix(g.audioFx);
                System.IO.File.WriteAllBytes($"Builds/Footage/{captureIndex++:D5}.jpg", texture.EncodeToJPG(90));
            }
            finally
            {
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera=null;
                canvas.sortingOrder=order;
                renderer.renderPostProcessing=post;
                camera.targetTexture=previous;
                RenderTexture.active=original;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(texture);
            }
        }

        static IEnumerator Suite(EscapeGame g)
        {
            yield return null;
            Check(g.ui.Current==UIManager.Page.Main && g.ui.GetComponentsInChildren<Button>().Length==10,"Menu includes story, chapters, full run, practice and reflex training");
            Check(g.view.GetUniversalAdditionalCameraData().scriptableRenderer.GetType().Name=="Renderer2D","2D renderer");
            Check(g.view.GetComponent<AudioListener>() && g.audioFx.Enabled,"Listener and synth enabled");
            var score=g.audioFx.GetComponents<AudioSource>().SingleOrDefault(a=>a.clip && a.clip.name=="NightCircuit");
            Check(score && score.loop && Mathf.Abs(score.clip.length-80f)<.01f && !score.isPlaying,"Night Circuit loaded and silent in menu");
            Check(g.runner.rig.bones.Length==8 && g.runner.rig.bones.All(b=>b), "Articulated runner rig");
            Check(g.sprites && g.sprites.mainMenuKeyArt && g.sprites.implants.Length==6 && g.sprites.weapons.Length==5,"Menu art and loadout icons");
            foreach(var page in new[]{UIManager.Page.Arsenal,UIManager.Page.Sectors,UIManager.Page.Settings,UIManager.Page.Implants})
            {
                g.ui.Show(page);
                yield return null;
                Check(g.ui.GetComponentsInChildren<Button>().Length>=3,"Panel "+page);
            }
            g.ui.Show(UIManager.Page.Chapters);
            Check(g.ui.GetComponentsInChildren<Button>().Length==2,"Fresh profile has only the tutorial and back available");
            g.StartMission(3);
            Check(!g.Story,"Locked level cannot be started");
            g.ResetStage(true);
            Check(g.InIntro && !g.Active, "Opening transition");
            for(int j=0;j<240 && !g.Active;j++) yield return null;
            Check(g.Active && g.runner.ReadKeyboard, $"Manual control after launch (intro {g.InIntro}, time {Time.time}, dt {Time.deltaTime}, page {g.ui.Current})");
            if (!g.Active) g.Retry();
            g.runner.ReadKeyboard=false;
            var r=g.runner;
            var cross=g.ui.transform.Find("Display/Run/Aim");
            foreach(Vector2 uv in new[]{new Vector2(.15f,.9f),new Vector2(.5f,.5f),new Vector2(.92f,.18f)})
            {
                var pointer=new Vector2(Screen.width*uv.x,Screen.height*uv.y);
                g.ui.PlaceCrosshair(pointer);
                var rendered=RectTransformUtility.WorldToScreenPoint(null,cross.position);
                Check(Vector2.Distance(pointer,rendered)<1,"Crosshair matches screen point "+pointer);
            }
            for(int i=0;i<60;i++) yield return null;
            Check(r.Grounded && Mathf.Abs(r.Body.linearVelocity.x)<0.1f && !g.Pursuit,"Safe opening roof");
            Check(score && score.isPlaying && score.volume>.32f,$"Run music playing (playing={score.isPlaying}, gain={score.volume:F2})");
            g.SetAudioEnabled(false);
            Check(score && score.mute,"Mute includes music");
            g.SetAudioEnabled(true);
            g.EquipSlotB(3);
            g.EquipSlotA(3);
            Check(g.implantA==3 && g.implantB==0,"No duplicate modules");
            g.EquipSlotA(0);
            g.EquipSlotB(-1);
            Check(g.implantB==-1, "Optional second module");
            g.director.SpawnSquad();
            Check(g.director.units.Count==7 && g.director.Gap>0,"Squad and Chaser");
            Check(g.director.chaser.GetComponentsInChildren<HingeJoint2D>().Length==8,"Ragdoll joint count");
            g.Pause(true);
            Check(Time.timeScale==0 && g.Paused,"Pause");
            yield return null;
            Check(score && !score.isPlaying,"Pause suspends music");
            g.Pause(false);
            yield return null;
            Check(score && score.isPlaying && !score.mute,"Resume restores music");
            Check(Time.timeScale==1 && g.Active,"Resume");
            Check(r.core.Trigger(0) && !r.core.Trigger(0) && r.core.Energy==82,"Overclock cost and cooldown");
            for(int j=0;j<35;j++) yield return null;
            Check(Time.timeScale==1 && Mathf.Abs(g.clock.WorldTimeScale-.12f)<.002f && Mathf.Approximately(Time.fixedDeltaTime,.02f),"Time and physics synchronization");
            r.core.Tick(6);
            g.clock.ResetTime();
            Check(r.core.Trigger(1) && r.core.Phased && (r.Hull.excludeLayers.value & (1<<Layers.Projectile))!=0,"Phase filters");
            r.core.Tick(6);
            Check(!r.core.Phased && r.Hull.excludeLayers.value==0,"Phase restores filters");
            Check(r.core.Trigger(2),"Siphon engage");
            var foe=g.director.units[1];
            r.core.Siphon(foe,8);
            Check(foe.Dead && !r.core.Siphoning && !foe.GetComponentInChildren<HingeJoint2D>().useMotor,"Siphon and ragdoll release");
            r.core.Tick(6);
            Check(!r.core.Trigger(3),"Anchor unavailable on ground");
            r.InputMove(true,false,false);
            for(int j=0;j<10;j++) yield return null;
            Check(!r.Grounded && r.Body.linearVelocity.y>0,"Jump impulse");
            Check(r.core.Trigger(3) && Mathf.Approximately(r.MassKg,720) && r.Body.gravityScale==KineticRunner.Gravity*5,"Density multiplication");
            r.core.Slam();
            Check(Mathf.Approximately(r.MassKg,72) && !r.core.Anchored,"Anchor release");
            r.core.Tick(6);
            Check(r.core.Trigger(4) && r.core.Tethered,"Tether joint attached");
            r.core.Tick(6);
            Check(!r.core.Tethered,"Tether detached");
            g.aim=Vector2.right;
            var bolt=KineticBolt.Spawn(g,r.Body.position+Vector2.right*2,Vector2.left,Shot.Hostile,null);
            Physics2D.SyncTransforms();
            Check(r.core.Trigger(5) && bolt.GetComponent<Rigidbody2D>().linearVelocity.x>0,"Repulsor redirects incoming bolt");
            Check(CombatSystem.Momentum(2,new Vector2(3,4))==20,"Melee momentum scaling");
            for(int i=0;i<5;i++)
            {
                g.Retry(); g.weapon=i;
                var target=g.director.Spawn(i==3 ? Role.Drone:Role.Interceptor,3,i==3 ? 3:1);
                Physics2D.SyncTransforms();
                Check(g.runner.combat.Fire(Vector2.right) && !g.runner.combat.Fire(Vector2.right),"Recovery "+g.runner.combat.kit[i].Name);
                Check(Mathf.Abs(g.runner.Body.linearVelocity.x+g.runner.combat.kit[i].RecoilMomentumNs/g.runner.MassKg)<.01f,"Measured recoil "+i);
                for(int j=0;j<19;j++) yield return null;
                Check(i==3 ? target.Body.bodyType==RigidbodyType2D.Dynamic && target.Body.position.y<3 :
                    target.Dead || target.Body.position.x>3.1f,"Combat response "+i);
            }
            g.Retry();
            g.runner.Posture(true);
            Check(g.runner.Low && g.runner.Hull.sharedMaterial.friction==0,"Slide clearance and friction");
            g.runner.Posture(false);
            Check(!g.runner.Low,"Standing collider restored");
            g.runner.Hurt(5);
            Check(g.runner.Integrity==2 && g.runner.Motion==KineticRunner.Move.Stumble,"Stumble penalty");
            g.FinishRun("TEST");
            Check(g.ui.Current==UIManager.Page.Result && Time.timeScale==0,"End state");
            g.ResetStage(false);
            Check(!g.Playing && Time.timeScale==1 && Cursor.visible,"Return to menu");
            g.Retry();
            var paneTest=g.stage.GetComponentInChildren<Breakable>();
            Check(!paneTest.TryShatter(72,Vector2.right*8) && paneTest.TryShatter(72,Vector2.right*9),"Energy threshold brackets 2.4 kJ");
            Check(Mathf.Abs(KineticRunner.RollSpeed(6,12)*KineticRunner.RollSpeed(6,12)-36-0.85f*144)<.001f,"Roll adds 85% of fall energy");
            Check(!Physics2D.GetIgnoreLayerCollision(Layers.Runner,Layers.Rail),"Rail trigger contact enabled");
            g.Retry();
            r=g.runner;
            r.ReadKeyboard=false;
            r.Impulse(Vector2.up*16);
            bool converted=false;
            for(int i=0;i<86;i++)
            {
                if(r.Body.linearVelocity.y < -10) r.InputMove(false,false,true);
                if(r.Motion==KineticRunner.Move.Roll && r.Body.linearVelocity.x>10 && r.LastRollKJ>4) converted=true;
                yield return null;
            }
            Check(converted && r.Integrity==3,"Roll converts a high fall to forward speed");
            g.Retry();
            r=g.runner;
            r.ReadKeyboard=false;
            var wall=Art.Node(g.stage,"Wall test",2,2).gameObject;
            wall.layer=Layers.Ground;
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.5f,4);
            r.InputMove(1,false,false,false,false);
            bool wallRun=false,wallKick=false;
            for(int i=0;i<42;i++)
            {
                if(r.Motion==KineticRunner.Move.WallRun && !r.Grounded)
                {
                    wallRun=true;
                    r.InputMove(true,false,false);
                }
                wallKick|=r.Motion==KineticRunner.Move.WallKick && r.Body.linearVelocity.x<0;
                yield return null;
            }
            Check(wallRun && wallKick,"Wall run and kick reverse horizontal velocity");
            g.Retry();
            var blocker=g.director.Spawn(Role.Shield,2,.92f);
            g.weapon=3;
            g.runner.combat.Fire(Vector2.right);
            Check(!blocker.Heavy,"Whip disarms shield");
            g.runner.combat.Melee();
            var attacker=g.director.Spawn(Role.Interceptor,.62f,.92f);
            attacker.Contact(g.runner,null);
            Check(g.runner.combat.Parrying && attacker.Dead && g.runner.Integrity==3,"Melee strike and parry window");
            var pane=g.stage.GetComponentInChildren<Breakable>();
            Physics2D.SyncTransforms();
            CombatSystem.Pulse(g,pane.transform.position,3,15);
            Check(!pane.gameObject.activeSelf,"Shockwave shatters nearby glass");
            g.Retry();
            g.director.SpawnSquad();
            g.director.chaser.Contact(g.runner,null);
            Check(!g.Playing && g.ui.result.Contains("CAUGHT"),"Pursuer takedown");
            g.StartRun(true);
            for (int j=0; j<240 && !g.Active; j++) yield return null;
            g.director.SpawnSquad();
            Check(!g.Pursuit && g.Practice,"Practice has no pursuer");
            r=g.runner;
            r.ReadKeyboard=false;
            for(int j=0;j<30;j++) yield return null;
            var miss=KineticBolt.Spawn(g,r.Body.position+new Vector2(4,2),Vector2.left,Shot.Hostile,null);
            for(int j=0;j<12;j++) yield return null;
            Check(!g.reflex.Live,"An overhead miss does not trigger focus");
            var source=g.director.Spawn(Role.Turret,r.Body.position.x+9,4);
            var danger=KineticBolt.Spawn(g,r.Body.position+new Vector2(5,.35f),Vector2.left,Shot.Hostile,source);
            for(int j=0;j<15 && !g.reflex.Live;j++) yield return null;
            Check(g.reflex.Live && g.reflex.IsBolt && g.reflex.Shift<0,"Incoming shot predicts duck clearance");
            for(int j=0;j<100 && !g.reflex.Ready;j++) yield return null;
            Check(score && score.isPlaying && score.volume<.12f && score.pitch==1f,"Focus lowers the music without changing tempo");
            Check(g.reflex.Ready && Time.timeScale<.2f && g.view.orthographicSize<4.6f,"Intercept window slows and zooms");
            r.combat.Melee();
            Check(danger && !danger.Hostile && !g.reflex.Live && g.reflex.Returns==1,"Timed redirect changes projectile ownership");
            g.Retry();
            r = g.runner;
            r.ReadKeyboard=false;
            var shooter=g.director.Spawn(Role.Turret,10,4);
            shooter.enabled=false;
            for (int i=0;i<4;i++) yield return null;
            KineticBolt.Spawn(g,r.Body.position+new Vector2(5,.45f),Vector2.left,Shot.Hostile,shooter);
            for(int j=0;j<15 && !g.reflex.Live;j++) yield return null;
            Check(g.reflex.Live,"Dodge opportunity is visible");
            r.InputMove(0,false,true,true,false);
            for(int j=0;j<72;j++) yield return null;
            Check(!g.reflex.Live && r.Integrity==3 && r.Low, "Measured duck clears a real hostile bolt");
            g.Retry();
            r=g.runner;
            r.ReadKeyboard=false;
            var striker=g.director.Spawn(Role.Interceptor,3,.92f);
            for(int j=0;j<150 && !g.reflex.Ready;j++) yield return null;
            Check(g.reflex.Ready && !g.reflex.IsBolt,"Melee strike forecasts contact");
            r.combat.Melee();
            Check(striker && striker.Dead && r.Integrity==3,"Timed close counter");
            g.Retry();
            r=g.runner;
            r.ReadKeyboard=false;
            for(int j=0;j<8;j++) yield return null;
            var incoming=KineticBolt.Spawn(g,r.Body.position+new Vector2(5,.35f),Vector2.left,Shot.Hostile,null);
            for(int j=0;j<100 && !g.reflex.Ready;j++) yield return null;
            Check(g.reflex.Capture() && !incoming.Hostile && g.Reserve,"Timed capture stores a dash");
            r.InputMove(1,false,false,false,true);
            Check(g.Reserve,"Normal dash keeps the reserve");
            r.InputMove(1,false,false,false,true);
            Check(!g.Reserve,"Second dash spends the reserve");
            g.ResetStage(false);
            Check(g.Unlocked==0 && !g.Reserve,"Practice did not progress story");
            g.StartTraining();
            Check(g.Training && g.Practice && g.Active && g.Exercise==0,"Fresh reflex drill");
            g.Pause(true);
            yield return null;
            Check(!g.Active && g.DrillSeconds==0,"Training clock stops during pause");
            g.Pause(false);
            for(int j=0;j<500 && g.Misses==0;j++) yield return null;
            Check(g.Misses==1 && g.Exercise==0 && g.runner.Integrity==3,"Miss repeats the step without damage");
            for(int j=0;j<400 && !g.reflex.Live;j++) yield return null;
            g.runner.InputMove(0,false,true,true,false);
            for(int j=0;j<160 && g.Exercise==0;j++) yield return null;
            Check(g.Exercise==1 && !g.Pursuit,"Crouching clears training contact");
            for(int j=0;j<400 && !g.reflex.Ready;j++) yield return null;
            Record(g,"training-ready");
            g.reflex.Intercept();
            yield return null;
            Check(g.Exercise==2 && g.reflex.Returns==1,"Redirect progresses to reserve drill");
            for(int j=0;j<400 && !g.reflex.Live;j++) yield return null;
            Check(!g.reflex.Capture() && g.reflex.Early,"Early capture gives timing feedback");
            for(int j=0;j<160 && !g.reflex.Ready;j++) yield return null;
            Check(g.reflex.Capture() && g.Reserve,"Third exercise banks a dash");
            yield return null;
            Check(g.Exercise==3 && !g.Playing && g.ui.Current==UIManager.Page.Result && !g.Won && g.Unlocked==0 && g.RunSeconds==0,"Training finishes outside records and campaign");
            g.StartTraining();
            Check(g.Misses==0 && g.Exercise==0 && !g.Reserve && g.Active,"Training restarts cleanly");
            g.ResetStage(false);
            Check(!g.Training && !g.Practice && g.ui.Current==UIManager.Page.Main,"Training exits to menu");

            g.StartMission(0);
            g.SkipFilm=true;
            for(int j=0;j<45 && !g.LessonPaused;j++) yield return null;
            Check(g.LessonPaused && g.Lesson==0 && Time.timeScale==0,"Tutorial waits for movement");
            g.Pause(true);
            g.Pause(false);
            Check(Time.timeScale==0,"Resume preserves the active lesson");
            g.SkipLessons();
            Check(g.Active && !g.Teaching,"Lessons can be skipped");
            g.ResetStage(false);
            bool record = Array.IndexOf(Environment.GetCommandLineArgs(),"-recordCourse")>=0;
            captureIndex=0;
            int completed=0;
            int runs=Array.IndexOf(Environment.GetCommandLineArgs(),"-soak")>=0 ? 20 : 3;
            Time.captureDeltaTime=1f/30;
            for(int run=-15;run<runs;run++)
            {
                bool campaign=run<0;
                int chapter=(run+15)%5;
                int sector=campaign ? (run+15)/5 : run%3;
                g.sector=sector;
                g.Guidance=campaign;
                g.weapon=1;
                if(campaign)
                {
                    g.StartMission(chapter);
                    Check(g.Level==chapter && g.InIntro && g.ui.Current==UIManager.Page.Film,"Chapter film "+chapter);
                    for(int j=0;j<480 && !g.Playing;j++)
                    {
                        if(j==48 && sector==0) Record(g,$"story{chapter+1}");
                        yield return null;
                    }
                    Check(g.Playing && Mathf.Abs(g.Distance-g.LevelStart)<.2f,$"Correct mission start {chapter+1} at {g.Distance:F1} (goal {g.LevelStart:F1})");
                    if(chapter==4)
                    {
                        for(int j=0;j<120 && g.Playing;j++) yield return null;
                        Check(!g.Playing && g.ui.result=="BLACKOUT","Blackout catches a stationary runner");
                        g.Retry();
                        Check(g.Active && g.SafetyMargin>15,"Retry restores a safe lead");
                    }
                }
                else
                {
                    if(run==0) g.ResetStage(false);
                    g.ResetStage(true);
                    for(int j=0;j<240 && !g.Active;j++) yield return null;
                    if (!g.Active) g.Retry();
                }
                r=g.runner;
                r.ReadKeyboard=false;
                if (record && run==0)
                {
                    effectCount=0;
                    scoreLevel=windLevel=windPhase=0;
                    music=ReadClip(g.audioFx.Score.clip);
                    wind=ReadClip(g.audioFx.Wind.clip);
                    effects=new float[music.Length/2];
                    g.audioFx.EffectPlayed+=CaptureEffect;
                }
                int last=-1;
                float launchAt=0, landedAt=0, prediction=0;
                bool jumped=campaign && chapter>0, shot=jumped, edited=false, slid=false, slick=false, grip=false;
                int launches=0;
                for(int frame=0;frame<3800 && g.Playing;frame++)
                {
                    if(record && run==0) Record(g);
                    if(g.Ending)
                    {
                        if(g.Level==4 && sector==0 && frame%120==0 && g.ui.Current==UIManager.Page.Film)
                            Record(g,"epilogue");
                        yield return null;
                        continue;
                    }
                    if(g.LessonPaused)
                    {
                        Check(Time.timeScale==0 && !g.Pursuit,"Safe tutorial step "+g.Lesson);
                        if(sector==0) Record(g,$"lesson{g.Lesson}");
                        g.CompleteLesson();
                        yield return null;
                        continue;
                    }
                    if(g.Editing)
                    {
                        var pad=g.selectedPlatform;
                        if (record && run==0)
                        {
                            yield return null;
                            for(int still=0;still<24;still++) Record(g);
                        }
                        Check(Time.timeScale==0 && pad==g.NextField && !pad.ClearsGap,"Short arc previews in stopped time");
                        g.ApplyCurve();
                        Check(g.Editing && !pad.ClearsGap,"Space cannot solve an invalid arc");
                        if (campaign && chapter==2 && launches==0)
                        {
                            for(int step=400;step>=100;step--)
                            {
                                pad.SetMiddleKeyframe(step*.001f,1);
                                if(Mathf.Abs(pad.Range-pad.Gap-5.5f)<.32f) break;
                            }
                            Check(pad.ReserveBand && !pad.Assisted,"Cyan landing selectable "+sector);
                        }
                        else if (launches==1 && run%2==0) g.Assist();
                        else
                        {
                            // Use the public slider inputs. Sweep the rise time until we reach the target band.
                            for(int step=60;step>=10;step--)
                            {
                                pad.SetMiddleKeyframe(step*.01f,1);
                                if(pad.Bullseye) break;
                            }
                        }
                        Check(pad.ClearsGap,"Playable arc in "+sector+" at "+pad.startPos.x);
                        if (launches==0) prediction=pad.Range;
                        if (record && run==0)
                        {
                            g.ui.SyncCurveEditor(pad);
                            yield return null;
                            for(int still=0;still<24;still++) Record(g);
                        }
                        g.ApplyCurve();
                        if(g.Editing) break;
                        launches++;
                        edited=true;
                    }
                    float x=g.Distance, offset=sector*1.25f;
                    if((int)x/10!=last || frame%120==0)
                    {
                        last=(int)x/10;
                        Debug.Log($"ROUTE {sector} {r.Body.position} {r.Body.linearVelocity} {r.Motion} hp {r.Integrity} gap {g.director.Gap:F1}");
                    }
                    if(r.InFlight && launchAt==0) launchAt=x;
                    if(launchAt>0 && !r.InFlight && landedAt==0) landedAt=x;
                    bool slide=x>10 && x<16 || x>106 && x<112 || x>129 && x<134;
                    bool jump=!jumped && x>=g.FirstEdge-.8f;
                    jumped|=jump;
                    if (campaign && chapter==3 && r.Grounded && x>433 && x<(sector==1 ? 441 : 435)) jump=true;
                    jump|=r.Grounded && (x>84+offset && x<87+offset || x>115+offset && x<118+offset);
                    bool dash=x>88+offset && x<92 || x>120 && x<124 || x>137 && x<141;
                    if (x>89 && x<92 || x>121 && x<124) r.combat.Melee();
                    foreach (float gate in Course.Gates) slide |= x>gate-5 && x<gate+1;
                    foreach (float barrier in Course.Panes) dash |= x>barrier-2.4f && x<barrier;
                    foreach (float edge in Course.Edges) jump |= r.Grounded && x>edge-1 && x<edge+.5f;
                    if(g.reflex.Ready) r.combat.Melee();
                    r.InputMove(1,jump,slide,false,dash);
                    if(!shot && jumped && !r.Grounded) shot=r.combat.Fire(Vector2.left);
                    if(x>74 && x<77 || x>112 && x<115 || x>198 && x<200 || x>396 && x<398 || x>486 && x<488 || x>580 && x<582) r.core.Trigger(0);
                    if(x>87 && !r.InFlight && !g.reflex.Live)
                    {
                        foreach(var npc in g.director.units)
                        {
                            if (!npc || npc.Dead) continue;
                            Vector2 delta=npc.Body.position-r.Body.position;
                            if(delta.x>=0 && delta.x<2.4f && Mathf.Abs(delta.y)<1.6f) { r.combat.Melee(); break; }
                        }
                        foreach (float glassX in Course.Panes)
                            if (x>glassX-1.3f && x<glassX && r.SpeedMs<11) r.combat.Melee();
                    }
                    slid|=r.Low;
                    slick|=Mathf.Abs(r.SurfaceMu-.03f)<.01f;
                    grip|=Mathf.Abs(r.SurfaceMu-1.4f)<.01f;
                    yield return null;
                }
                if (record && run==0) FinishCapture(g.audioFx);
                Debug.Log($"FINISH {sector} pads={launches} landings={g.Landings} time={g.RunSeconds:F1} hits={g.Hits} returns={g.reflex.Returns} {r.Body.position} {g.ui.result} slide {slid} materials {slick}/{grip} shot {shot} edit {edited} estimated {prediction:F2} actual {landedAt-launchAt:F2}");
                if(campaign)
                {
                    if(sector==0)
                    {
                        for(int j=0;j<24;j++) yield return null;
                        Record(g,$"outcome{chapter+1}");
                    }
                    Check(g.Won && launches==g.PadCount && g.ui.Current==UIManager.Page.Result && g.Unlocked==(sector==0 ? Mathf.Min(4,chapter+1) : 4),
                        $"Chapter {chapter+1} completed at {g.Distance:F1} with {launches} launches and next unlock");
                    if(chapter==2) Check(g.Banks>=1,"Long landing earns a reserve in sector "+sector);
                    if(chapter==3) Check(g.HighLine && g.Banks==1,"Riding the high rail earns one reserve in sector "+sector);
                    if(chapter==0) Check(g.Lesson==4 && !g.Pursuit,"Tutorial completed safely");
                    if(!g.Won) yield break;
                    continue;
                }
                if(g.Won && launches==4 && g.ui.Current==UIManager.Page.Result && !g.Practice && slid && slick && grip && shot && edited
                    && Mathf.Abs(landedAt-launchAt-prediction)<1.2f)
                    completed++;
                if(g.Checkpoint>0)
                {
                    float saved=g.Checkpoint;
                    g.Retry();
                    Check(g.Active && Mathf.Abs(saved-g.Distance)<.01f && g.runner.Integrity==3,"Fresh checkpoint retry "+sector);
                }
            }
            Check(completed==runs,$"Full circuit and launch accuracy {completed}/{runs} across all districts");
        }
    }
}
