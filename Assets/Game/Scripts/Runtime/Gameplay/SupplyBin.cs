using UnityEngine;

namespace TrashEmpire
{
    internal sealed class SupplyBin
    {
        readonly Transform anchor;
        readonly Transform[] slots;
        readonly Vector3[] positions;
        readonly float interval;
        int missing;
        float remaining;

        public SupplyBin(Transform anchor, ShiftConfig config)
        {
            this.anchor = anchor;
            remaining = interval = config.refillSeconds;
            missing = config.bottlesPerBin;
            slots = new Transform[missing];
            positions = new Vector3[missing];
            int columns = Mathf.Min(config.columns, missing);
            int rows = Mathf.Min(config.rows, Mathf.CeilToInt((float)missing / columns));
            for (int i = 0; i < missing; i++)
            {
                var cell = new Vector3(i % columns - (columns - 1) * .5f,
                    i / (columns * rows), i / columns % rows - (rows - 1) * .5f);
                positions[i] = Vector3.Scale(cell, config.bottleSpacing);
            }
        }

        internal BinSave Capture() => new()
        {
            remaining = remaining,
            occupied = System.Array.ConvertAll(slots, t => t != null)
        };

        internal bool Compatible(BinSave data) => data?.occupied?.Length == slots.Length;

        internal void Restore(BinSave data, ScenePool<Transform> pool)
        {
            remaining = data.remaining;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!data.occupied[i]) continue;
                slots[i] = pool.Rent(anchor, positions[i]);
                missing--;
            }
        }

        public Vector3 Position => anchor.position;
        public Transform Top => anchor.childCount == 0 ? null : anchor.GetChild(anchor.childCount-1);

        public bool Remove(Transform item)
        {
            if (item.parent != anchor) return false;
            int slot = System.Array.IndexOf(slots, item);
            if (slot < 0) return false;
            slots[slot] = null;
            if (missing++ == 0) remaining = interval;
            return true;
        }

        public void Tick(float seconds, ScenePool<Transform> pool)
        {
            if (missing == 0) return;
            remaining -= seconds;
            if (remaining > 0) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i]) continue;
                slots[i] = pool.Rent(anchor, positions[i]);
                missing--;
            }
        }
    }
}
