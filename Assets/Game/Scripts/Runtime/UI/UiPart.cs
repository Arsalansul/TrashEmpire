using UnityEngine;

namespace TrashEmpire
{
    // Serialized identity is independent of hierarchy order and artist-facing names.
    [DisallowMultipleComponent]
    public sealed class UiPart : MonoBehaviour
    {
        [HideInInspector] public string key;
        [System.NonSerialized] internal bool bound;
    }
}
