using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName="Trash Empire/UI Theme")]
    public sealed class UiTheme : ScriptableObject
    {
        public Font body, display;
        public Color glass = new Color32(255,255,255,244);
        public Color ink = new Color32(15,26,60,255);
        public Color ochre = new Color32(135,65,12,255);
        public Color pine = new Color32(0,100,78,255);
        public Color brick = new Color32(170,47,41,255);
        public Sprite[] icons, cargo;
        public UiPart[] templates;
    }
}
