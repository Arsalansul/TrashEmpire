using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Production recipe")]
    public sealed class ProductionRecipe : ScriptableObject
    {
        [Min(1)] public int inputCount = 10;
        [Min(1)] public int outputCount = 10;
        [Min(.01f)] public float seconds = 4;
        [Min(1)] public int storageBatches = 2;
        [Min(1)] public int unitPrice = 10;
        public Transform product;
    }
}
