using UnityEngine;

namespace TrashEmpire
{
    public sealed class HydraulicPress : MonoBehaviour
    {
        public Transform ram, paper, plastic;
        public float top = 1.92f, stroke = 1.14f, bed = .49f;
        [Range(0,1)] public float feedEnd=.2f, bottom=.55f, liftEnd=.75f;

        internal void Draw(Workshop state, PlaygroundPlan plan)
        {
            float t = state.remaining > 0 ? Mathf.Clamp01(1-state.remaining/plan.pressSeconds) : 0;
            float down = Mathf.SmoothStep(0,1,Mathf.InverseLerp(feedEnd,bottom,t));
            float up = Mathf.SmoothStep(0,1,Mathf.InverseLerp(bottom,liftEnd,t));
            ram.localPosition = Vector3.up * (top-stroke*(down-up));
            bool active = state.remaining > 0;
            bool block = state.job == Cargo.Block;
            paper.gameObject.SetActive(active && !block);
            plastic.gameObject.SetActive(active && block);
            if (!active) return;
            var parcel = block ? plastic : paper;
            float x = Mathf.Lerp(plan.intake.x-plan.press.x,0,Mathf.InverseLerp(0,feedEnd,t))
                + Mathf.Lerp(0,plan.output.x-plan.press.x,Mathf.InverseLerp(liftEnd,1,t));
            parcel.localPosition = new Vector3(x,bed,-.42f);
            parcel.localScale = new Vector3(1.6f,Mathf.Lerp(3.4f,.9f,down),1.45f);
        }
    }
}
