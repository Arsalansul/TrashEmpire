using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    public sealed class WalkingRoute
    {
        [Min(1)] public int count;
        public Vector2[] points;
        public Vector2 impact, facing;

        public WalkingRoute(int count, Vector2 impact, Vector2 facing, params Vector2[] points)
        {
            this.count = count;
            this.impact = impact;
            this.facing = facing;
            this.points = points;
        }
    }

    [Serializable]
    public sealed class CrowdPlan
    {
        public CrewMotion[] people;
        [Min(.1f)] public float speed = 1.35f, rushSpeed = 3.8f, turnSpeed = 540;
        [Min(.1f)] public float gestureInterval = 7, gestureSeconds = 1.65f, strikeSeconds = 1.25f;
        [Min(1)] public int strikes = 2;
        [Min(.1f)] public float height = .72f, ground = .13f;
        [Min(0)] public float cameraMargin = .12f;
        [Min(.1f)] public float shoppingRadius = 1.65f, shoppingPause = .8f, drinkSeconds = 7;
        [Min(.1f)] public float shoppingCooldown = 12;
        public Vector2[] northWalk = { new(-10,8.2f), new(10,8.2f), new(10,7.4f), new(-10,7.4f) };
        [Range(0,1)] public float northShare = .375f;
        public WalkingRoute residential = new(8,new(-13.75f,-14.85f),Vector2.left,
            new Vector2(-12,-14.75f),new(-8,-14.75f),new(0,-14.75f),new(7,-14.75f),new(8,-14),new(8.35f,-9.47f),new(8,-8.35f),
            new(1,-8.35f),new(-3,-8.35f),new(-8,-8.35f),new(-8.35f,-9.47f),new(-8,-11),new(-12,-13.2f));
        public WalkingRoute park = new(6,new(0,-1.8f),Vector2.up,
            new Vector2(0,-2.15f),new(-6.9f,-2.15f),new(-6.9f,2.6f),new(-2,2.6f),new(-2,-2),new(0,-2));
        public WalkingRoute playground = new(5,new(-27.35f,-6.3f),Vector2.left,
            new Vector2(-25.3f,-6.3f),new(-25.3f,-2.9f),new(-30.6f,-2.9f),new(-31.7f,-1),
            new(-31.7f,2.6f),new(-29.5f,2.6f),new(-29.5f,-1.6f),new(-26.4f,-1.6f),new(-26.4f,-5.5f));
        public WalkingRoute market = new(8,new(8,50.1f),Vector2.up,
            new Vector2(7.9f,48),new(6,47.1f),new(0,47.1f),new(-7.8f,47.1f),new(-10,46),
            new(-10,39.5f),new(-10,38.65f),new(-12,38.65f),new(-12,48.85f),new(7.5f,48.85f));
        public WalkingRoute industry = new(5,new(-32.4f,-17),Vector2.up,
            new(-32.4f,-17.6f),new(-38,-18.5f),new(-43,-18.5f),new(-43,-20.4f),
            new(-25,-20.4f),new(-25,-17.6f));
        public WalkingRoute Route(int i) => i switch { 0 => residential, 1 => park, 2 => playground, 3 => market, _ => industry };
    }
}
