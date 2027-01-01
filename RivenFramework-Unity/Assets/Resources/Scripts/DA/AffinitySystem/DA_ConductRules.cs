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

[CreateAssetMenu(fileName = "ConductRules", menuName = "Neverway/Battle/Conduct Rules")]
public class DA_ConductRules : ScriptableObject
{
    [Serializable]
    public class Rule
    {
        public ActKind kind;
        public TargetScope scope;
        [Tooltip("If the fight says this was justified (mind control etc.), the row is skipped")]
        public bool ignoredWhenJustified = true;
        [Header("Trust (towards the player)")]
        public float targetTrust;
        public float actorTrust;
        [Tooltip("Everyone else in the party who saw it")]
        public float witnessTrust;
        [Header("Bond (between the two characters)")]
        public float targetBondToActor;
        public float actorBondToTarget;
    }

    public List<Rule> rules = new();

    [Header("Tiers")]
    [Tooltip("Trust at or below this = tier 1 (annoyed, says so)")]
    public float tier1Trust = -10f;
    [Tooltip("Trust at or below this = tier 2 (withholds their SP from the shared pool)")]
    public float tier2Trust = -30f;

    [Header("Limits")]
    public float trustMin = -100f;
    public float trustMax = 100f;
    public float bondMin = -100f;
    public float bondMax = 100f;

    [Header("Repair")]
    [Tooltip("After a battle, negative trust drifts back towards 0 by this much (skipped for anyone wronged in that battle)")]
    public float recoverPerBattle = 3f;

    [Header("Weird play rewards")]
    [Tooltip("When an affectionate act between the same two characters hits one of these counts, they get a small reward")]
    public int[] rewardAtCounts = { 3, 8, 15 };
    public float rewardSP = 5f;

    public Rule Find(ActKind _kind, TargetScope _scope)
    {
        foreach (var rule in rules)
            if (rule.kind == _kind && rule.scope == _scope) return rule;
        return null;
    }

    public int TierFor(float _trust)
    {
        if (_trust <= tier2Trust) return 2;
        if (_trust <= tier1Trust) return 1;
        return 0;
    }

    public bool IsRewardCount(int _count) => Array.IndexOf(rewardAtCounts, _count) >= 0;

    private void Reset()
    {
        rules = new List<Rule>
        {
            new Rule { kind = ActKind.Harmful, scope = TargetScope.Ally, targetTrust = -10, actorTrust = -3, witnessTrust = -2, targetBondToActor = -4, actorBondToTarget = -1 },
            new Rule { kind = ActKind.Supportive, scope = TargetScope.Ally, ignoredWhenJustified = false, targetTrust = 2, targetBondToActor = 1, actorBondToTarget = 1 },
            new Rule { kind = ActKind.Affectionate, scope = TargetScope.Ally, ignoredWhenJustified = false, targetTrust = 2, targetBondToActor = 3, actorBondToTarget = 2 },
            new Rule { kind = ActKind.Supportive, scope = TargetScope.Enemy, witnessTrust = -1 },
        };
    }
}