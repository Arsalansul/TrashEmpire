using UnityEngine;

namespace TrashEmpire
{
    internal sealed class PanelArrival : MonoBehaviour
    {
        float elapsed;
        void Update()
        {
            elapsed+=Time.unscaledDeltaTime;
            float t=Mathf.Clamp01(elapsed/.17f)-1;
            transform.localScale=Vector3.one*(1+.07f*t*t*(2.4f*t+1.4f));
            if(t>=0) enabled=false;
        }
    }
}
