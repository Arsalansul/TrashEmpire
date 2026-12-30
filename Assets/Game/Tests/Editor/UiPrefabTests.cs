using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire.Tests
{
    public sealed class UiPrefabTests
    {
        [Test]
        public void EveryBindingHasExactlyOnePrefabAndAllSpritesAreImported()
        {
            var theme=Resources.Load<UiTheme>("UiTheme");
            Assert.IsTrue(theme && theme.body && theme.display);
            var keys=typeof(UiId).GetFields(BindingFlags.Static|BindingFlags.NonPublic)
                .Select(f=>(string)f.GetRawConstantValue());
            CollectionAssert.AreEquivalent(keys,theme.templates.Select(t=>t.key));
            Assert.AreEqual(System.Enum.GetValues(typeof(Glyph)).Length,theme.icons.Length);
            foreach(Glyph id in System.Enum.GetValues(typeof(Glyph)))
                Assert.AreEqual(id.ToString(),theme.icons[(int)id].name);
            for(int i=0;i<8;i++) Assert.AreEqual("Cargo"+i,theme.cargo[i].name);
            foreach(var image in theme.templates.Select(p=>p.GetComponent<Image>()).Where(i=>i && i.type==Image.Type.Sliced))
                Assert.IsTrue(image.sprite && image.sprite.border.x>0,image.name);
        }

        [Test]
        public void HudAndMapFillTheSafeAreaWithoutAnOpaqueBackdrop()
        {
            using var ui=new HudFactory(null);
            var canvas=ui.CanvasRoot();
            try{
                var root=ui.Rect(canvas.transform,UiId.ShiftHud_Root);
                var play=ui.Rect(root,UiId.ShiftHud_Play);
                var overlay=ui.Rect(root,UiId.HudMenus_Open_Overlay);
                foreach(var rect in new[]{root,play,overlay}){
                    Assert.AreEqual(Vector2.zero,rect.anchorMin);
                    Assert.AreEqual(Vector2.one,rect.anchorMax);
                    Assert.AreEqual(Vector2.zero,rect.sizeDelta);
                }
                Assert.Zero(overlay.GetComponent<Image>().color.a);
                Assert.AreEqual(1,canvas.transform.childCount);
                Assert.AreEqual(2,root.childCount);
            }finally{Object.DestroyImmediate(canvas.gameObject);}
        }

        [Test]
        public void RepeatedRowsBindIndependentlyAndUseContrastingText()
        {
            using var ui=new HudFactory(null);
            var host=new GameObject("Test",typeof(RectTransform));
            try{
                foreach(var background in new[]{Glyph.Blue,Glyph.Ice}){
                    var row=ui.Icon(host.transform,UiId.CityPanel_Show_Row);
                    var button=ui.Button(row.transform,UiId.CityPanel_Show_Path,()=>{},background);
                    var label=ui.Label(button,UiId.CityPanel_Show_Civiccancel2,"Path");
                    Assert.AreEqual(background==Glyph.Blue ? Color.white : HudFactory.Ink,label.color);
                    Assert.AreEqual(1,button.childCount);
                }
                Assert.AreEqual(2,host.transform.childCount);
            }finally{Object.DestroyImmediate(host);}
        }
    }
}
