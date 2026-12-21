using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class RecipeSigns
    {
        readonly RectTransform[] signs = new RectTransform[4];
        readonly Vector3[] locations;
        readonly Text[] labels = new Text[5];
        readonly GameText text;
        readonly ShiftConfig config;
        readonly CityShift scene;
        readonly Playground yard;
        readonly FactorySession factory;

        public RecipeSigns(HudFactory ui, Transform play, GameText text, CityShift scene, Playground yard, FactorySession factory)
        {
            this.scene = scene;
            this.text = text;
            this.yard = yard;
            this.factory = factory;
            config = scene.config;
            locations = new[] {scene.crusher,config.playground.origin+config.playground.press,
                config.factory.sortingPosition,config.factory.moldingPosition};
            for (int i=0;i<4;i++)
                signs[i] = ui.Icon(play,Glyph.Plate,0,0,242,i==1 ? 94 : 57).rectTransform;

            void Row(int id, int sign, int y, Cargo input, Cargo output)
            {
                ui.Item(signs[sign],input,-94,y,37);
                ui.Item(signs[sign],output,94,y,37);
                labels[id] = ui.Label(signs[sign],"",0,y,150,40,16);
            }
            Row(0,0,0,Cargo.Bottle,Cargo.Flakes);
            Row(1,1,20,Cargo.Flakes,Cargo.Block);
            Row(2,1,-20,Cargo.Cardboard,Cargo.Bale);
            Row(3,2,0,Cargo.Glass,Cargo.SortedGlass);
            Row(4,3,0,Cargo.Block,Cargo.Crate);
            Translate();
        }

        public void Translate()
        {
            labels[0].text = text["recipe.crush"];
            labels[1].text = text.Format("recipe.block",config.playground.inputPerUnit);
            labels[2].text = text.Format("recipe.bale",config.playground.inputPerUnit);
            labels[3].text = text["recipe.sort"];
            labels[4].text = text.Format("recipe.crate",config.factory.blocksPerCrate);
        }

        public void Track(Camera camera, RectTransform play, bool driving)
        {
            int nearest = -1;
            float best = config.recipeRange * config.recipeRange;
            for (int i=0; !driving && i<signs.Length; i++)
            {
                bool built = i switch {0 => scene.line.activeSelf,1 => yard.Built,2 => factory.Sorting,_ => factory.Molding};
                float distance = (scene.worker.position-locations[i]).sqrMagnitude;
                if (!built || distance >= best) continue;
                best = distance;
                nearest = i;
            }
            for (int i=0;i<signs.Length;i++)
                if (signs[i].gameObject.activeSelf != (i==nearest)) signs[i].gameObject.SetActive(i==nearest);
            if (nearest<0) return;
            var sign = signs[nearest];
            RectTransformUtility.ScreenPointToLocalPointInRectangle(play,
                camera.WorldToScreenPoint(locations[nearest]+Vector3.up*config.recipeHeight),null,out var at);
            float half = sign.rect.height/2;
            at.x = Mathf.Clamp(at.x,play.rect.xMin+125,play.rect.xMax-125);
            at.y = Mathf.Clamp(at.y,play.rect.yMin+half+12,play.rect.yMax-174-half);
            sign.anchoredPosition = at;
        }
    }
}
