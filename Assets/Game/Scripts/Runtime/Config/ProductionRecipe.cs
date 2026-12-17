using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Production recipe")]
    public sealed class ProductionRecipe : ScriptableObject
    {
        [Min(1)] public int inputCapacity = 10;
        [Min(1)] public int outputCapacity = 20;
        [Min(.01f)] public float secondsPerItem = .4f;
        [Min(1)] public int unitPrice = 10;
        public Transform product;
    }
}
