using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TrashEmpire
{
    // Move only the illustration. The touch target stays in place.
    internal sealed class HudIconMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        RectTransform art;
        Vector2 origin;
        RectTransform dot;
        Image light;
        float elapsed;
        bool pressed;
        public bool Ready { get; private set; }

        public static HudIconMotion Attach(Image image)
        {
            var motion=image.transform.parent.GetComponent<HudIconMotion>();
            motion.art=image.rectTransform;
            motion.origin=motion.art.anchoredPosition;
            motion.elapsed=1;
            return motion;
        }

        public void SetReady(HudFactory ui,bool value)
        {
            if(Ready==value) return;
            Ready=value;
            if(value && !dot){
                var rim=ui.Icon(transform, UiId.HudIconMotion_SetReady_Rim);
                dot=rim.rectTransform;
                dot.name="Action ready";
                light=ui.Icon(dot, UiId.HudIconMotion_SetReady_Light);
                light.color=new Color32(23,244,98,255);
                ui.Icon(dot, UiId.HudIconMotion_SetReady_Circle);
            }
            if(dot) dot.gameObject.SetActive(value);
            elapsed=0;
            if(!value && !pressed){ elapsed=1; ResetArt(); }
        }

        void ResetArt()
        {
            if(!art) return;
            art.localScale=Vector3.one;
            art.anchoredPosition=origin;
            art.localRotation=Quaternion.identity;
        }

        void OnDisable()
        {
            pressed=false;
            ResetArt();
        }

        public void OnPointerDown(PointerEventData data)
        {
            if(data.button!=PointerEventData.InputButton.Left) return;
            pressed=true;
            art.localScale=Vector3.one*.86f;
        }

        public void OnPointerUp(PointerEventData data)
        {
            pressed=false;
            elapsed=0;
        }

        void Update()
        {
            if(!Ready && !pressed && elapsed>=.54f) return;
            elapsed+=Time.unscaledDeltaTime;
            if(Ready){
                float pulse=.5f+.5f*Mathf.Cos(elapsed*5f);
                dot.localScale=Vector3.one*(.86f+.22f*pulse);
                light.color=new Color(.05f,.94f,.32f,.35f+.65f*pulse);
            }
            if(pressed) return;
            float phase=Mathf.Min(1,(elapsed%3.6f)/.54f);
            float lift=Mathf.Pow(Mathf.Sin(phase*Mathf.PI),2);
            art.localScale=Vector3.one*(1+.09f*lift);
            art.anchoredPosition=origin+Vector2.up*(4*lift);
            art.localRotation=Quaternion.Euler(0,0,9*lift*Mathf.Sin(phase*2*Mathf.PI));
            if(!Ready && phase>=1) ResetArt();
        }
    }
}
