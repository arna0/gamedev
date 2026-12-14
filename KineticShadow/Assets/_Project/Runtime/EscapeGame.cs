using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace KineticShadow.Escape
{
    public static class Layers
    {
        public const int Runner = 8, Ground = 9, Destructible = 10, Projectile = 11,
            Squad = 12, Anchor = 13, Debris = 14, Rail = 15;
        public const int Solid = (1 << Ground) | (1 << Destructible);
        public static void Configure()
        {
            Physics2D.IgnoreLayerCollision(Runner, Rail, false);
            for (int a = Runner; a <= Debris; a++)
            for (int b = a; b <= Debris; b++)
            {
                bool ignore = a == Anchor || b == Anchor || a == Projectile && b == Projectile ||
                    a == Squad && b == Squad || b == Debris && a != Ground;
                Physics2D.IgnoreLayerCollision(a, b, ignore);
            }
        }
    }

    /// <summary>
    /// Root Game Controller for KINETIC SHADOW:
    /// Manages the animated Main Menu (with live NPCs, drones, rain, mist & beacons),
    /// 1-2 tactical implant loadout slots (implantA & optional implantB),
    /// seamless 1.5s cinematic run-start intro, Dual-Time Sandevistan, procedural audio, and Curve Editor.
    /// </summary>
    public sealed partial class EscapeGame : MonoBehaviour
    {
        public Camera view;
        public TMP_FontAsset font;
        public Material lit, unlit;
        public KineticSpriteVault sprites;
        public KineticRunner runner;
        public NPCDirector director;
        public KineticFXManager fx;
        public TimeController clock;
        public KineticAudio audioFx;
        public UIManager ui;
        public ParallaxController city;
        public readonly List<KineticCurvePlatform> curvePlatforms = new();
        public KineticCurvePlatform selectedPlatform;

        public bool Playing { get; private set; }
        public bool InIntro { get; private set; }
        public bool Paused { get; private set; }
        public bool Active => Playing && !LessonPaused && !Ending && !Paused && !InIntro && !Editing;
        public bool InputBlocked => Editing || Time.frameCount == selectionFrame;
        public bool Editing => selectedPlatform != null;
        public bool SelectingWithMouse => selectionFrame == Time.frameCount ||
            (clock.Slow && Mouse.current != null && Mouse.current.leftButton.isPressed &&
             Physics2D.OverlapCircle(view.ScreenToWorldPoint(Mouse.current.position.ReadValue()), 0.75f,
                 1 << Layers.Ground) is Collider2D hit && hit.GetComponent<KineticCurvePlatform>());
        int selectionFrame = -1;
        bool arrowHeldOnEntry;
        public const float LaunchX = 55f;
        [System.NonSerialized] public KineticCurvePlatform launcher;
        public float Checkpoint { get; private set; }
        public float RunSeconds { get; private set; }
        public int Retries { get; private set; }
        public bool Pursuit => director && director.chaser;
        public bool Won => (!Story || InRoom) && Distance >= LevelEnd;
        public float FirstEdge => 23.5f + sector * 1.25f;
        public float GlassX => 36.5f + sector * 1.25f;
        public string RetryTip => ui.result.Contains("BLACKOUT") ? "The blackout caught up. Dash through glass and keep moving. Retry gives you a 16 m lead."
            : ui.result.Contains("CAUGHT") ? "Use Slipstream to open a lead. Dash with C."
            : ui.result.Contains("CORE") ? "Slide past shields. Counter only with higher momentum."
            : airborneField || LastShortfall ? "Keep D held on the run-up. Aim near 45 degrees for distance, or dash before the field."
            : InRoom ? Room.Objective
            : Distance < 34 ? "Hold D and jump at the lip. Press C in the air for extra reach."
            : Distance < LandingX ? "Build speed before the field. For maximum distance, aim near 45 degrees."
            : "Hold Space at the ramp. Use C to rescue a short jump.";
        public bool IsPointerOverCurveUI => ui && ui.PointerOverCurvePanel;

        // Tactical Loadout: 1 Weapon + strictly 1 or 2 chosen Implants!
        public int sector, weapon;
        public int implantA = 0; // Slot 1 (SHIFT / 1) — default: Sandevistan
        public int implantB = -1; // Slot 2 (E / 2) — default: Density Anchor (-1 = single-implant run)
        public int implant => implantA; // Backwards-compatible alias

        public bool shake = true, rain = true, audioEnabled = true;
        public Transform stage;
        public Vector2 aim = Vector2.right;
        public float Distance => runner && runner.Body ? runner.Body.position.x : 0f;
        public const float Finish = Course.Finish;

        public ReflexWindow reflex;
        Coroutine introRoutine;

        public void EquipSlotA(int idx)
        {
            idx = Mathf.Clamp(idx, 0, 5);
            if (implantB == idx) implantB = implantA;
            implantA = idx;
        }

        public void EquipSlotB(int idx)
        {
            if (idx < 0) { implantB = -1; return; }
            idx = Mathf.Clamp(idx, 0, 5);
            if (idx == implantA) return;
            implantB = (implantB == idx) ? -1 : idx;
        }

        void Awake()
        {
            LoadCampaign();
            Layers.Configure();
            if (!view.TryGetComponent<AudioListener>(out _)) view.gameObject.AddComponent<AudioListener>();
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = 60;
#endif
            clock = gameObject.AddComponent<TimeController>();
            audioFx = gameObject.AddComponent<KineticAudio>();
            audioFx.Init(this);
            fx = gameObject.AddComponent<KineticFXManager>();
            fx.Init(this);
            city = gameObject.AddComponent<ParallaxController>();
            city.Init(this);
            reflex = new ReflexWindow(this);
            ui = gameObject.AddComponent<UIManager>();
            ui.Init(this);
            LoadComfort();
            ResetStage(false);
        }

        public void SetAudioEnabled(bool on)
        {
            audioEnabled = on;
            if (audioFx) audioFx.Enabled = on;
        }

        public void SelectCurvePlatform(KineticCurvePlatform platform)
        {
            if (platform && platform.IsLauncher && (platform!=NextField || Distance<platform.startPos.x)) return;
            if (platform) { reflex.Cancel(); runner.ClearBuffer(); }
            if (selectedPlatform && selectedPlatform.IsLauncher && runner) runner.Body.simulated=true;
            if (platform && platform.IsLauncher)
            {
                platform.Latch(runner);
                // Keep the transform and physics pose identical when parking the body.
                runner.transform.position=runner.Body.position;
                runner.Body.simulated=false;
            }
            if (selectedPlatform) selectedPlatform.SetSelected(false);
            selectedPlatform = platform;
            var k=Keyboard.current;
            arrowHeldOnEntry=platform && k!=null && (k.leftArrowKey.isPressed || k.rightArrowKey.isPressed);
            if (selectedPlatform) selectedPlatform.SetSelected(true);
            if (Playing && !Paused)
            {
                clock.Freeze(Editing && !platform.IsLauncher);
                selectionFrame = Time.frameCount;
                if (!Editing) SnapCamera();
            }
            if (ui) ui.SyncCurveEditor(selectedPlatform);
        }

        public void SelectNearestCurvePlatform()
        {
            if (curvePlatforms.Count == 0 || !runner) return;
            if (NextField && NextField.startPos.x-Distance<16f) { Cue("Run onto the launch field"); return; }
            KineticCurvePlatform best = null;
            float bestDist = 16f;
            Vector2 p = runner.Body.position;
            foreach (var cp in curvePlatforms)
            {
                if (!cp || cp.Released || cp.IsLauncher) continue;
                float d = Vector2.Distance(p, cp.transform.position);
                if (d < bestDist) { bestDist = d; best = cp; }
            }
            if (best) SelectCurvePlatform(best);
            else Cue("Move closer to a purple platform.");
        }

        public void ResetStage(bool start)
        {
            if (!start) { Training = Practice = false; Level = -1; }
            Leg=StoryLeg.Course;
            RouteId="";
            RoomHigh=RoomStarted=Bypass=ExtraLight=false;
            ClearStats();
            Retries = 0;
            RunSeconds = 0;
            Checkpoint = LevelStart;
            BuildStage(start, false);
        }

        public void Retry()
        {
            Retries++;
            BuildStage(true, true);
        }

        // A closer running view makes footwork legible. Pull back continuously
        // for a ballistic crossing, without changing the action-camera framing.
        const float RunSize=4.82f;
        float cameraLead;
        void SnapCamera()
        {
            cameraLead=3.4f;
            Vector2 pos = runner.Body.position;
            view.orthographicSize = RunSize;
            view.transform.position = new Vector3(pos.x + 3.4f, Mathf.Max(1.9f, pos.y + 0.75f), -10f);
        }

        void BuildStage(bool start, bool retry)
        {
            if (introRoutine != null) { StopCoroutine(introRoutine); introRoutine = null; }
            SelectCurvePlatform(null);
            if (stage)
            {
                stage.gameObject.SetActive(false);
                Destroy(stage.gameObject);
            }
            if (!InRoom) audioFx.StopScore();
            Playing = false;
            clock.ResetTime();
            Paused = false;
            InIntro = false;

            fx.ClearGlass();
            stage = Art.Node(transform, "Rooftop");
            if (InRoom)
            {
                fields=Room.HasField ? new KineticCurvePlatform[1] : System.Array.Empty<KineticCurvePlatform>();
                city.BuildRoom(stage,Room);
            }
            else
            {
                if (fields.Length!=Course.Pads.Length) fields=new KineticCurvePlatform[Course.Pads.Length];
                city.BuildRoute(stage, sector);
            }
            runner = Art.Node(stage, "Courier", Checkpoint, 0.94f).gameObject.AddComponent<KineticRunner>();
            runner.Init(this);
            RestoreCourse();
            UpdateFieldGravity();
            reflex.Reset();
            if (InRoom) { roomMessage=false; RestoreRoom(); }
            PrepareChapter();
            director = stage.gameObject.AddComponent<NPCDirector>();
            director.Init(this);

            if (retry || Training)
            {
                if (Training) PrepareTraining();
                Playing = true;
                SnapCamera();
                ui.Show(UIManager.Page.Run);
                if (Teaching && Checkpoint==0) BeginLesson();
            }
            else if (start)
            {
                introRoutine = StartCoroutine(Story ? BeginMission() : PlayStartIntro());
            }
            else
            {
                runner.Body.simulated = false;
                runner.ReadKeyboard = false;
                runner.IntroCrouching = false;
                view.orthographicSize = 3.25f;
                view.transform.position = new Vector3(-1.35f, 1.35f, -10f);
                ui.Show(UIManager.Page.Main);
            }
        }

        IEnumerator PlayStartIntro()
        {
            InIntro = true;
            Playing = false;
            runner.Body.simulated = true;
            runner.ReadKeyboard = false;
            runner.IntroCrouching = true;

            ui.Show(UIManager.Page.Intro);
            Vector3 startCam = new(-0.5f, 1.35f, -10f);
            view.transform.position = startCam;
            view.orthographicSize = 3.15f;

            float t = 0f;
            while (t < 0.48f)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / 0.48f);
                ui.SetIntroProgress(u, 1f - u);
                view.orthographicSize = Mathf.Lerp(3.05f, 3.35f, u);
                view.transform.position = Vector3.Lerp(startCam, new Vector3(0.15f, 1.30f, -10f), u);
                yield return null;
            }

            ui.SetIntroProgress(1f, 0f);
            runner.IntroCrouching = false;
            if (audioFx) audioFx.PlaySandevistan(true);
            fx.Shockwave(runner.Body.position, Art.NeonPurple, 6.2f);
            fx.Shockwave(runner.Body.position, Art.NeonLavender, 3.8f);
            fx.Sparks(runner.Body.position, Art.NeonPurple, 20);
            fx.Flash(runner.Body.position, Art.NeonPurple);
            runner.Impulse(new Vector2(6.6f, 8.6f));
            runner.rig.ForceSandevistanFlash(0.65f);

            Vector3 launchCam = view.transform.position;
            float launchSize = view.orthographicSize;
            t = 0f;
            while (t < 0.96f)
            {
                t += Time.deltaTime;
                float u = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.96f), 3f);
                Vector2 rp = runner.Body.position;
                Vector3 gameGoal = new(rp.x + 3.4f, Mathf.Max(1.9f, rp.y + 0.75f), -10f);
                view.transform.position = Vector3.Lerp(launchCam, gameGoal, u) + fx.Shake;
                view.orthographicSize = Mathf.Lerp(launchSize, RunSize, u);
                if (t > 0.65f) ui.SetIntroProgress(1f - Mathf.InverseLerp(0.65f, 0.96f, t), 0f);
                yield return null;
            }

            ui.SetIntroProgress(0f, 0f);
            InIntro = false;
            Playing = true;
            runner.ReadKeyboard = true;

            ui.Show(UIManager.Page.Run);
            introRoutine = null;
        }

        public void Pause(bool pause)
        {
            if (!Playing) return;
            Paused = pause;
            if (pause) runner.ClearBuffer();
            clock.Freeze(pause || LessonPaused || ReadingWarning);
            ui.Show(pause ? UIManager.Page.Pause : UIManager.Page.Run);
        }

        public void FinishRun(string result)
        {
            if (!Active) return;
            SelectCurvePlatform(null);
            reflex.Cancel();
            Playing = false;
            clock.Freeze(true);
            ui.result = result;
            audioFx.PlayResult(Won);
            ui.Show(UIManager.Page.Result);
        }

        public void CloseCurve()
        {
            bool atPad = Editing && selectedPlatform.IsLauncher && Distance >= selectedPlatform.startPos.x - 5f;
            SelectCurvePlatform(null);
            if (atPad) Pause(true);
        }

        public void ApplyCurve()
        {
            if (!Editing) return;
            if (selectedPlatform.IsLauncher)
            {
                LaunchField(selectedPlatform);
                return;
            }
            SelectCurvePlatform(null);
            audioFx.PlayTune();
        }

        void Update()
        {
            CountTime();
            if (Ending) return;
            var keys = Keyboard.current;
            if (InIntro) return;
            if ((LessonPaused || Editing) && !Paused && keys!=null && keys.rKey.wasPressedThisFrame)
            {
                Retry();
                return;
            }
            if (LessonPaused) { ReadLesson(keys); return; }
            if (ui.Current==UIManager.Page.Result && Story && Won && Level<4 && keys!=null && keys.enterKey.wasPressedThisFrame)
            {
                StartMission(Level+1);
                return;
            }
            if (keys != null && keys.rKey.wasPressedThisFrame &&
                (Active || ui.Current == UIManager.Page.Result))
            {
                if (ReflexLessonActive) { EndReflexLesson(false); StartReflexLesson(); }
                else if (Won || Training) ResetStage(true); else Retry();
                return;
            }
            if (Editing)
            {
                if (selectedPlatform.IsLauncher)
                {
                    float span = selectedPlatform.Gap + 6;
                    view.orthographicSize = Mathf.Max(7.2f, (span + 11f) / (2f * view.aspect));
                    view.transform.position = new Vector3(selectedPlatform.startPos.x + span * 0.5f - 2f, 2.7f, -10);
                    if (keys != null && keys.hKey.wasPressedThisFrame) { Assist(); return; }
                    bool adjusting=keys!=null && (keys.leftArrowKey.isPressed || keys.rightArrowKey.isPressed);
                    if (!adjusting) arrowHeldOnEntry=false;
                    if (adjusting && !arrowHeldOnEntry)
                    {
                        selectedPlatform.SetAngle(selectedPlatform.Angle+
                            (keys.leftArrowKey.isPressed ? -1 : 1)*RealStep*33f);
                        ui.SyncCurveEditor(selectedPlatform);
                    }
                }
                if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame))
                    ApplyCurve();
                else if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame))
                    CloseCurve();
                return;
            }
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                if (InIntro) return;

                if (Playing) Pause(!Paused);
                else if (ui.Current != UIManager.Page.Main) ResetStage(false);
                return;
            }
            if (!Active) return;

            if (keys != null && keys.tKey.wasPressedThisFrame) ShowTelemetry = !ShowTelemetry;
            if (Training) { UpdateTraining(keys); return; }
            if (ReflexLessonActive) { TickReflexLesson(keys); return; }
            ReadResponse(keys);
            TickCourse();
            if (Story && !Editing) TickMission();
            if (!Active) return;

            if (keys != null && keys.tabKey.wasPressedThisFrame)
            {
                SelectNearestCurvePlatform();
                if (audioFx) audioFx.PlayUI();
                return;
            }

            if (Mouse.current != null)
            {
                Vector2 pointer = view.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                aim = (pointer - (runner.Body.position + Vector2.up * 0.4f)).normalized;

                if (clock.Slow && Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverCurveUI)
                {
                    var hitCol = Physics2D.OverlapCircle(pointer, 0.75f, 1 << Layers.Ground);
                    if (hitCol && hitCol.TryGetComponent(out KineticCurvePlatform cp))
                    {
                        SelectCurvePlatform(cp);
                        if (audioFx) audioFx.PlayUI();
                    }
                }
            }

            if (runner.Body.position.y < -5f) FinishRun("FELL BETWEEN TOWERS");
            else if (!TryEnterRelayRoom() && Won) StartCoroutine(Extract());
        }

        void LateUpdate()
        {
            if (!Active) return;
            reflex.Tick();
            Vector2 p = runner.Body.position;
            float dt=Mathf.Min(RealStep,.05f);
            float vx=runner.Body.linearVelocity.x;
            float desiredLead=Mathf.Clamp(vx*.24f+runner.Facing*1.45f,-4.9f,4.9f);
            if(runner.InFlight) desiredLead=Mathf.Clamp(vx*.33f,-5,5);
            cameraLead=Mathf.Lerp(cameraLead,desiredLead,1-Mathf.Exp(-dt*7));
            float h=Mathf.Max(1.9f,p.y*.60f+1);
            // Follow sustained climbs fully and absorb small jumps.
            h=Mathf.Max(h,p.y-1.15f);
            if(runner.InFlight && runner.Body.linearVelocity.y<0) h=Mathf.Max(1.9f,h-.47f);
            Vector3 goal=new(p.x+cameraLead,h,-10);
            if (reflex.Live) goal = new Vector3(p.x + Mathf.Clamp(reflex.Offset.x * .42f,-2.4f,2.4f), p.y+.45f,-10);
            Vector3 next=Vector3.Lerp(view.transform.position,goal,1f-Mathf.Exp(-(reflex.Live ? 12 : Relaxed ? 7 : 10)*dt));
            // Keep the runner inside the unobstructed portion of the game view.
            next.y=Mathf.Clamp(next.y,p.y-view.orthographicSize*.54f,p.y+view.orthographicSize*.56f);
            float safeWidth=view.orthographicSize*view.aspect*.72f;
            next.x=Mathf.Clamp(next.x,p.x-safeWidth,p.x+safeWidth);
            view.transform.position=next+fx.Shake;
            float targetSize = reflex.Live ? (ReducedFX || Relaxed ? 4.35f : 3.35f) : (runner.InFlight ? 5.6f : RunSize) + (Relaxed ? 0 : fx.CameraZoomOffset);
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, targetSize, 1f - Mathf.Exp(-(reflex.Live ? 10f : 6f) * RealStep));
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            Physics2D.gravity = new Vector2(0f, -9.81f);
            Cursor.visible = true;
        }
    }
}
