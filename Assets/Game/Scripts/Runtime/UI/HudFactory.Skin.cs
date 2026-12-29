using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudFactory
    {
        internal static readonly Color Glass=new Color32(255,255,255,244);
        internal static readonly Color Ink = new Color32(15,26,60,255);
        internal static readonly Color Ochre = new Color32(135,65,12,255);
        internal static readonly Color Pine = new Color32(0,100,78,255);
        internal static readonly Color Brick = new Color32(170,47,41,255);
        Texture2D skin;
        static readonly Glyph[] surfaces = {
            Glyph.Plate,Glyph.Blue,Glyph.Paper,Glyph.Work,Glyph.Coral,Glyph.Aqua,Glyph.Stamp,Glyph.Ticket,Glyph.Navy,Glyph.Ice,Glyph.MintLine
        };
        static bool IsSurface(Glyph glyph) => System.Array.IndexOf(surfaces,glyph)>=0;
        bool IsLight(Sprite sprite)
        {
            foreach(var id in surfaces) if(sprites[(int)id]==sprite) return true;
            return false;
        }

        void BuildSkin()
        {
            var art = Resources.Load<Texture2D>("ToyIcons");
            var icons = new[]{ Glyph.Fountain,Glyph.Market,Glyph.Carousel,Glyph.Party,
                Glyph.Coin,Glyph.Trees,Glyph.Bottle,Glyph.Pack,Glyph.Map,Glyph.Gear,Glyph.Shop,Glyph.Team,
                Glyph.Helmet,Glyph.Checklist,Glyph.Truck,Glyph.Gift };
            void Replace(Glyph id,Sprite sprite)
            {
                var old=sprites[(int)id];
                if(old) { if(Application.isPlaying) Object.Destroy(old); else Object.DestroyImmediate(old); }
                sprites[(int)id]=sprite;
            }
            float w=art.width/4f,h=art.height/4f;
            for(int i=0;i<icons.Length;i++)
                Replace(icons[i],Sprite.Create(art,new Rect(i%4*w+1,(3-i/4)*h+1,w-2,h-2),Center,100,0,SpriteMeshType.FullRect));

            var goods=Resources.Load<Texture2D>("CatalogIcons");
            // The first row of machines extends slightly below a quarter of the sheet.
            float[] cuts={0,.269f,.505f,.75f,1};
            for(int i=0;i<16;i++){
                int row=i/4;
                var cell=new Rect(i%4*goods.width/4f+1,(1-cuts[row+1])*goods.height+1,
                    goods.width/4f-2,(cuts[row+1]-cuts[row])*goods.height-2);
                Replace((Glyph)((int)Glyph.Crusher+i),Sprite.Create(goods,cell,Center,100,0,SpriteMeshType.FullRect));
            }

            var sheet=Resources.Load<Texture2D>("InterfaceIcons");
            float cellW=sheet.width/4f, cellH=sheet.height/4f;
            for(int i=0;i<16;i++){
                var rect=new Rect((i%4+.012f)*cellW,(3-i/4+.012f)*cellH,cellW*.976f,cellH*.976f);
                Replace((Glyph)((int)Glyph.Block+i),Sprite.Create(sheet,rect,Center,100,0,SpriteMeshType.FullRect));
            }

            // One shared nine-slice atlas. Keep the central four pixels flat for stretching.
            const int n=64;
            skin=new Texture2D(n*surfaces.Length,n,TextureFormat.RGBA32,false){name="City surfaces"};
            var colors=new[]{"F9FCFF","75F1CE","FFFFFF","65EBC7","FF4348","008A44","B1F6D9","FFD7BC","05263F","C9EBFF","58FCD0"};
            for(int i=0;i<surfaces.Length;i++){
                ColorUtility.TryParseHtmlString("#"+colors[i],out var face);
                var pixels=new Color32[n*n];
                float radius=surfaces[i]==Glyph.Stamp?10:23;
                for(int y=0;y<n;y++) for(int x=0;x<n;x++){
                    var p=new Vector2(Mathf.Abs(x-31.5f),Mathf.Abs(y-31.5f));
                    float d=radius-Vector2.Max(Vector2.zero,p-Vector2.one*(30-radius)).magnitude;
                    Color c=face;
                    bool paper=surfaces[i] is Glyph.Paper or Glyph.Plate;
                    float edge=Mathf.Clamp01(1-d/10f);
                    if(y>32){
                        float shine=Mathf.Exp(-Mathf.Pow((d-4)/2.3f,2));
                        c=Color.Lerp(face,Color.white,.48f*shine+.22f*(y-32)/32);
                    } else {
                        c=Color.Lerp(face,paper ? new Color(.29f,.65f,.92f) : Ink,
                            .08f*(32-y)/32+.30f*edge*edge);
                    }
                    if(d<1.5f) c=Color.Lerp(c,Ink,.12f);
                    if(surfaces[i]==Glyph.Stamp) c=Color.Lerp(face,Color.white,y/170f);
                    if(surfaces[i]==Glyph.Navy) c=Color.Lerp(face,new Color(0,.25f,.34f),y/80f);
                    if(surfaces[i]==Glyph.Aqua){
                        c=Color.Lerp(new Color(0,.42f,.19f),new Color(0,.69f,.28f),y/64f);
                        if(y<8) c*=.84f;
                        if(y>44 && d<4) c=Color.Lerp(c,Color.white,.17f);
                    }
                    if(surfaces[i]==Glyph.MintLine) c=face;
                    c.a=Mathf.Clamp01(d);
                    pixels[y*n+x]=c;
                }
                skin.SetPixels32(i*n,0,n,n,pixels);
                Replace(surfaces[i],Sprite.Create(skin,new Rect(i*n,0,n,n),Center,100,0,SpriteMeshType.FullRect,Vector4.one*30));
            }
            skin.Apply(false,true);
        }

        Material stickerMaterial;
        public Image Sticker(Transform parent,Glyph icon,float x,float y,float size)
        {
            if(!stickerMaterial) stickerMaterial=new Material(Resources.Load<Shader>("Sticker"));
            var rim=Icon(parent,icon,x,y,size,size);
            rim.material=stickerMaterial;
            var shadow=rim.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(.02f,.055f,.12f,.35f);
            shadow.effectDistance=new Vector2(0,-4);
            var outline=rim.gameObject.AddComponent<Outline>();
            outline.effectColor=Color.white;
            outline.effectDistance=Vector2.one*2.6f;
            return Icon(parent,icon,x,y,size,size);
        }

        public static void Floating(Text label)
        {
            label.color=Ink;
            if(!label.TryGetComponent<Outline>(out var outline)) outline=label.gameObject.AddComponent<Outline>();
            outline.effectColor=Color.white;
            outline.effectDistance=Vector2.one*2.2f;
        }

        public void Frame(RectTransform card,float headerY,float height)
        {
            float width=card.sizeDelta.x;
            var shadow=card.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0.05f,.08f,.13f,.33f);
            shadow.effectDistance=new Vector2(0,-7);
            card.GetComponent<Image>().sprite=sprites[(int)Glyph.Ice];
            Icon(card,Glyph.Navy,0,headerY,width+2,height);
            if(width>600 && height<120) Icon(card,Glyph.MintLine,0,headerY-height/2+10,150,4);
            card.gameObject.AddComponent<PanelArrival>();
        }
    }
}
