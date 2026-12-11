using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

namespace KineticShadow.UI
{
    /// <summary>
    /// Minimalist developer-first Cyberpunk Main Menu manager (Unity Canvas / uGUI).
    ///
    /// CANVAS VISUAL SETUP GUIDE (URP 2D / uGUI):
    /// 1. Canvas: Screen Space - Overlay, CanvasScaler = Scale With Screen Size (1920x1080, Match 0.5).
    /// 2. MainMenuPanel & Sub-Panels (LoadoutPanel, LocationsPanel, SettingsPanel):
    ///    - Anchor to Left Stretch: anchorMin = (0, 0), anchorMax = (0, 1), pivot = (0, 0.5).
    ///    - Position X = 0 when visible (width ~520px), with 72px left padding inside a VerticalLayoutGroup.
    /// 3. Menu Buttons (Play, Loadout, Locations, Settings, Quit):
    ///    - No textured button backgrounds: set Image color alpha = 0 (keep Raycast Target = true).
    ///    - Child TMP_Text: Left-aligned monospace font (e.g., JetBrains Mono / Share Tech Mono),
    ///      solid white (#F8FAFC) at ~0.72 alpha idle, shifting to neon cyan (#00F0FF) at 1.0 alpha on hover.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuManager : MonoBehaviour
    {
        public enum MenuPanelType
        {
            Main,
            Loadout,
            Locations,
            Settings
        }

        [Header("Sliding UI Panels (Left-Anchored RectTransforms)")]
        [SerializeField] private RectTransform mainMenuPanel;
        [SerializeField] private RectTransform loadoutPanel;
        [SerializeField] private RectTransform locationsPanel;
        [SerializeField] private RectTransform settingsPanel;

        [Header("Main Menu Raw-Text Buttons")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button loadoutButton;
        [SerializeField] private UnityEngine.UI.Button locationsButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("Sub-Panel Back Buttons (Optional)")]
        [SerializeField] private UnityEngine.UI.Button loadoutBackButton;
        [SerializeField] private UnityEngine.UI.Button locationsBackButton;
        [SerializeField] private UnityEngine.UI.Button settingsBackButton;

        [Header("Slide Transition Animation")]
        [Tooltip("Horizontal anchoredPosition.x when a panel is slid off-screen to the left.")]
        [SerializeField] private float hiddenOffsetX = -620f;

        [Tooltip("Horizontal anchoredPosition.x when a panel is active on the left side.")]
        [SerializeField] private float visibleOffsetX = 0f;

        [Min(0.05f)]
        [SerializeField] private float transitionDuration = 0.28f;

        [Header("Raw Text Hover Styling")]
        [SerializeField] private Color idleTextColor = new Color(0.973f, 0.98f, 0.988f, 0.72f); // Muted White
        [SerializeField] private Color hoverTextColor = new Color(0f, 0.941f, 1f, 1f);          // Neon Cyan (#00F0FF)
        [SerializeField] private float hoverSlideOffsetX = 10f;

        [Header("Scene Flow")]
        [Tooltip("Optional gameplay scene name loaded when Play is clicked (if empty, raises OnPlayRequested only).")]
        [SerializeField] private string gameplaySceneName = string.Empty;

        private RectTransform activePanel;
        private Coroutine transitionCoroutine;

        public MenuPanelType CurrentPanelType { get; private set; } = MenuPanelType.Main;

        public event Action OnPlayRequested;
        public event Action<MenuPanelType> OnPanelChanged;

        private void Awake()
        {
            ConfigureRawTextButton(playButton, HandlePlayClicked);
            ConfigureRawTextButton(loadoutButton, () => TransitionToPanel(MenuPanelType.Loadout));
            ConfigureRawTextButton(locationsButton, () => TransitionToPanel(MenuPanelType.Locations));
            ConfigureRawTextButton(settingsButton, () => TransitionToPanel(MenuPanelType.Settings));
            ConfigureRawTextButton(quitButton, HandleQuitClicked);

            ConfigureRawTextButton(loadoutBackButton, ReturnToMainMenu);
            ConfigureRawTextButton(locationsBackButton, ReturnToMainMenu);
            ConfigureRawTextButton(settingsBackButton, ReturnToMainMenu);

            InitializePanelPosition(mainMenuPanel, visible: true);
            InitializePanelPosition(loadoutPanel, visible: false);
            InitializePanelPosition(locationsPanel, visible: false);
            InitializePanelPosition(settingsPanel, visible: false);

            activePanel = mainMenuPanel;
            CurrentPanelType = MenuPanelType.Main;
        }

        private void OnDestroy()
        {
            RemoveListenerSafe(playButton);
            RemoveListenerSafe(loadoutButton);
            RemoveListenerSafe(locationsButton);
            RemoveListenerSafe(settingsButton);
            RemoveListenerSafe(quitButton);
            RemoveListenerSafe(loadoutBackButton);
            RemoveListenerSafe(locationsBackButton);
            RemoveListenerSafe(settingsBackButton);
        }

        public void ReturnToMainMenu()
        {
            TransitionToPanel(MenuPanelType.Main);
        }

        public void TransitionToPanel(MenuPanelType targetType)
        {
            RectTransform targetPanel = ResolvePanel(targetType);
            if (targetPanel == null || targetPanel == activePanel)
            {
                return;
            }

            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
            }

            RectTransform outgoing = activePanel;
            activePanel = targetPanel;
            CurrentPanelType = targetType;

            transitionCoroutine = StartCoroutine(SlidePanelsRoutine(outgoing, targetPanel));
            OnPanelChanged?.Invoke(targetType);
        }

