using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace TrashEmpire
{
    internal enum Glyph { Plate, Blue, Circle, Coin, Trees, Bottle, Pack, Map, Gear, Shop, Team, Stick, Arrow, Tip, Green, Close, Paper, Work, Coral, Aqua, Stamp, Ticket, Fountain, Market, Carousel, Party, Helmet, Checklist, Truck, Gift,
        Crusher, Conveyor, Press, Sorter, Assistant, Loader, Worker, Porter,
        Speed, Factory, Power, Mold, Wallet, Vault, Bundle, Forklift,
        Block, Park, Playground, Supermarket, Industry, Warning, Wrench, Alarm,
        Clock, Recycle, Coins, DumpTruck, Magnet, Bolt, Filter, Plus, Navy, Ice, MintLine }

    internal sealed class HudProgressBar
    {
        readonly float width;
        readonly Image fill;
        public RectTransform Track { get; }

        public HudProgressBar(HudFactory ui, Transform parent, float x, float y, float width = 274)
        {
            this.width = width;
            Track = ui.Icon(parent, UiId.HudFactory_HudProgressBar_Track, x: x, y: y, width: width + 8).rectTransform;
            fill = ui.Icon(Track, UiId.HudFactory_HudProgressBar_Fill, width: width);
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 6;
            fill.rectTransform.pivot = new Vector2(0, .5f);
            fill.rectTransform.anchoredPosition = Vector2.left * (width / 2);
            Set(0);
        }

        public void Set(float fraction)
        {
            fill.enabled = fraction > 0;
            fill.rectTransform.sizeDelta = new Vector2(width * Mathf.Clamp01(fraction), 20);
        }
    }

    internal sealed partial class HudFactory : System.IDisposable
    {
        readonly IGameAudio audio;
        readonly System.Collections.Generic.Dictionary<string,UiPart> templates = new();
        static UiTheme theme;
        static UiTheme Theme => theme ? theme : theme=Resources.Load<UiTheme>("UiTheme");

        public static readonly Vector2 Center = new(.5f,.5f);
        public static readonly Vector2 Top = new(.5f,1);

        [VContainer.Inject]
        public HudFactory(IGameAudio audio)
        {
            this.audio=audio;
            foreach(var part in Theme.templates)
                templates.Add(part.key,part);
        }

        // Sprite, font and prefab assets belong to Unity's resource loader.
        public void Dispose() => templates.Clear();

        public Canvas CanvasRoot()
        {
            var canvas=Object.Instantiate(templates[UiId.ShiftHud_Root].transform.parent.GetComponent<Canvas>());
            canvas.name="City HUD";
            return canvas;
        }

        // Claim the authored child on the first bind. Repeating rows clone the same
        // prefab subtree. Conditional children stay hidden until explicitly bound.
        RectTransform Bind(Transform parent,string id,float? x,float? y,float? width,float? height)
        {
            UiPart part=null;
            if(parent){
                foreach(Transform child in parent){
                    if(child.TryGetComponent<UiPart>(out var candidate) && !candidate.bound && candidate.key==id){
                        part=candidate;
                        break;
                    }
                }
            }
            if(!part){
                var source=templates[id];
                part=Object.Instantiate(source,parent,false);
                part.name=source.name;
            }
            part.bound=true;
            var rect=(RectTransform)part.transform;
            foreach(Transform child in rect)
                if(child.TryGetComponent<UiPart>(out _)) child.gameObject.SetActive(false);
            rect.SetAsLastSibling();
            if(x.HasValue || y.HasValue)
                rect.anchoredPosition=new Vector2(x??rect.anchoredPosition.x,y??rect.anchoredPosition.y);
            if(width.HasValue || height.HasValue)
                rect.sizeDelta=new Vector2(width??rect.sizeDelta.x,height??rect.sizeDelta.y);
            part.gameObject.SetActive(true);
            return rect;
        }

        public RectTransform Rect(Transform parent,string id,string name=null,float? x=null,float? y=null,float? width=null,float? height=null)
        {
            var rect=Bind(parent,id,x,y,width,height);
            if(name!=null) rect.name=name;
            return rect;
        }

        public Image Item(Transform parent,string id,Cargo kind,float? x=null,float? y=null,float? width=null,float? height=null)
        {
            var image=Bind(parent,id,x,y,width,height).GetComponent<Image>();
            image.sprite=Theme.cargo[(int)kind];
            return image;
        }

        public Image Icon(Transform parent,string id,Glyph? glyph=null,float? x=null,float? y=null,float? width=null,float? height=null)
        {
            var image=Bind(parent,id,x,y,width,height).GetComponent<Image>();
            if(glyph.HasValue) image.sprite=Theme.icons[(int)glyph.Value];
            if(image.type==Image.Type.Sliced && (width.HasValue || height.HasValue)){
                Vector2 size=image.rectTransform.sizeDelta;
                image.pixelsPerUnitMultiplier=Mathf.Max(1.12f,60f/Mathf.Max(1,Mathf.Min(size.x,size.y)));
            }
            return image;
        }

        public Text Label(Transform parent,string id,string value,float? x=null,float? y=null,float? width=null,float? height=null,int? size=null)
        {
            var label=Bind(parent,id,x,y,width,height).GetComponent<Text>();
            label.text=value;
            if(size.HasValue){
                label.fontSize=label.resizeTextMaxSize=size.Value;
                label.resizeTextMinSize=Mathf.RoundToInt(size.Value*.75f);
            }
            label.font=label.fontSize>=20 ? Theme.display : Theme.body;
            var surface=parent.GetComponentInParent<Image>(true);
            if(surface && (surface.sprite==Theme.icons[(int)Glyph.Navy] ||
                surface.sprite==Theme.icons[(int)Glyph.Aqua] || surface.sprite==Theme.icons[(int)Glyph.Coral]))
                label.color=Color.white;
            else if(surface && (surface.sprite==Theme.icons[(int)Glyph.Ice] ||
                surface.sprite==Theme.icons[(int)Glyph.Paper] || surface.sprite==Theme.icons[(int)Glyph.Plate]))
                label.color=Theme.ink;
            return label;
        }

        public RectTransform Button(Transform parent,string id,UnityAction callback,Glyph? glyph=null,
            Sound sound=Sound.Click,float? x=null,float? y=null,float? width=null,float? height=null)
        {
            var image=Icon(parent,id,glyph==Glyph.Blue ? Glyph.Aqua : glyph,x,y,width,height);
            var button=image.GetComponent<Button>();
            button.onClick.AddListener(()=>audio.Play(sound));
            button.onClick.AddListener(callback);
            return image.rectTransform;
        }
    }
}
