using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

namespace KineticShadow.Escape
{
    public static partial class EscapeChecks
    {
        const string Key="Extraction.RunTests";

        public static void Run()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-applyShowcase")>=0) EscapeSetup.TuneShowcase();
            else EditorSceneManager.OpenScene(EscapeSetup.Scene);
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
            var arguments=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(arguments,"-checkGroup");
            string group=index<0 ? "All" : arguments[index+1];
            assertions=0;
            var tests=Selected(game,group);
            var stack=new System.Collections.Generic.Stack<IEnumerator>();
            stack.Push(tests);
            while(stack.Count>0)
            {
                tests=stack.Peek();
                bool more;
                try { more=tests.MoveNext(); }
                catch(Exception error)
                {
                    Debug.LogException(error);
                    EditorApplication.Exit(3);
                    yield break;
                }
                if(!more) { stack.Pop(); continue; }
                if(tests.Current is IEnumerator nested) {stack.Push(nested); continue;}
                yield return tests.Current;
            }
            Debug.Log($"CHECK GROUP {group} {assertions} assertions");
            if(errors>0 || assertions==0)
            {
                Debug.LogError("FAILED: runtime reported "+errors+" errors");
                EditorApplication.Exit(4);
                yield break;
            }
            Debug.Log("EXTRACTION CHECKS COMPLETE");
            EditorApplication.Exit(0);
        }
        static int assertions;
        static void Check(bool ok,string assertion)
        {
            assertions++;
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
            Check(Mathf.Approximately(Time.timeScale,.68f) && g.Active && g.Relaxed,"Relaxed pace resumes after pause");
            g.Pause(true);
            g.TogglePace();
            g.Pause(false);
            Check(Time.timeScale==1 && g.Active,"Resume at classic pace");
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
            Check(r.RecoveredJ>0 && r.RecoveredJ<.15f*.5f*r.MassKg*16*16,"Drop energy bank excludes the roll impulse");
            var rolled=g.NextField;
            rolled.Latch(r);
            Check(Mathf.Abs(rolled.Speed*rolled.Speed*.5f*r.MassKg-r.KineticEnergyKJ*1000-r.RecoveredJ)<.03f,
                "Field includes the unspent part of mgh");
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
            r.InputMove(1,false,false,false,false);
            r.Body.linearVelocity=Vector2.right*10;
            var danger=KineticBolt.Spawn(g,r.Body.position+new Vector2(8,.35f),Vector2.left,Shot.Hostile,source);
            for(int j=0;j<15 && !g.reflex.Live;j++) yield return null;
            Check(g.reflex.Live && g.reflex.IsBolt && g.reflex.Shift<0,"Incoming shot predicts duck clearance");
            for(int j=0;j<100 && !g.reflex.Ready;j++) yield return null;
            Check(score && score.isPlaying && score.volume<.12f && score.pitch==1f,"Focus lowers the music without changing tempo");
            Check(g.reflex.Ready && Mathf.Abs(Time.timeScale-.2f)<.001f && g.view.orthographicSize<4.6f,$"Intercept window slows and zooms at {Time.timeScale} size {g.view.orthographicSize}");
            r.combat.Melee();
            Check(danger && !danger.Hostile && !g.reflex.Live && g.reflex.Returns==1,"Higher momentum redirects the bolt");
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
            r.InputMove(1,false,false,false,false);
            r.Body.linearVelocity=Vector2.right*11;
            var striker=g.director.Spawn(Role.Interceptor,5,.92f);
            for(int j=0;j<150 && !g.reflex.Ready;j++) yield return null;
            Check(g.reflex.Ready && !g.reflex.IsBolt,"Melee strike forecasts contact");
            r.combat.Melee();
            Check(striker && striker.Dead && r.Integrity==3,"Moving close counter");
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
            g.TogglePace();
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
            for(int j=0;j<400 && !g.reflex.Live;j++) yield return null;
            Check(g.reflex.Intercept() && g.reflex.Pending==ReflexWindow.Choice.Counter && !g.reflex.Ready,"Early F queues a counter");
            yield return null;
            Record(g,"training-ready");
            for(int j=0;j<200 && g.Exercise==1;j++) yield return null;
            Check(g.Exercise==2 && g.reflex.Returns==1,"Redirect progresses to reserve drill");
            for(int j=0;j<400 && !g.reflex.Live;j++) yield return null;
            Check(!g.reflex.Capture() && g.reflex.Pending==ReflexWindow.Choice.Store,"Early G queues a capture");
            for(int j=0;j<200 && g.Exercise==2;j++) yield return null;
            Check(g.Reserve && g.reflex.Pending==ReflexWindow.Choice.None,"Third exercise banks a dash and clears the queue");
            Check(g.Exercise==3 && !g.Playing && g.ui.Current==UIManager.Page.Result && !g.Won && g.Unlocked==0 && g.RunSeconds==0,"Training finishes outside records and campaign");
            g.StartTraining();
            Check(g.Misses==0 && g.Exercise==0 && !g.Reserve && g.Active,"Training restarts cleanly");
            g.ResetStage(false);
            Check(!g.Training && !g.Practice && g.ui.Current==UIManager.Page.Main,"Training exits to menu");

            g.StartRun(true);
            for(int j=0;j<320 && !g.Active;j++) yield return null;
            r=g.runner;
            r.ReadKeyboard=false;
            for(int j=0;j<30;j++) yield return null;
            var practiceSource=g.director.Spawn(Role.Turret,10,4);
            practiceSource.enabled=false;
            KineticBolt.Spawn(g,r.Body.position+new Vector2(6,.38f),Vector2.left,Shot.Hostile,practiceSource);
            for(int j=0;j<80 && !g.reflex.Live;j++) yield return null;
            Check(g.reflex.CanDuck,"A high bolt offers a duck");
            r.ReadMovement(0,false,true,true,false,false);
            for(int j=0;j<100;j++)
            {
                yield return null;
                r.ReadMovement(0,false,false,false,false,false);
            }
            Check(r.Integrity==3 && !r.Low && !g.reflex.Live,"One tap ducks until the high bolt passes");
            r.ReadMovement(0,false,true,true,false,false);
            for(int j=0;j<6;j++) yield return null;
            Check(r.Low,"Crouch set before dash");
            r.ReadMovement(1,false,false,false,true,false);
            for(int j=0;j<6;j++) yield return null;
            Check(!r.Low && r.Motion==KineticRunner.Move.Dash,"Dash after releasing crouch is buffered");
            g.Retry();
            r=g.runner;
            r.ReadKeyboard=false;
            // Start on the clear stretch after the 14.5 m slide gate.
            r.Body.position=new Vector2(g.FirstEdge-7,.91f);
            bool tapped=false;
            for(int j=0;j<240 && g.Active && g.Distance<g.FirstEdge+8;j++)
            {
                bool tap=!tapped && g.Distance>=g.FirstEdge-5;
                r.ReadMovement(1,tap,false,false,false,false);
                tapped|=tap;
                yield return null;
            }
            Check(tapped && g.Distance>=g.FirstEdge+8 && r.Body.position.y>0,$"Single early jump press clears the first gap at {r.Body.position}");
            g.Retry();
            r=g.runner;
            r.ReadKeyboard=false;
            var glass=g.stage.GetComponentsInChildren<Breakable>().First(b=>Mathf.Abs(b.transform.position.x-184)<.1f);
            // Move the pane to the test roof. Moving the player beyond the
            // first field opens its mandatory launch editor and stops physics.
            glass.transform.position+=Vector3.left*180;
            r.Body.position=new Vector2(3.5f,.91f);
            Physics2D.SyncTransforms();
            r.InputMove(1,false,false,false,false);
            for(int j=0;j<30;j++) yield return null;
            Check(glass.gameObject.activeSelf && g.Distance>3.55f && g.Active && r.SpeedMs<1,$"Stopped against reinforced glass at {r.Body.position}");
            r.ReadMovement(1,false,false,false,true,false);
            for(int j=0;j<8;j++) yield return null;
            Check(!glass.gameObject.activeSelf,"Dash breaks an existing glass contact");
            g.Retry();
            r=g.runner;
            // Batch Play Mode has no focused Game view. Route the synthetic
            // keyboard to the player update, not the editor's input queue.
            var testSettings=InputSystem.settings;
            var originalBackground=testSettings.backgroundBehavior;
            var originalRouting=testSettings.editorInputBehaviorInPlayMode;
            bool background=Application.runInBackground;
            Application.runInBackground=true;
            testSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            testSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keys=InputSystem.AddDevice<Keyboard>();
            keys.MakeCurrent();
            try
            {
                r.ReadKeyboard=false;
                r.InputMove(1,false,false,false,false);
                r.Body.linearVelocity=Vector2.right*11;
                var opponent=g.director.Spawn(Role.Interceptor,6,.92f);
                for(int j=0;j<220 && !g.reflex.Live;j++) yield return null;
                Check(g.reflex.Live && !g.reflex.IsBolt && !g.reflex.Ready,"Early melee warning on the practice roof");
                InputSystem.QueueStateEvent(keys,new KeyboardState(UnityEngine.InputSystem.Key.F));
                for(int j=0;j<4 && !keys.fKey.isPressed;j++) yield return null;
                Check(keys.fKey.wasPressedThisFrame && Keyboard.current==keys,
                    $"Keyboard F reached player update (enabled={keys.enabled}, current={Keyboard.current==keys}, live={g.reflex.Live}, eta={g.reflex.Eta})");
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                yield return null;
                Check(g.reflex.Pending==ReflexWindow.Choice.Counter,"One keyboard frame queues F against a melee attack");
                g.Pause(true);
                yield return null;
                Check(g.reflex.Pending==ReflexWindow.Choice.Counter && Time.timeScale==0,"Pausing preserves the chosen response");
                g.Pause(false);
                r.InputMove(1,false,false,false,false);
                for(int j=0;j<200 && !opponent.Dead;j++) yield return null;
                Check(opponent.Dead && r.Integrity==3 && !g.reflex.Live,"Queued melee counter resolves after resume");
                g.Retry();
                r=g.runner;
                for(int j=0;j<20;j++) yield return null;
                var dummy=g.director.Spawn(Role.Turret,10,4);
                dummy.enabled=false;
                KineticBolt.Spawn(g,r.Body.position+new Vector2(6,.38f),Vector2.left,Shot.Hostile,dummy);
                for(int j=0;j<80 && !g.reflex.Live;j++) yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState(UnityEngine.InputSystem.Key.G));
                for(int j=0;j<4 && !keys.gKey.isPressed;j++) yield return null;
                Check(keys.gKey.wasPressedThisFrame && Keyboard.current==keys,
                    $"Keyboard G reached player update (enabled={keys.enabled}, current={Keyboard.current==keys}, live={g.reflex.Live}, eta={g.reflex.Eta})");
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                yield return null;
                Check(g.reflex.Pending==ReflexWindow.Choice.Store,"One keyboard frame queues G against a bolt");
                for(int j=0;j<200 && !g.Reserve;j++) yield return null;
                Check(g.Reserve && !g.reflex.Live && r.Integrity==3,"Queued G prevents damage and stores one dash");
                for(int j=0;j<50;j++) yield return null;
                KineticBolt.Spawn(g,r.Body.position+new Vector2(6,.38f),Vector2.left,Shot.Hostile,dummy);
                for(int j=0;j<80 && !g.reflex.Live;j++) yield return null;
                Check(g.reflex.Live && !g.reflex.Capture() && g.reflex.Pending==ReflexWindow.Choice.None,"Full reserve rejects a second capture");
                r.ReadKeyboard=false;
                r.InputMove(1,false,false,false,false);
                r.Body.linearVelocity=Vector2.right*10;
                g.reflex.Intercept();
                for(int j=0;j<200 && g.reflex.Live;j++) yield return null;
                Check(g.Reserve && r.Integrity==3 && g.Banks==1,"Counter still available with a full reserve");
            }
            finally
            {
                InputSystem.RemoveDevice(keys);
                testSettings.backgroundBehavior=originalBackground;
                testSettings.editorInputBehaviorInPlayMode=originalRouting;
                Application.runInBackground=background;
            }
            if (!g.Reserve) yield break; // Earlier input assertion already reported a failure.
            g.ResetStage(false);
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
        }

        static IEnumerator Routes(EscapeGame g,bool onlyStory)
        {
            var r=g.runner;
            bool record = Array.IndexOf(Environment.GetCommandLineArgs(),"-recordCourse")>=0;
            captureIndex=0;
            int completed=0;
            int runs=onlyStory ? 0 : Array.IndexOf(Environment.GetCommandLineArgs(),"-soak")>=0 ? 20 : 3;
            Time.captureDeltaTime=1f/30;
            int stories=runs==20 ? 30 : 15;
            for(int run=-stories;run<runs;run++)
            {
                bool campaign=run<0;
                int mission=run+stories;
                int chapter=mission%5;
                int sector=campaign ? (mission/5)%3 : run%3;
                g.sector=sector;
                g.Guidance=campaign;
                if (g.Relaxed!=(campaign ? mission<15 : run%2==1)) g.TogglePace();
                bool alternate=(sector==1)==g.Relaxed;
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
                        for(int j=0;j<170 && g.Playing;j++) yield return null;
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
                bool retried=false, captured=false, exteriorSeen=false, challengeSeen=false;
                int budget=30*(int)(g.Length/5f+55);
                for(int frame=0;frame<budget && g.Playing;frame++)
                {
                    if(record && run==0) Record(g);
                    if(r!=g.runner)
                    {
                        r=g.runner;
                        r.ReadKeyboard=false;
                        Check(g.InRoom && g.Active && g.Distance<g.LevelEnd,"Entered "+g.Room.Name+" in control");
                    }
                    if(g.Ending)
                    {
                        if(g.Level==4 && sector==0 && frame%120==0 && g.ui.Current==UIManager.Page.Film)
                            Record(g,"epilogue");
                        yield return null;
                        continue;
                    }
                    if (g.ReflexLessonActive)
                    {
                        if (g.ReadingWarning)
                        {
                            if(frame>600) { Check(false,"Lesson repeated unexpectedly"); yield break; }
                            Check(Time.timeScale==0 && !g.Pursuit,"Guided counter waits safely");
                            Record(g,"guided-counter");
                            float before=g.RunSeconds;
                            Vector2 origin=r.Body.position;
                            g.Pause(true);
                            yield return null;
                            g.Pause(false);
                            for (int wait=0;wait<301;wait++) yield return null;
                            Check(g.ReadingWarning && Time.timeScale==0 && r.Body.position==origin && g.RunSeconds==before && !g.Pursuit,"Ten-second guided wait and pause cost nothing");
                            g.ResumeWarning();
                        }
                        if (g.reflex.Ready) g.reflex.Intercept();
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
                        if (campaign && chapter==0 && sector==0) { yield return null; Record(g,"calm-editor"); }
                        for(int wait=0;wait<6;wait++) yield return null;
                        Check(Mathf.Abs(Time.timeScale-.2f)<.001f && pad==g.NextField && !r.Body.simulated,"Field holds energy at 0.2x");
                        Check(pad.FullPreview==(campaign && chapter==0),"Correct trajectory visibility");
                        if(campaign && chapter==2)
                            Check(launches==1 ? pad.Wind<0 : pad.Wind>0,"Wind reverses at the second bank");
                        if (campaign && sector==0 && g.Relaxed && pad.startPos.x==Course.FurnaceX) Record(g,"furnace-angle");
                        if (campaign && sector==0 && g.Relaxed) Record(g,pad.FullPreview ? "guided-angle" : "vector-angle");
                        float goal=pad.Gap+(campaign && chapter==2 && launches==0 ? 5.5f : 2.5f);
                        float best=45,error=float.MaxValue;
                        for(int n=16;n<=180;n++)
                        {
                            pad.SetAngle(n*.25f);
                            if(Mathf.Abs(pad.Range-goal)<error) { error=Mathf.Abs(pad.Range-goal); best=pad.Angle; }
                        }
                        pad.SetAngle(best);
                        if (!pad.FullPreview)
                        {
                            g.Assist();
                            Check(!pad.Assisted && pad.Angle==best && pad.PreviewFraction==.25f,"No hidden aim assist");
                        }
                        Check(pad.ClearsGap,$"Playable {sector} at {pad.startPos.x} speed={pad.Speed:F2} range={pad.Range:F2}");
                        if(campaign && chapter==2 && launches==0) Check(pad.ReserveBand,"Cyan landing selectable "+sector);
                        if (launches==0) prediction=pad.Range;
                        if (record && run==0)
                        {
                            g.ui.SyncCurveEditor(pad);
                            yield return null;
                            for(int still=0;still<24;still++) Record(g);
                        }
                        g.ApplyCurve();
                        Check(r.InFlight && !g.Editing && Time.timeScale==0 && Mathf.Abs(r.SpeedMs-pad.Speed)<.01f,"Release preserves energy and starts hitstop");
                        if(g.Editing) break;
                        launches++;
                        edited=true;
                    }
                    float x=g.Distance, offset=sector*1.25f;
                    if(campaign && !exteriorSeen && mission<5 && !g.InRoom && x>g.LevelStart+7 && !g.reflex.Live)
                    {
                        Record(g,$"district-{chapter}");
                        exteriorSeen=true;
                    }
                    if(campaign && chapter==4 && !g.InRoom && x>493 && g.Pulses==0)
                    {
                        float before=g.SafetyMargin;
                        Check(g.RepelBlackout() && Mathf.Abs(g.SafetyMargin-before-15)<.01f && !g.Reserve &&
                            !g.RepelBlackout(),"One reserve pushes the blackout back exactly once");
                    }
                    if(g.InRoom)
                    {
                        var spec=g.Room;
                        if(!challengeSeen && sector==0 && x>(chapter switch {0=>30,1=>48,2=>12,3=>35,_=>27}))
                        {
                            challengeSeen=true;
                            Record(g,"room-action-"+chapter);
                        }
                        if (!captured && sector==0 && x>6) { Record(g,$"room{chapter+1}"); captured=true; }
                        if (chapter==4 && !retried && x>44)
                        {
                            retried=true;
                            g.Retry();
                            Check(g.InRoom && g.SafetyMargin>=16 && !g.RoomStarted && g.Checkpoint==42,"Final retry restores lead");
                            yield return null;
                            continue;
                        }
                        if (mission==0 && !retried && x>26)
                        {
                            retried=true;
                            g.Retry();
                            Check(g.InRoom && Mathf.Abs(g.Distance-spec.Save)<.05f && g.Unlocked==0,"Room retry before unlock");
                            yield return null;
                            continue;
                        }
                        bool low=x>spec.Gate-5 && x<spec.Gate+1.4f || chapter==1 && !alternate && x>28 && x<39;
                        bool up=r.Grounded && (x>spec.Edge-.85f && x<spec.Edge+.25f ||
                            chapter==3 && alternate && x>21 && x<23 || chapter==2 && alternate && x>41 && x<45);
                        bool takeSteam=chapter==1 && !alternate;
                        if (takeSteam && x>=51 && x<53 && r.Grounded) up=true;
                        bool burst=!takeSteam && x>spec.Pane-2.7f && x<spec.Pane;
                        if(g.reflex.Ready) { if(g.reflex.CanCounter || !g.reflex.IsBolt || g.Reserve) r.combat.Melee(); else g.reflex.Capture(); }
                        if(frame%150==0) Debug.Log($"ROOM {chapter} {sector} {r.Body.position} {r.Motion} {g.RouteId} {g.SafetyMargin}");
                        r.InputMove(1,up,low,false,burst);
                        yield return null;
                        continue;
                    }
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
                    if (g.NextField && g.NextField.startPos.x-x<4 && r.SpeedMs<15f && !r.InFlight) dash=true;
                    if(g.reflex.Ready) { if(g.reflex.CanCounter || !g.reflex.IsBolt || g.Reserve) r.combat.Melee(); else g.reflex.Capture(); }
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
                if (g.Playing) Check(false,$"Timeout {g.Leg} at {g.Distance} last prompt {g.ResolveGuide().Text}");
                if (record && run==0) FinishCapture(g.audioFx);
                Debug.Log($"FINISH {sector} pads={launches} landings={g.Landings} time={g.RunSeconds:F1} hits={g.Hits} returns={g.reflex.Returns} {r.Body.position} {g.ui.result} slide {slid} materials {slick}/{grip} shot {shot} edit {edited} estimated {prediction:F2} actual {landedAt-launchAt:F2}");
                if(campaign)
                {
                    if(sector==0)
                    {
                        for(int j=0;j<24;j++) yield return null;
                        Record(g,$"outcome{chapter+1}");
                    }
                    Check(g.Won && launches==g.PadCount && g.ui.Current==UIManager.Page.Result && g.Unlocked==(mission<5 ? Mathf.Min(4,chapter+1) : 4),
                        $"Chapter {chapter+1} completed at {g.Distance:F1} with {launches} launches and next unlock");
                    Debug.Log($"PATH {chapter} {sector} {g.Relaxed} {g.RouteId} banks={g.Banks} active={g.ActiveSeconds:F1} editor={g.EditorSeconds:F1}");
                    if(chapter==0) Check(g.WardLamps==3,"Powered all three ward lamps "+g.WardLamps);
                    if(chapter==1 && !alternate) Check(g.SteamJump,"Pressure grille launched the runner over the pane");
                    if(chapter==2 && g.LastLanding.HasValue) Check(Mathf.Abs(g.LastLanding.Value.Error)<.9f,"Wind-adjusted range matches contact");
                    if(chapter==3 && alternate) Check(g.BridgeDown,"Express route beat the train to the bridge");
                    if(chapter==4) Check(g.Pulses>=1,"Blackout pulse used");
                    if (chapter==1) Check(g.Bypass==alternate,"Weight and direct paths are distinct");
                    if (chapter==2) Check(g.RoomHigh==alternate,"Cable route follows input");
                    if (chapter==3) Check(g.RoomHigh==alternate,"Train route follows input");
                    if(chapter==2) Check(g.Banks>=1,"Long landing earns a reserve in sector "+sector);
                    if(chapter==3) Check(g.HighLine && g.Banks==1,"Riding the high rail earns one reserve in sector "+sector);
                    if(chapter==0) Check(g.Lesson==4 && !g.Pursuit,"Tutorial completed safely");
                    if(!g.Won) yield break;
                    continue;
                }
                if(g.Won && launches==Course.Pads.Length && g.Landings==Course.Pads.Length && g.ui.Current==UIManager.Page.Result && !g.Practice && slid && slick && grip && shot && edited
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
