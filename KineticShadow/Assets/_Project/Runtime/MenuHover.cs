using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KineticShadow.Escape
{
    public sealed class MenuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        TMP_Text label;
        Vector2 home;
        Color idle;
        bool hover,selected;
        public void Bind(TMP_Text text)
        {
            label=text; home=label.rectTransform.anchoredPosition; idle=label.color;
        }
        public void OnPointerEnter(PointerEventData e) => hover=true;
        public void OnPointerExit(PointerEventData e) => hover=false;
        public void OnSelect(BaseEventData e) => selected=true;
        public void OnDeselect(BaseEventData e) => selected=false;
        void Update()
        {
            float t=1-Mathf.Exp(-Time.unscaledDeltaTime*20);
            label.color=Color.Lerp(label.color,hover||selected?Art.NeonPurple:idle,t);
            label.rectTransform.anchoredPosition=Vector2.Lerp(label.rectTransform.anchoredPosition,
                home+Vector2.right*(hover||selected?14:0),t);
        }
    }
}
