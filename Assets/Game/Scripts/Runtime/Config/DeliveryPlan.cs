using UnityEngine;

namespace TrashEmpire
{
    [CreateAssetMenu(menuName = "Trash Empire/Delivery")]
    public sealed class DeliveryPlan : ScriptableObject
    {
        [Min(1)] public int crates = 5, bonus = 300, repeatBonus = 100, cardboard = 5, glass = 5;
        [Min(.01f)] public float scale = .57f, speed = 9, acceleration = 16, steering = 300,
            loadingSeconds = .35f, dockRadius = 2.3f, cameraSize = 11, lookAhead = 4;
        public Vector3 boarding = new(10.1f,.1f,-13.7f);
        public Vector3 displayOffset = new(0,3.8f,-1);
        [Min(1)] public int deckSlots = 3;
        [Min(.1f)] public float deckSpacing = 1.4f;
        public float roadHeight = .15f;
        public Vector2[] route = {
            new(11.6f,-13.7f), new(12,-7), new(12,3), new(11.45f,5), new(10,6.45f),
            new(8,7), new(2,7), new(.6f,7.6f), new(0,9), new(0,28),
            new(0,32), new(.8f,34), new(2,35), new(14,35), new(15.8f,35.8f),
            new(16.6f,37), new(16.6f,44), new(16,45.4f), new(14.5f,46), new(10,46)
        };

        public Vector3 Point(int index) => new(route[index].x,roadHeight,route[index].y);
    }
}
