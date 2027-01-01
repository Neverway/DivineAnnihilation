//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Description
//  Watches what the player makes the party do, keeps the relationship ledger, works out trust tiers, and picks reactions.
//  Put this on the same object as GI_PartyManager
//
//  Tier 0: fine.  Tier 1: annoyed (reaction lines warn them).  Tier 2: withholds their SP from the shared pool
//====================================================================================================================//
using System;
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

public class GI_ConductManager : MonoBehaviour
{
    #region====================================( Variables )======================================================//
    [SerializeField] private DA_ConductRules rules;
    [Tooltip("Reactions used by every fight (a fight's own set is checked first)")]
    [SerializeField] private DA_ReactionSet globalReactions;

    public RelationshipLedger ledger = new();
    public event Action OnConductChanged;

    private GI_PartyManager party;
    private readonly HashSet<string> wrongedThisBattle = new();
    private readonly Dictionary<ReactionEntry, int> lastVariant = new();
    #endregion

    #region====================================( Functions )======================================================//
    private void Start()
    {
        party = GameInstance.Get<GI_PartyManager>();
        if (party == null) return;
        party.OnPartyChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (party != null) party.OnPartyChanged -= Refresh;
    }

    #region----------------( Values )-----------------------------------------------------------------------------//
    public float Trust(string _id) => ledger.Get(_id, "trust", RelationshipLedger.Player);
    public float Bond(string _from, string _to) => ledger.Get(_from, "bond", _to);
    public int Count(string _actor, ActKind _kind, string _target) => Mathf.RoundToInt(ledger.Get(_actor, "count:" + _kind, _target));
    public int Tier(string _id) => rules != null ? rules.TierFor(Trust(_id)) : 0;

    private void AddTrust(string _id, float _delta)
    {
        if (_delta == 0f || string.IsNullOrEmpty(_id)) return;
        ledger.Add(_id, "trust", RelationshipLedger.Player, _delta, rules.trustMin, rules.trustMax);
        if (_delta < 0f) wrongedThisBattle.Add(_id);
    }

    private void AddBond(string _from, string _to, float _delta)
    {
        if (_delta == 0f || string.IsNullOrEmpty(_from) || string.IsNullOrEmpty(_to)) return;
        ledger.Add(_from, "bond", _to, _delta, rules.bondMin, rules.bondMax);
    }
    #endregion

    #region----------------( Events )-----------------------------------------------------------------------------//
    public BattleEvent Build(BattleActionSelection _selection, MicroGameResult _result)
    {
        if (_selection == null || _selection.member == null) return null;
        if (_selection.type == BattleActionType.Attack && _result != null && _result.grade == MicroGameGrade.Miss) return null;

        var e = new BattleEvent
        {
            actorMember = _selection.member,
            actor = _selection.member.prefab,
            actorId = _selection.member.characterId,
            act = _selection.act,
            type = _selection.type,
            target = _selection.target as TDPawn
        };

        switch (_selection.type)
        {
            case BattleActionType.Attack: e.kind = ActKind.Harmful; break;
            case BattleActionType.Defend:
            case BattleActionType.Item: e.kind = ActKind.Supportive; break;
            default: e.kind = _selection.act != null ? _selection.act.kind : ActKind.Utility; break;
        }
        if (e.kind == ActKind.Unset) e.kind = ActKind.Utility;

        if (_selection.target == null)
        {
            var self = _selection.type == BattleActionType.Defend;
            e.scope = self ? TargetScope.Self : TargetScope.Any;
            e.targetId = self ? e.actorId : "";
        }
        else if (IsEnemy(_selection.target)) { e.scope = TargetScope.Enemy; e.targetId = "enemy"; }
        else if (e.target != null && e.target.id == e.actorId) { e.scope = TargetScope.Self; e.targetId = e.actorId; }
        else { e.scope = TargetScope.Ally; e.targetId = e.target != null ? e.target.id : ""; }
        return e;
    }

    public ConductOutcome Record(BattleEvent _e, bool _justified)
    {
        var outcome = new ConductOutcome();
        if (_e == null || rules == null || party == null) return outcome;

        var before = SnapshotTiers();
        ledger.Add(_e.actorId, "count:" + _e.kind, _e.targetId, 1f);

        var rule = rules.Find(_e.kind, _e.scope);
        if (rule != null && !(rule.ignoredWhenJustified && _justified))
        {
            if (_e.scope == TargetScope.Ally)
            {
                AddTrust(_e.targetId, rule.targetTrust);
                AddBond(_e.targetId, _e.actorId, rule.targetBondToActor);
                AddBond(_e.actorId, _e.targetId, rule.actorBondToTarget);
            }
            AddTrust(_e.actorId, rule.actorTrust);
            foreach (var member in party.currentParty)
            {
                if (member.characterId == _e.actorId || member.characterId == _e.targetId) continue;
                AddTrust(member.characterId, rule.witnessTrust);
            }
        }

        if (_e.kind == ActKind.Affectionate && _e.scope == TargetScope.Ally && _e.targetId != _e.actorId
            && rules.IsRewardCount(Count(_e.actorId, _e.kind, _e.targetId)))
        {
            outcome.rewardGiven = true;
            party.GainSP(_e.actorMember, rules.rewardSP);
            var targetMember = FindMember(_e.targetId);
            if (targetMember != null) party.GainSP(targetMember, rules.rewardSP);
        }

        foreach (var member in party.currentParty)
        {
            before.TryGetValue(member.characterId, out var from);
            var to = Tier(member.characterId);
            if (to != from) outcome.tierChanges.Add((member.characterId, from, to));
        }

        Refresh();
        return outcome;
    }

