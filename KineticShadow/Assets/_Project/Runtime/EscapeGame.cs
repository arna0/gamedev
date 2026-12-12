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
            Squad = 12, Anchor = 13, Debris = 14;
        public const int Solid = (1 << Ground) | (1 << Destructible);
        public static void Configure()
        {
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
    public sealed class EscapeGame : MonoBehaviour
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
        public bool Active => Playing && !Paused && !InIntro;
        public bool IsPointerOverCurveUI => ui && ui.PointerOverCurvePanel;

        // Tactical Loadout: 1 Weapon + strictly 1 or 2 chosen Implants!
        public int sector, weapon;
        public int implantA = 0; // Slot 1 (SHIFT / 1) — default: Sandevistan
        public int implantB = 3; // Slot 2 (E / 2) — default: Density Anchor (-1 = single-implant run)
        public int implant => implantA; // Backwards-compatible alias

        public bool shake = true, rain = true, audioEnabled = true;
        public Transform stage;
        public Vector2 aim = Vector2.right;
        public float Distance => runner && runner.Body ? runner.Body.position.x : 0f;
        public const float Finish = 145f;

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
            Layers.Configure();
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = 60;
#endif
            clock = gameObject.AddComponent<TimeController>();
            audioFx = gameObject.AddComponent<KineticAudio>();
            audioFx.Init();
            fx = gameObject.AddComponent<KineticFXManager>();
            fx.Init(this);
            city = gameObject.AddComponent<ParallaxController>();
            city.Init(this);
            ui = gameObject.AddComponent<UIManager>();
            ui.Init(this);
            ResetStage(false);
        }

        public void SetAudioEnabled(bool on)
        {
            audioEnabled = on;
            if (audioFx) audioFx.Enabled = on;
        }

        public void SelectCurvePlatform(KineticCurvePlatform platform)
        {
            if (selectedPlatform) selectedPlatform.SetSelected(false);
            selectedPlatform = platform;
            if (selectedPlatform) selectedPlatform.SetSelected(true);
            if (ui) ui.SyncCurveEditor(selectedPlatform);
        }

        public void SelectNearestCurvePlatform()
        {
            if (curvePlatforms.Count == 0 || !runner) return;
            if (selectedPlatform != null)
            {
                int idx = curvePlatforms.IndexOf(selectedPlatform);
                SelectCurvePlatform(curvePlatforms[(idx + 1) % curvePlatforms.Count]);
                return;
            }
            KineticCurvePlatform best = null;
            float bestDist = float.MaxValue;
            Vector2 p = runner.Body.position;
            foreach (var cp in curvePlatforms)
            {
                if (!cp) continue;
                float d = Vector2.Distance(p, cp.transform.position);
                if (d < bestDist) { bestDist = d; best = cp; }
            }
            SelectCurvePlatform(best);
        }

        public void ResetStage(bool start)
        {
            if (introRoutine != null) { StopCoroutine(introRoutine); introRoutine = null; }
            SelectCurvePlatform(null);
            if (stage)
            {
                stage.gameObject.SetActive(false);
                Destroy(stage.gameObject);
            }
            clock.ResetTime();
            Paused = false;
            InIntro = false;
            Playing = false;

            stage = Art.Node(transform, "Rooftop");
            city.BuildRoute(stage, sector);
            runner = Art.Node(stage, "Courier", 0f, 0.94f).gameObject.AddComponent<KineticRunner>();
            runner.Init(this);
            director = stage.gameObject.AddComponent<NPCDirector>();
            director.Init(this);

            if (start)
            {
                introRoutine = StartCoroutine(PlayStartIntro());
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
                t += Time.unscaledDeltaTime;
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
                t += Time.unscaledDeltaTime;
                float u = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.96f), 3f);
                Vector2 rp = runner.Body.position;
                Vector3 gameGoal = new(rp.x + 3.4f, Mathf.Max(1.9f, rp.y + 0.75f), -10f);
                view.transform.position = Vector3.Lerp(launchCam, gameGoal, u) + fx.Shake;
                view.orthographicSize = Mathf.Lerp(launchSize, 5.6f, u);
                if (t > 0.65f) ui.SetIntroProgress(1f - Mathf.InverseLerp(0.65f, 0.96f, t), 0f);
                yield return null;
            }

            ui.SetIntroProgress(0f, 0f);
            InIntro = false;
            Playing = true;
            runner.ReadKeyboard = true;
            director.SpawnSquad();
            ui.Show(UIManager.Page.Run);
            introRoutine = null;
        }

        public void Pause(bool pause)
        {
            if (!Playing) return;
            Paused = pause;
            clock.Freeze(pause);
            ui.Show(pause ? UIManager.Page.Pause : UIManager.Page.Run);
        }

        public void FinishRun(string result)
        {
            if (!Active) return;
            SelectCurvePlatform(null);
            Playing = false;
            clock.Freeze(true);
            ui.result = result;
            ui.Show(UIManager.Page.Result);
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                if (InIntro) return;
                if (selectedPlatform) { SelectCurvePlatform(null); return; }
                if (Playing) Pause(!Paused);
                else if (ui.Current != UIManager.Page.Main) ResetStage(false);
                return;
            }
            if (!Active) return;

            if (keys != null && keys.tabKey.wasPressedThisFrame)
            {
                SelectNearestCurvePlatform();
                if (audioFx) audioFx.PlayUI();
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
            else if (Distance >= Finish) FinishRun("EXTRACTION COMPLETE");
        }

        void LateUpdate()
        {
            if (!Active) return;
            Vector2 p = runner.Body.position;
            float lookAheadX = runner.Facing * 3.4f + Mathf.Clamp(runner.Body.linearVelocity.x * 0.16f, -2.5f, 2.5f);
            Vector3 goal = new(p.x + lookAheadX, Mathf.Max(1.9f, p.y + 0.75f), -10f);
            view.transform.position = Vector3.Lerp(view.transform.position, goal,
                1f - Mathf.Exp(-10f * Time.unscaledDeltaTime)) + fx.Shake;

            float targetSize = 5.6f + fx.CameraZoomOffset;
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, targetSize, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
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
