using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Delivery")]
    public sealed class DeliveryPlan : ScriptableObject
    {
        [Min(1)] public int crates = 5, bonus = 300, repeatBonus = 100, cardboard = 5, glass = 5;
        [Min(.01f)] public float scale = .57f, speed = 9, acceleration = 16, steering = 300,
            loadingSeconds = .35f, dockRadius = 2.3f, cameraSize = 11, lookAhead = 4;
        public Vector3 boarding = new(-35.5f,.1f,-20);
        public Vector3 displayOffset = new(0,3.8f,-1);
        [Min(1)] public int deckSlots = 3;
        [Min(.1f)] public float deckSpacing = 1.4f;
        public float roadHeight = .15f;
        public Vector2[] route = {
            new(-35.5f,-23.6f), new(-27,-23.6f), new(-23,-25), new(21,-25),
            new(23,-24.6f), new(24.55f,-23.55f), new(25.6f,-22), new(26,-20),
            new(26,39), new(25.6f,41), new(24.55f,42.55f), new(23,43.6f),
            new(21,44), new(17,44), new(16,45.4f), new(14.5f,46), new(10,46)
        };

        public Vector3 Point(int index) => new(route[index].x,roadHeight,route[index].y);
    }
}