        private void HandlePlayClicked()
        {
            OnPlayRequested?.Invoke();

            if (!string.IsNullOrWhiteSpace(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
        }

        private void HandleQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator SlidePanelsRoutine(RectTransform outgoing, RectTransform incoming)
        {
            if (incoming != null)
            {
                incoming.gameObject.SetActive(true);
                SetPanelX(incoming, hiddenOffsetX);
            }

            CanvasGroup outgoingGroup = outgoing != null ? GetOrAddCanvasGroup(outgoing) : null;
            CanvasGroup incomingGroup = incoming != null ? GetOrAddCanvasGroup(incoming) : null;

            float outgoingStartX = outgoing != null ? outgoing.anchoredPosition.x : visibleOffsetX;
            float elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(elapsed / transitionDuration);
                // Smooth cubic ease-out for crisp terminal feel
                float easedT = 1f - Mathf.Pow(1f - rawT, 3f);

                if (outgoing != null)
                {
                    SetPanelX(outgoing, Mathf.Lerp(outgoingStartX, hiddenOffsetX, easedT));
                    if (outgoingGroup != null) outgoingGroup.alpha = 1f - easedT;
                }

                if (incoming != null)
                {
                    SetPanelX(incoming, Mathf.Lerp(hiddenOffsetX, visibleOffsetX, easedT));
                    if (incomingGroup != null) incomingGroup.alpha = easedT;
                }

                yield return null;
            }

            if (outgoing != null)
            {
                SetPanelX(outgoing, hiddenOffsetX);
                if (outgoingGroup != null) outgoingGroup.alpha = 0f;
                outgoing.gameObject.SetActive(false);
            }

            if (incoming != null)
            {
                SetPanelX(incoming, visibleOffsetX);
                if (incomingGroup != null) incomingGroup.alpha = 1f;
            }

            transitionCoroutine = null;
        }

        private void InitializePanelPosition(RectTransform panel, bool visible)
        {
            if (panel == null)
            {
                return;
            }

            SetPanelX(panel, visible ? visibleOffsetX : hiddenOffsetX);
            CanvasGroup group = GetOrAddCanvasGroup(panel);
            group.alpha = visible ? 1f : 0f;
            panel.gameObject.SetActive(visible);
        }

        private RectTransform ResolvePanel(MenuPanelType type)
        {
            switch (type)
            {
                case MenuPanelType.Main: return mainMenuPanel;
                case MenuPanelType.Loadout: return loadoutPanel;
                case MenuPanelType.Locations: return locationsPanel;
                case MenuPanelType.Settings: return settingsPanel;
                default: return mainMenuPanel;
            }
        }

        private void ConfigureRawTextButton(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction onClick)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.AddListener(onClick);
            button.transition = UnityEngine.UI.Selectable.Transition.None;

            // Remove textured background visually while preserving raycast hit area
            UnityEngine.UI.Image bgImage = button.GetComponent<UnityEngine.UI.Image>();
            if (bgImage != null)
            {
                bgImage.color = new Color(0f, 0f, 0f, 0f);
                bgImage.raycastTarget = true;
            }

            MinimalTextHoverEffect hover = button.GetComponent<MinimalTextHoverEffect>();
            if (hover == null)
            {
                hover = button.gameObject.AddComponent<MinimalTextHoverEffect>();
            }

            hover.Configure(idleTextColor, hoverTextColor, hoverSlideOffsetX);
        }

        private static void RemoveListenerSafe(UnityEngine.UI.Button button)
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
            }
        }

        private static void SetPanelX(RectTransform rect, float x)
        {
            Vector2 pos = rect.anchoredPosition;
            pos.x = x;
            rect.anchoredPosition = pos;
        }

        private static CanvasGroup GetOrAddCanvasGroup(RectTransform panel)
        {
            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = panel.gameObject.AddComponent<CanvasGroup>();
            }
            return group;
        }
    }

    /// <summary>
    /// Raw monospace text hover effect: shifts color, opacity, and subtle left-offset
    /// on pointer hover with zero button background textures.
    /// </summary>
    public sealed class MinimalTextHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private TMP_Text label;
        private RectTransform labelRect;
        private Color idleColor = new Color(0.973f, 0.98f, 0.988f, 0.72f);
        private Color hoverColor = new Color(0f, 0.941f, 1f, 1f);
        private float hoverOffsetX = 10f;

        private Vector2 baseAnchoredPos;
        private bool isHovered;
        private bool initialized;

        public void Configure(Color idle, Color hover, float offsetX)
        {
            idleColor = idle;
            hoverColor = hover;
            hoverOffsetX = offsetX;
            CacheLabel();
            ApplyImmediate(false);
        }

        private void Awake()
        {
            CacheLabel();
        }

        private void OnEnable()
        {
            isHovered = false;
            ApplyImmediate(false);
        }

        private void Update()
        {
            if (!initialized || label == null)
            {
                return;
            }

            float t = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            label.color = Color.Lerp(label.color, isHovered ? hoverColor : idleColor, t);

            Vector2 targetPos = baseAnchoredPos + new Vector2(isHovered ? hoverOffsetX : 0f, 0f);
            labelRect.anchoredPosition = Vector2.Lerp(labelRect.anchoredPosition, targetPos, t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
        }

        private void CacheLabel()
        {
            if (initialized)
            {
                return;
            }

            label = GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                labelRect = label.rectTransform;
                baseAnchoredPos = labelRect.anchoredPosition;
                label.alignment = TextAlignmentOptions.Left;
                initialized = true;
            }
        }

        private void ApplyImmediate(bool hovered)
        {
            if (!initialized || label == null)
            {
                return;
            }

            label.color = hovered ? hoverColor : idleColor;
            labelRect.anchoredPosition = baseAnchoredPos + new Vector2(hovered ? hoverOffsetX : 0f, 0f);
        }
    }
}
