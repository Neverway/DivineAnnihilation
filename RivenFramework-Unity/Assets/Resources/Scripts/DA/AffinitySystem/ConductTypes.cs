//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Description
//  Shared types for the conduct system (what the player did, and how the party reacts to it)
//====================================================================================================================//
using System.Collections.Generic;

public enum ActKind
{
    Unset,
    Utility,
    Harmful,
    Supportive,
    Affectionate
}

public enum TargetScope
{
    Any,
    Enemy,
    Ally,
    Self
}

public enum ReactionTrigger
{
    Conduct,
    TierChange,
    Reward
}

public enum SpeakerRole
{
    Caster,
    Target,
    Specific,
    Narrator
}

public class BattleEvent
{
    public PartyMember actorMember;
    public TDPawn actor;
    public string actorId;
    public TDPawn target;
    public string targetId;
    public DA_BattleAct act;
    public BattleActionType type;
    public ActKind kind;
    public TargetScope scope;
}

public class ConductOutcome
{
    public readonly List<(string id, int from, int to)> tierChanges = new();
    public bool rewardGiven;
}

public struct ResolvedLine
{
    public TDPawn who;
    public string text;
}

public struct ReactionContext
{
    public ReactionTrigger trigger;
    public DA_BattleAct act;
    public ActKind kind;
    public TargetScope scope;
    public string casterId;
    public string targetId;
    public int tier;
    public int count;
    public float bond;
}