    public void RecoverAfterBattle()
    {
        if (rules == null || party == null) return;
        foreach (var member in party.currentParty)
        {
            if (wrongedThisBattle.Contains(member.characterId)) continue;
            var trust = Trust(member.characterId);
            if (trust < 0f) ledger.Set(member.characterId, "trust", RelationshipLedger.Player, Mathf.Min(0f, trust + rules.recoverPerBattle));
        }
        wrongedThisBattle.Clear();
        Refresh();
    }

    public void Refresh()
    {
        if (party == null) return;
        foreach (var member in party.currentParty)
            member.withholdingSP = Tier(member.characterId) >= 2;
        party.NotifyStatsChanged();
        OnConductChanged?.Invoke();
    }
    #endregion

    #region----------------( Reactions )--------------------------------------------------------------------------//
    public List<ResolvedLine> PickConduct(BattleEvent _e, DA_ReactionSet _fightSet)
    {
        if (_e == null) return null;
        var receiver = _e.scope == TargetScope.Ally ? _e.targetId : _e.actorId;
        var context = new ReactionContext
        {
            trigger = ReactionTrigger.Conduct,
            act = _e.act, kind = _e.kind, scope = _e.scope,
            casterId = _e.actorId, targetId = _e.targetId,
            tier = Tier(receiver),
            count = Count(_e.actorId, _e.kind, _e.targetId),
            bond = Bond(_e.actorId, _e.targetId)
        };
        return Resolve(context, _e.actor, _e.target, _fightSet);
    }

    public List<ResolvedLine> PickReward(BattleEvent _e, DA_ReactionSet _fightSet)
    {
        if (_e == null) return null;
        var context = new ReactionContext
        {
            trigger = ReactionTrigger.Reward,
            act = _e.act, kind = _e.kind, scope = _e.scope,
            casterId = _e.actorId, targetId = _e.targetId,
            tier = Tier(_e.actorId),
            count = Count(_e.actorId, _e.kind, _e.targetId),
            bond = Bond(_e.actorId, _e.targetId)
        };
        return Resolve(context, _e.actor, _e.target, _fightSet);
    }

    public List<ResolvedLine> PickTier(string _id, int _tier, DA_ReactionSet _fightSet)
    {
        var context = new ReactionContext
        {
            trigger = ReactionTrigger.TierChange,
            kind = ActKind.Unset, scope = TargetScope.Any,
            casterId = _id, targetId = "",
            tier = _tier
        };
        var member = FindMember(_id);
        return Resolve(context, member != null ? member.prefab : null, null, _fightSet);
    }

    private List<ResolvedLine> Resolve(ReactionContext _c, TDPawn _caster, TDPawn _target, DA_ReactionSet _fightSet)
    {
        var entry = _fightSet != null ? _fightSet.Find(_c) : null;
        if (entry == null && globalReactions != null) entry = globalReactions.Find(_c);
        if (entry == null || entry.variants.Count == 0) return null;

        var index = 0;
        if (entry.variants.Count > 1)
        {
            var hasLast = lastVariant.TryGetValue(entry, out var last);
            do index = UnityEngine.Random.Range(0, entry.variants.Count);
            while (hasLast && index == last);
        }
        lastVariant[entry] = index;

        var casterName = _caster != null ? _caster.displayName : "";
        var targetName = _target != null ? _target.displayName : "";
        var lines = new List<ResolvedLine>();
        foreach (var line in entry.variants[index].lines)
        {
            TDPawn who = null;
            switch (line.speaker)
            {
                case SpeakerRole.Caster: who = _caster; break;
                case SpeakerRole.Target: who = _target; break;
                case SpeakerRole.Specific: who = line.who; break;
            }
            lines.Add(new ResolvedLine { who = who, text = line.text.Replace("{caster}", casterName).Replace("{target}", targetName) });
        }
        return lines;
    }
    #endregion

    #region----------------( Internal )---------------------------------------------------------------------------//
    private PartyMember FindMember(string _id)
    {
        if (party == null) return null;
        foreach (var member in party.currentParty)
            if (member.characterId == _id) return member;
        return null;
    }

    private Dictionary<string, int> SnapshotTiers()
    {
        var snapshot = new Dictionary<string, int>();
        foreach (var member in party.currentParty) snapshot[member.characterId] = Tier(member.characterId);
        return snapshot;
    }

    private static bool IsEnemy(Pawn _pawn)
    {
        var enemies = GameInstance.Get<GI_BattleManager>().EnemyPawns;
        for (var i = 0; i < enemies.Count; i++)
            if (enemies[i] == _pawn) return true;
        return false;
    }
    #endregion
    #endregion
}