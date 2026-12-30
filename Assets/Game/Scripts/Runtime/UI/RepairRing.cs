using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    // Transparent center keeps the worker and the ground visible under the HUD.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RepairRing : MonoBehaviour
    {
        internal static readonly Color32 Mint=new(52,255,222,255);
        internal static readonly Color32 Amber=new(255,182,46,255);
        public Image progress;

        Transform owner;
        Canvas surface;

        internal void Bind(Transform root,Canvas ground)
        {
            owner=root;
            surface=ground;
        }

        void LateUpdate()
        {
            if(!surface) return;
            if(!owner) Destroy(surface.gameObject);
            else surface.enabled=owner.gameObject.activeInHierarchy;
        }

        public void SetProgress(float value,bool edge,bool done)
        {
            progress.color=done ? new Color32(72,255,117,255) : edge ? Amber : Mint;
            progress.fillAmount=value;
        }
    }
}
