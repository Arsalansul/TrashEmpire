using UnityEngine;

namespace TrashEmpire
{
    // Scene bindings are also populated by the district generator.
    public sealed class CityShift : MonoBehaviour
    {
        public ShiftConfig config;
        public Transform bottlePrefab;
        public Transform marketSale, deliveryVan;
        public BoxCollider[] marketPiles;
        public Transform worker, helper;
        public GameObject line, park, barrier;
        public GameObject salvageGate, airGate;
        public Transform salvageTow, salvagePress, salvageFurnace;
        public GameObject[] wreckParts, airParts;
        public Transform[] plastic, supplies;
        public GameObject[] piles;
        public Vector3 sale, crusher, gate;
    }
}
