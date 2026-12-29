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
            Track = ui.Icon(parent, Glyph.Plate, x, y, width + 8, 29).rectTransform;
            fill = ui.Icon(Track, Glyph.Green, 0, 0, width, 20);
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
        readonly Sprite[] cargo = new Sprite[8];
        readonly Sprite[] sprites = new Sprite[System.Enum.GetValues(typeof(Glyph)).Length];
        readonly Font font = Resources.Load<Font>("NunitoBold");
        readonly Font display = Resources.Load<Font>("NunitoBlack");

        public static readonly Vector2 Center = new(.5f, .5f);
        public static readonly Vector2 Top = new(.5f, 1);

        [VContainer.Inject]
        public HudFactory(IGameAudio audio)
        {
            this.audio = audio;
            var goods = Resources.Load<Texture2D>("CargoIcons");
            for (int i=0;i<cargo.Length;i++)
                cargo[i] = Sprite.Create(goods,new Rect(i*64,0,64,64),Center);
            var atlas = Resources.Load<Texture2D>("CityHud");
            for (int i = 0; i < 16; i++)
            {
                var rect = new Rect(i % 4 * 128, (3 - i / 4) * 128, 128, 128);
                float edge = i == 0 ? 48 : i == 1 ? 40 : i == 14 ? 62 : 0;
                sprites[i] = Sprite.Create(atlas, rect, Center, 100, 0, SpriteMeshType.FullRect, Vector4.one * edge);
            }
            BuildSkin();
        }

        public void Dispose()
        {
            void Release(Sprite sprite){
                if(Application.isPlaying) Object.Destroy(sprite);
                else Object.DestroyImmediate(sprite);
            }
            if(stickerMaterial){
                if(Application.isPlaying) Object.Destroy(stickerMaterial); else Object.DestroyImmediate(stickerMaterial);
            }
            foreach (var icon in cargo) Release(icon);
            foreach (var sprite in sprites) Release(sprite);
            if(Application.isPlaying) Object.Destroy(skin); else Object.DestroyImmediate(skin);
        }

        public RectTransform Rect(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        public Image Item(Transform parent, Cargo kind, float x, float y, float size)
        {
            var image = Icon(parent,Glyph.Bottle,x,y,size,size);
            image.sprite = cargo[(int)kind];
            return image;
        }

        public Image Icon(Transform parent, Glyph glyph, float x, float y, float w, float h, Vector2? anchor = null)
        {
            var rect = Rect(parent, glyph.ToString(), anchor ?? Center, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprites[(int)glyph];
            image.raycastTarget = false;
            if (IsSurface(glyph))
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = Mathf.Max(1.12f,60f/Mathf.Min(w,h));
            }
            return image;
        }

        public Text Label(Transform parent, string value, float x, float y, float w, float h, int size)
        {
            var rect = Rect(parent, "Label", Center, x, y, w, h);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = size>=20 ? display : font;
            text.fontStyle = FontStyle.Normal;
            text.color = Ink;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = Mathf.RoundToInt(size * .75f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = value;
            for(var node=parent;node;node=node.parent)
                if(node.TryGetComponent<Image>(out var surface) && IsLight(surface.sprite)){
                    if(surface.sprite==sprites[(int)Glyph.Navy] || surface.sprite==sprites[(int)Glyph.Aqua] || surface.sprite==sprites[(int)Glyph.Coral])
                        text.color=Color.white;
                    return text;
                }
            text.color = Color.white;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(.8f, -1f);
            outline.effectColor = new Color32(5, 15, 49, 215);
            return text;
        }

        public RectTransform Button(Transform parent, Vector2 anchor, float x, float y, float w, float h, UnityAction callback, Glyph background = Glyph.Blue, Sound sound = Sound.Click)
        {
            var image = Icon(parent, background, x, y, w, h, anchor);
            image.raycastTarget = true;
            if(background==Glyph.Blue) image.sprite=sprites[(int)Glyph.Aqua];
            var button=image.gameObject.AddComponent<Button>();
            var colors=button.colors;
            colors.pressedColor=new Color32(198,218,231,255);
            colors.fadeDuration=.07f;
            button.colors=colors;
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => audio.Play(sound));
            button.onClick.AddListener(callback);
            return image.rectTransform;
        }
    }
}
