using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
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
        public bool Playing { get; private set; }
        public bool Paused { get; private set; }
        public bool Active => Playing && !Paused;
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

        public void ResetStage(bool start)
        {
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
            runner = Art.Node(stage, "Courier", 0, .94f).gameObject.AddComponent<KineticRunner>();
            runner.Init(this);
            director = stage.gameObject.AddComponent<NPCDirector>();
            director.Init(this);
            view.orthographicSize = start ? 5.5f : 3.05f;
            view.transform.position = start ? new Vector3(4.8f,2,-10) : new Vector3(-1.35f,1.35f,-10);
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
                if (Playing) Pause(!Paused);
                else if (ui.Current != UIManager.Page.Main) ResetStage(false);
                return;
            }
            if (!Active) return;
            if (Mouse.current != null)
            {
                Vector2 pointer = view.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                aim = (pointer - (runner.Body.position + Vector2.up * .4f)).normalized;
            }
            if (runner.Body.position.y < -5) FinishRun("FELL BETWEEN TOWERS");
            else if (Distance >= Finish) FinishRun("EXTRACTION COMPLETE");
        }

        void LateUpdate()
        {
            if (!Active) return;
            Vector2 p = runner.Body.position;
            Vector3 goal = new(p.x + 4.8f, Mathf.Max(1.9f, p.y + .65f), -10);
            view.transform.position = Vector3.Lerp(view.transform.position, goal,
                1 - Mathf.Exp(-12 * Time.unscaledDeltaTime)) + fx.Shake;
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            Time.fixedDeltaTime = .02f;
            Cursor.visible = true;
        }
    }
}
