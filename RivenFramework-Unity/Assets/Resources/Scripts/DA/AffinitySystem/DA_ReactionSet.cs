//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Description
// 
//====================================================================================================================//
using System;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "ReactionSet", menuName = "Neverway/Battle/Reaction Set")]
public class DA_ReactionSet : ScriptableObject
{
    public List<ReactionEntry> entries = new();

    public ReactionEntry Find(ReactionContext _c)
    {
        ReactionEntry best = null;
        var bestScore = -1L;
        foreach (var entry in entries)
        {
            if (!entry.Matches(_c)) continue;
            var score = entry.Score();
            if (score <= bestScore) continue;
            best = entry;
            bestScore = score;
        }
        return best;
    }
}
[Serializable]
public class ReactionLine
{
    public SpeakerRole speaker;
    [Tooltip("Only used when Speaker is Specific")]
    public TDPawn who;
    [TextArea(1, 3)] public string text;
}

[Serializable]
public class ReactionVariant
{
    public List<ReactionLine> lines = new();
}

[Serializable]
public class ReactionEntry
{
    public string note;
    public ReactionTrigger trigger;

    [Header("Match (empty = anything)")]
    public DA_BattleAct act;
    public ActKind kind;
    public TargetScope scope;
    [Tooltip("Conduct/Reward: who did it. TierChange: whose tier changed")]
    public TDPawn caster;
    public TDPawn target;

    [Header("Escalation")]
    [Tooltip("Conduct: the receiving character must be at least this tier. TierChange: the tier they just reached (exact)")]
    public int minTier;
    [Tooltip("How many times the caster has done this kind of thing to the target (this one included)")]
    public int minCount;
    [Tooltip("How the caster feels about the target")]
    public float minBond;

    [Header("Lines (one variant is picked, never the same twice in a row)")]
    public List<ReactionVariant> variants = new();

    public bool Matches(ReactionContext _c)
    {
        if (trigger != _c.trigger) return false;
        if (act != null && act != _c.act) return false;
        if (kind != ActKind.Unset && kind != _c.kind) return false;
        if (scope != TargetScope.Any && scope != _c.scope) return false;
        if (caster != null && caster.id != _c.casterId) return false;
        if (target != null && target.id != _c.targetId) return false;
        if (trigger == ReactionTrigger.TierChange) { if (_c.tier != minTier) return false; }
        else if (_c.tier < minTier) return false;
        return _c.count >= minCount && _c.bond >= minBond;
    }

    public long Score()
    {
        var specificity = 0;
        if (act != null) specificity += 100;
        if (caster != null) specificity += 40;
        if (target != null) specificity += 40;
        if (kind != ActKind.Unset) specificity += 10;
        if (scope != TargetScope.Any) specificity += 5;
        return specificity * 1000000L + minCount * 1000L + minTier * 100L + Mathf.Max(0, (int)minBond);
    }
}