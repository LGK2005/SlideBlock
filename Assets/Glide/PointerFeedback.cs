using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlideLab
{
    [RequireComponent(typeof(Button))]
    public sealed class PointerFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool Hovered {get;private set;}
        public bool lift;
        Button button;
        Vector3 initialScale;
        void Awake(){button=GetComponent<Button>();initialScale=transform.localScale;}
        public void OnPointerEnter(PointerEventData data)=>Set(true);
        public void OnPointerExit(PointerEventData data)=>Set(false);
        void OnDisable()=>Set(false);
        void Set(bool value){
            if(Hovered==value)return;
            Hovered=value;
            if(lift)transform.localPosition+=Vector3.up*(value?6:-6);
            else transform.localScale=initialScale*(value&&button.interactable?1.035f:1);
        }
    }
}
