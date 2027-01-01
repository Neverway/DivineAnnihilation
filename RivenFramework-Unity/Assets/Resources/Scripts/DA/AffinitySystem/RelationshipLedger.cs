//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Description
//  The "character sheet" for relationships. One flat list of numbers, keyed as  subject | stat | about
//      fox | trust | player        How much Fox trusts the player
//      casey | bond | sam          How Casey feels about Sam
//      casey | count:Affectionate | sam      How many times Casey has done something affectionate to Sam
//  Serializable so it can go straight into a save file (ToJson / FromJson)
//====================================================================================================================//
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RelationshipLedger : ISerializationCallbackReceiver
{
    [Serializable]
    public struct Entry
    {
        public string key;
        public float value;
    }

    public const string Player = "player";

    [SerializeField] private List<Entry> saved = new();
    private readonly Dictionary<string, float> values = new();

    public static string Key(string _subject, string _stat, string _about = "") => _subject + "|" + _stat + "|" + _about;

    public float Get(string _subject, string _stat, string _about = "")
    {
        return values.TryGetValue(Key(_subject, _stat, _about), out var value) ? value : 0f;
    }

    public void Set(string _subject, string _stat, string _about, float _value)
    {
        values[Key(_subject, _stat, _about)] = _value;
    }

    public float Add(string _subject, string _stat, string _about, float _amount, float _min = float.MinValue, float _max = float.MaxValue)
    {
        var value = Mathf.Clamp(Get(_subject, _stat, _about) + _amount, _min, _max);
        Set(_subject, _stat, _about, value);
        return value;
    }

    public IEnumerable<KeyValuePair<string, float>> All => values;

    public string ToJson() => JsonUtility.ToJson(this);
    public void FromJson(string _json) => JsonUtility.FromJsonOverwrite(_json, this);

    public void OnBeforeSerialize()
    {
        saved.Clear();
        foreach (var pair in values) saved.Add(new Entry { key = pair.Key, value = pair.Value });
    }

    public void OnAfterDeserialize()
    {
        values.Clear();
        foreach (var entry in saved) values[entry.key] = entry.value;
    }
}