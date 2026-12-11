using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

namespace KineticShadow.UI
{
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
