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
        public UIManager ui;
        public ParallaxController city;
        public readonly List<KineticCurvePlatform> curvePlatforms = new();
        public KineticCurvePlatform selectedPlatform;

        public bool Playing { get; private set; }
        public bool Paused { get; private set; }
        public bool Active => Playing && !Paused;
        public bool IsPointerOverCurveUI => ui && ui.PointerOverCurvePanel;
        public int sector, weapon, implant;
        public bool shake = true, rain = true;
        public Transform stage;
        public Vector2 aim = Vector2.right;
        public float Distance => runner.Body.position.x;
        public const float Finish = 108;

        void Awake()
        {
            Layers.Configure();
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = 60;
#endif
            clock = gameObject.AddComponent<TimeController>();
            fx = gameObject.AddComponent<KineticFXManager>();
            fx.Init(this);
            city = gameObject.AddComponent<ParallaxController>();
            city.Init(this);
            ui = gameObject.AddComponent<UIManager>();
            ui.Init(this);
            ResetStage(false);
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
            SelectCurvePlatform(null);
            if (stage)
            {
                stage.gameObject.SetActive(false);
                Destroy(stage.gameObject);
            }
            clock.ResetTime();
            Paused = false;
            Playing = start;
            stage = Art.Node(transform, "Rooftop");
            city.BuildRoute(stage, sector);
            runner = Art.Node(stage, "Courier", 0, 0.94f).gameObject.AddComponent<KineticRunner>();
            runner.Init(this);
            director = stage.gameObject.AddComponent<NPCDirector>();
            director.Init(this);
            view.orthographicSize = start ? 5.6f : 3.05f;
            view.transform.position = start ? new Vector3(3.6f, 2f, -10f) : new Vector3(-1.35f, 1.35f, -10f);
            if (!start) runner.Body.simulated = false;
            ui.Show(start ? UIManager.Page.Run : UIManager.Page.Main);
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
                if (selectedPlatform) { SelectCurvePlatform(null); return; }
                if (Playing) Pause(!Paused);
                else if (ui.Current != UIManager.Page.Main) ResetStage(false);
                return;
            }
            if (!Active) return;

            if (keys != null && keys.tabKey.wasPressedThisFrame)
            {
                SelectNearestCurvePlatform();
            }

            if (Mouse.current != null)
            {
                Vector2 pointer = view.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                aim = (pointer - (runner.Body.position + Vector2.up * 0.4f)).normalized;

                // During Sandevistan slow-mo, clicking a glowing CurvePlatform selects it for live curve editing!
                if (clock.Slow && Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverCurveUI)
                {
                    var hitCol = Physics2D.OverlapCircle(pointer, 0.75f, 1 << Layers.Ground);
                    if (hitCol && hitCol.TryGetComponent(out KineticCurvePlatform cp))
                    {
                        SelectCurvePlatform(cp);
                    }
                }
            }

            if (runner.Body.position.y < -5) FinishRun("FELL BETWEEN TOWERS");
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
            Time.timeScale = 1;
            Time.fixedDeltaTime = 0.02f;
            Cursor.visible = true;
        }
    }
}
