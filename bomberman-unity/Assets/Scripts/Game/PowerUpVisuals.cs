using System;
using System.Collections.Generic;
using UnityEngine;
using Bomberman.Engine;

[CreateAssetMenu(fileName = "PowerUpVisuals", menuName = "Bomberman/PowerUp Visuals")]
public class PowerUpVisuals : ScriptableObject
{
    // Class instead of struct so Unity keeps Color.white as the default for new Inspector entries
    [Serializable]
    public class Entry
    {
        public PowerType type;
        public Sprite sprite;
        public Color tint = Color.white;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    private Dictionary<PowerType, Entry> _lookup;

    private void Reset()
    {
        FillMissingTypes();
    }

    // Drop the cache on Inspector edits so changes show up right away in Play Mode
    private void OnValidate()
    {
        _lookup = null;
    }

    [ContextMenu("Fill Missing PowerTypes")]
    public void FillMissingTypes()
    {
        foreach (PowerType type in Enum.GetValues(typeof(PowerType)))
        {
            if (entries.Exists(e => e.type == type)) continue;
            entries.Add(new Entry { type = type, tint = Color.white });
        }

        _lookup = null;
    }

    public bool TryGet(PowerType type, out Sprite sprite, out Color tint)
    {
        BuildLookupIfNeeded();

        if (_lookup.TryGetValue(type, out Entry entry))
        {
            sprite = entry.sprite;
            tint = entry.tint;
            return true;
        }

        sprite = null;
        tint = Color.white;
        return false;
    }

    public Sprite GetSprite(PowerType type)
    {
        return TryGet(type, out Sprite sprite, out _) ? sprite : null;
    }

    private void BuildLookupIfNeeded()
    {
        if (_lookup != null) return;

        _lookup = new Dictionary<PowerType, Entry>(entries.Count);
        foreach (Entry entry in entries)
        {
            if (entry == null) continue;
            _lookup[entry.type] = entry;
        }
    }
}
