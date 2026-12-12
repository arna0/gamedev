using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D.IK;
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
            if(!ok) throw new InvalidOperationException("FAILED: "+assertion);
            Debug.Log("PASS: "+assertion);
        }

        static IEnumerator Suite(EscapeGame g)
        {
            yield return null;
            Check(g.ui.Current==UIManager.Page.Main && g.ui.GetComponentsInChildren<Button>().Length==6,"Six live menu actions");
            Check(g.view.GetUniversalAdditionalCameraData().scriptableRenderer.GetType().Name=="Renderer2D","2D renderer");
            Check(g.runner.GetComponentInChildren<IKManager2D>().solvers.TrueForAll(s=>s.isValid)
                && g.runner.GetComponentsInChildren<LimbSolver2D>().Length==2,"Both IK chains active");
            foreach(var page in new[]{UIManager.Page.Arsenal,UIManager.Page.Sectors,UIManager.Page.Settings,UIManager.Page.Implants})
            {
                g.ui.Show(page);
                yield return null;
                Check(g.ui.GetComponentsInChildren<Button>().Length>=3,"Panel "+page);
            }
            g.ResetStage(true);
            for(int j=0;j<25;j++) yield return null;
            var r=g.runner;
            var cross=g.ui.transform.Find("Display/Run/Aim");
            foreach(Vector2 uv in new[]{new Vector2(.15f,.9f),new Vector2(.5f,.5f),new Vector2(.92f,.18f)})
            {
                var pointer=new Vector2(Screen.width*uv.x,Screen.height*uv.y);
                g.ui.PlaceCrosshair(pointer);
                var rendered=RectTransformUtility.WorldToScreenPoint(null,cross.position);
                Check(Vector2.Distance(pointer,rendered)<1,"Crosshair matches screen point "+pointer);
            }
            Check(r.Grounded && g.Distance>.6f,"Automatic forward acceleration on roof");
            Check(g.director.units.Count==8 && g.director.Gap>0,"Squad and Chaser");
            Check(g.director.chaser.GetComponentsInChildren<HingeJoint2D>().Length==8,"Ragdoll joint count");
            g.Pause(true);
            Check(Time.timeScale==0 && g.Paused,"Pause");
            g.Pause(false);
            Check(Time.timeScale==1 && g.Active,"Resume");
            Check(r.core.Trigger(0) && !r.core.Trigger(0) && r.core.Energy==75,"Overclock cost and cooldown");
            for(int j=0;j<35;j++) yield return null;
            Check(Mathf.Abs(Time.timeScale-.08f)<.001f && Mathf.Abs(Time.fixedDeltaTime-.0016f)<.0001f,"Time and physics synchronization");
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
            Check(r.core.Trigger(3) && r.Body.mass==10 && r.Body.gravityScale==KineticRunner.Gravity*5,"Density multiplication");
            r.core.Slam();
            Check(r.Body.mass==1 && !r.core.Anchored,"Anchor release");
            r.core.Tick(6);
            Check(r.core.Trigger(4) && r.core.Tethered,"Tether joint attached");
            r.core.Tick(6);
            Check(!r.core.Tethered,"Tether detached");
            g.aim=Vector2.right;
            var bolt=KineticBolt.Spawn(g,r.Body.position+Vector2.right*2,Vector2.left,Shot.Hostile,null);
            Check(r.core.Trigger(5) && bolt.GetComponent<Rigidbody2D>().linearVelocity.x>0,"Repulsor redirects incoming bolt");
            Check(CombatSystem.Momentum(2,new Vector2(3,4))==19,"Melee momentum scaling");
            for(int i=0;i<5;i++)
            {
                g.ResetStage(true); g.weapon=i;
                var target=g.director.Spawn(i==3 ? Role.Drone:Role.Interceptor,3,i==3 ? 3:1);
                Physics2D.SyncTransforms();
                Check(g.runner.combat.Fire(Vector2.right) && !g.runner.combat.Fire(Vector2.right),"Recovery "+g.runner.combat.kit[i].Name);
                for(int j=0;j<19;j++) yield return null;
                Check(i==3 ? target.Body.bodyType==RigidbodyType2D.Dynamic && target.Body.position.y<2 :
                    target.Dead || target.Body.position.x>3.1f,"Combat response "+i);
            }
            g.ResetStage(true);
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
            for(int sector=0;sector<3;sector++)
            {
                g.sector=sector;
                g.ResetStage(true);
                g.weapon=2;
                g.runner.ReadKeyboard=false;
                float shift=sector*1.25f;
                bool vaulted=false,slid=false;
                float maxGap=0;
                int last=-1;
                for(int frame=0;frame<1500 && g.Active;frame++)
                {
                    float x=g.Distance;
                    maxGap=Mathf.Max(maxGap,g.director.Gap);
                    if((int)x/5!=last || frame%12==0 && (x>58 && x<67 || g.director.Gap<3))
                    {
                        last=(int)x/5;
                        Debug.Log($"ROUTE {sector} {g.runner.Body.position} {g.runner.Motion} {g.runner.Integrity} gap {g.director.Gap} hound {g.director.chaser.Body.position}");
                    }
                    bool slide=x>10.3f && x<19 || x>40 && x<50.3f || x>75 && x<79.5f || x>93 && x<97;
                    bool jump=Mathf.Abs(x-23-shift)<.45f || Mathf.Abs(x-58-shift)<.45f || Mathf.Abs(x-85-shift)<.45f;
                    bool roll=x>98 && g.runner.Body.linearVelocity.y < -10 && g.runner.Body.position.y<3;
                    g.runner.InputMove(jump,slide,roll);
                    foreach(var npc in g.director.units)
                    {
                        if(!npc || npc.Dead || npc.role!=Role.Interceptor) continue;
                        Vector2 delta=npc.Body.position-g.runner.Body.position;
                        if(delta.x>0 && delta.x<2.25f && Mathf.Abs(delta.y)<1.6f)
                            g.runner.combat.Melee();
                    }
                    if(x>14 && x<21 || x>28 && x<34 || x>50 && x<56 || x>60 && x<76 || x>84 && x<94)
                        g.runner.combat.Fire(Vector2.right);
                    if(x>25 && x<28 || x>81 && x<83) g.runner.core.Trigger(1);
                    if(x>52 && x<55) g.runner.core.Trigger(5);
                    vaulted|=g.runner.Motion==KineticRunner.Move.Vault;
                    slid|=g.runner.Low;
                    yield return null;
                }
                Check(vaulted && slid,"Route vault and slide "+sector);
                Check(maxGap<25,$"Chaser maintained pursuit in {sector}, maximum gap {maxGap:F1} m");
                Check(g.Distance>=EscapeGame.Finish && g.ui.Current==UIManager.Page.Result,
                    $"Extraction sector {sector} at {g.runner.Body.position} {g.ui.result}");
            }
            g.ResetStage(true);
            r=g.runner;
            r.ReadKeyboard=false;
            r.Impulse(Vector2.up*16);
            bool converted=false;
            for(int i=0;i<86;i++)
            {
                if(r.Body.linearVelocity.y < -10) r.InputMove(false,false,true);
                if(r.Motion==KineticRunner.Move.Roll && r.Body.linearVelocity.x>10) converted=true;
                yield return null;
            }
            Check(converted && r.Integrity==3,"Roll converts a high fall to forward speed");
            g.ResetStage(true);
            r=g.runner;
            r.ReadKeyboard=false;
            var wall=Art.Node(g.stage,"Wall test",2,2).gameObject;
            wall.layer=Layers.Ground;
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.5f,4);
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
            g.ResetStage(true);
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
            g.ResetStage(true);
            g.director.chaser.Contact(g.runner,null);
            Check(!g.Playing && g.ui.result.Contains("CAUGHT"),"Pursuer takedown");
        }
    }
}
