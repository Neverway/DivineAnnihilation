//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//
//====================================================================================================================//

using System;
using System.Collections;
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

    public class GI_BattleManager : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Execution")]
        [SerializeField] private float stepDelay = 0.6f;
        [SerializeField] private float unarmedAttackPower = 1f;
        [SerializeField] private float spGainOnAttack = 10f;
        [SerializeField] private float spGainOnDefend = 10f;
        [SerializeField] private bool loopBackToActionPhase = true;
        [SerializeField] private float narrationHoldTime = 1.2f;
        
        [Header("Micro Games")]
        [Tooltip("Used when an weapon doesnt have a microgame assigned or if the attacker has no weapon")]
        [SerializeField] private MicroGame defaultAttackMicroGame;
        [Tooltip("If a microgame doesnt report back after this duration, just abort and assume it was a miss (used for when I REALLY messed up micro game code)")]
        [SerializeField] private float microGameTimeout = 20f;
        
        [Header("Enemy Turn")]
        [SerializeField] private float placeholderEnemyTurnDuration = 8f;
        [Tooltip("An enemy turn that is long than this gets aborted")]
        [SerializeField] private float enemyTurnTimeout = 60f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        private GI_PartyManager partyManager;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public BattlePhase phase { get; private set; } = BattlePhase.None;
        public int activeMemberIndex { get; private set; } = -1;
        public IBattlePresenter presenter { get; set; }
        public IReadOnlyList<BattleActionSelection> Selections => selections;
        public event Action OnBattleStarted;
        public event Action<BattlePhase> OnPhaseChanged;
        public event Action<int> OnActiveMemberChanged;
        public event Action<int, BattleActionSelection> OnActionCommitted;
        public event Action<int> OnActionCleared;
        public IReadOnlyList<Pawn> PartyPawns { get; private set; } = new List<Pawn>();
        public IReadOnlyList<Pawn> EnemyPawns { get; private set; } = new List<Pawn>();
        public event Action<BattleActionSelection> OnExecutionStepStarted;
        public event Action<BattleActionSelection, MicroGameResult> OnMicroGameFinished;
        public event Action<BattleActionSelection, bool> OnExecutionStepFinished;
        public event Action OnAllEnemiesDefeated;
        public event Action OnPartyDefeated;
        public IReadOnlyCollection<Pawn> GuardedPawns => guardedPawns;
        public BattleScript battleScript { get; set; }
        public string FlavourText { get; private set; } = "";
        public event Action<string> OnFlavourTextChanged;
        public event Action<BattleOutcome> OnBattleEnded;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private readonly List<BattleActionSelection> selections = new();
        private readonly HashSet<Pawn> guardedPawns = new();
        private readonly HashSet<BattleActionSelection> paidSP = new();
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void StartBattle()
        {
            StartCoroutine(StartBattleRoutine());
        }

        private IEnumerator StartBattleRoutine()
        {
            partyManager = GameInstance.Get<GI_PartyManager>();
            partyManager.ResetSP();
            OnBattleStarted?.Invoke();

            if (battleScript != null) yield return StartCoroutine(battleScript.OnBattleStart());
            BeginActionPhase();
        }
        
        public void BeginActionPhase()
        {
            partyManager = GameInstance.Get<GI_PartyManager>();
            selections.Clear();
            paidSP.Clear();
            guardedPawns.Clear();
            if (partyManager.Count == 0) return;

            var first = NextLivingMember(0);
            if (first < 0)
            {
                StartCoroutine(FinishBattle(BattleOutcome.Lost));
                return;
            }

            if (battleScript != null) battleScript.BeginRound();
            FlavourText = battleScript != null ? battleScript.GetFlavourText() : "";
            OnFlavourTextChanged?.Invoke(FlavourText);

            SetPhase(BattlePhase.Action);
            SetActiveMember(first);
        }

        public PartyMember GetActiveMember() => activeMemberIndex >= 0 ? partyManager.Get(activeMemberIndex) : null;
        
        public void CommitAction(BattleActionSelection _selection)
        {
            if (phase != BattlePhase.Action || activeMemberIndex < 0) return;

            _selection.member = partyManager.Get(activeMemberIndex);
            if (_selection.type == BattleActionType.Action && _selection.act != null && !CanAfford(_selection.act, _selection.member)) return;
            selections.Add(_selection);
            OnActionCommitted?.Invoke(activeMemberIndex, _selection);

            var next = NextLivingMember(activeMemberIndex + 1);
            if (next >= 0) SetActiveMember(next);
            else BeginExecutionPhase();
        }
        
        public bool CanGoBack
        {
            get { return phase == BattlePhase.Action && PreviousLivingMember(activeMemberIndex - 1) >= 0; }
        }

        public void GoBack()
        {
            if (!CanGoBack) return;

            var previousIndex = PreviousLivingMember(activeMemberIndex - 1);

            var previousMember = partyManager.Get(previousIndex);
            var at = selections.FindIndex(selection => selection.member == previousMember);
            if (at >= 0) selections.RemoveRange(at, selections.Count - at);

            OnActionCleared?.Invoke(previousIndex);
            SetActiveMember(previousIndex);
        }
        
        public void SetCombatants(IReadOnlyList<Pawn> _party, IReadOnlyList<Pawn> _enemies)
        {
            PartyPawns = _party;
            EnemyPawns = _enemies;
        }
        
        public BattleActionSelection GetSelectionFor(Pawn _pawn)
        {
            foreach (var selection in selections)
                if (GetPawn(selection.member) == _pawn) return selection;
            return null;
        }
        
        public Pawn GetGuardRoot(Pawn _pawn)
        {
            var current = _pawn;
            for (var step = 0; step <= PartyPawns.Count; step++)
            {
                var selection = GetSelectionFor(current);
                if (selection == null || selection.type != BattleActionType.Defend
                                      || selection.target == null || selection.target == current || selection.target.isDead)
                    return current;
                current = selection.target;
            }
            return _pawn;
        }
        
        public IReadOnlyList<DA_BattleAct> GetActsFor(PartyMember _member)
        {
            return battleScript != null ? battleScript.GetActs(_member) : _member.Acts;
        }
        
        public event Action<string> OnNarration;

        public string GetActName(DA_BattleAct _act, PartyMember _member)
        {
            return battleScript != null ? battleScript.GetActName(_act, _member) : _act.displayName;
        }
        
        public float GetActCost(DA_BattleAct _act, PartyMember _member)
        {
            return battleScript != null ? battleScript.GetActCost(_act, _member) : _act.spCost;
        }

        public float GetReservedSP(PartyMember _member)
        {
            var shares = _member.currentStats.shareSpiritPowerWithParty;
            var total = 0f;
            foreach (var selection in selections)
            {
                if (selection.type != BattleActionType.Action || selection.act == null || paidSP.Contains(selection)) continue;
                var samePool = shares && selection.member.currentStats.shareSpiritPowerWithParty;
                if (selection.member == _member || samePool) total += GetActCost(selection.act, selection.member);
            }
            return total;
        }

        public float GetSharedReservedSP()
        {
            var total = 0f;
            foreach (var selection in selections)
            {
                if (selection.type != BattleActionType.Action || selection.act == null || paidSP.Contains(selection)) continue;
                if (selection.member.currentStats.shareSpiritPowerWithParty) total += GetActCost(selection.act, selection.member);
            }
            return total;
        }

        public float GetAvailableSP(PartyMember _member)
        {
            var pool = _member.currentStats.shareSpiritPowerWithParty ? partyManager.GetSharedSP() : _member.currentStats.spiritPower;
            return Mathf.Max(0f, pool - GetReservedSP(_member));
        }

        public bool CanAfford(DA_BattleAct _act, PartyMember _member)
        {
            return GetActCost(_act, _member) <= GetAvailableSP(_member) + 0.001f;
        }

        public string GetActDescription(DA_BattleAct _act, PartyMember _member)
        {
            return battleScript != null ? battleScript.GetActDescription(_act, _member) : _act.description;
        }

        public string FormatActText(string _text, PartyMember _member, Pawn _target)
        {
            if (string.IsNullOrEmpty(_text)) return "";
            var character = _member != null ? _member.DisplayName : "";
            var target = _target != null ? GetPawnName(_target) : "the target";
            return _text.Replace("{character}", character).Replace("{target}", target);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void BeginExecutionPhase()
        {
            SetActiveMember(-1);
            SetPhase(BattlePhase.Execution);
            StartCoroutine(RunExecution());
        }
        
        private IEnumerator RunExecution()
        {
            var steps = new List<BattleActionSelection>(selections);
            var performed = new List<(BattleActionSelection selection, MicroGameResult result)>();

            for (var i = 0; i < steps.Count; i++)
            {
                var selection = steps[i];
                var actor = GetPawn(selection.member);
                var usedPerspective = false;
                var result = new MicroGameResult();

                var canPerform = CanPerform(selection, actor);
                if (canPerform && !TryPaySP(selection)) canPerform = false;
                if (canPerform)
                {
                    OnExecutionStepStarted?.Invoke(selection);
                    var narrationEnd = Narrate(selection);

                    if (presenter != null && NeedsPerspective(selection, actor))
                    {
                        usedPerspective = true;
                        yield return StartCoroutine(presenter.ShowPerspective(actor, selection.target));
                    }

                    yield return StartCoroutine(PlayMicroGame(selection, actor, result, () =>
                    {
                        ResolveAction(selection, actor, result);
                        partyManager.NotifyStatsChanged();
                    }));

                    if (selection.type == BattleActionType.Action && selection.act != null)
                    {
                        yield return StartCoroutine(selection.act.Perform(new BattleActContext
                        {
                            selection = selection, actor = actor, target = selection.target, result = result
                        }));
                    }

                    if (narrationEnd > 0f)
                    {
                        while (Time.time < narrationEnd) yield return null;
                        OnNarration?.Invoke("");
                    }

                    performed.Add((selection, result));
                }
                else Debug.Log($"Skipped {selection.type} for {selection.member.DisplayName}: actor or target is down");
                
                paidSP.Add(selection);
                partyManager.NotifyStatsChanged();
                OnExecutionStepFinished?.Invoke(selection, canPerform);
                if (canPerform) yield return new WaitForSeconds(stepDelay);

                if (usedPerspective)
                {
                    var next = NextPerformedStep(steps, i + 1);
                    if (next == null || !NeedsPerspective(next, GetPawn(next.member)))
                        yield return StartCoroutine(presenter.HidePerspective());
                }

                if (EvaluateOutcome(false) != BattleOutcome.None) break;
            }

            if (battleScript != null)
            {
                foreach (var step in performed)
                    yield return StartCoroutine(battleScript.OnActionPerformed(step.selection, step.result));
            }

            var outcome = EvaluateOutcome();
            if (outcome != BattleOutcome.None)
            {
                yield return StartCoroutine(FinishBattle(outcome));
                yield break;
            }

            SetPhase(BattlePhase.Battlefield);
            yield return StartCoroutine(RunEnemyTurn());

            var afterTurn = EvaluateOutcome();
            if (afterTurn != BattleOutcome.None)
            {
                yield return StartCoroutine(FinishBattle(afterTurn));
                yield break;
            }

            if (battleScript != null) battleScript.EndRound();

            if (loopBackToActionPhase)
            {
                yield return new WaitForSeconds(1f);
                BeginActionPhase();
            }
        }
        
        private IEnumerator PlayMicroGame(BattleActionSelection _selection, Pawn _actor, MicroGameResult _result, Action _onResult)
        {
            var prefab = GetMicroGamePrefab(_selection);
            var anchor = presenter?.MicroGameAnchor;
            if (prefab == null || anchor == null)
            {
                _result.success = 1f;
                _onResult?.Invoke();
                yield break;
            }

            var game = Instantiate(prefab, anchor.position, anchor.rotation, anchor);
            game.Begin(new MicroGameContext
            {
                selection = _selection,
                actor = _actor,
                target = _selection.target,
                weapon = _selection.member.inventory.weapon,
                attackerView = presenter.AttackerView,
                targetView = presenter.TargetView
            });

            var elapsed = 0f;
            while (!game.isFinished && elapsed < microGameTimeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (!game.isFinished) game.Abort();

            _result.success = game.success;
            _result.grade = game.grade;
            OnMicroGameFinished?.Invoke(_selection, _result);
            _onResult?.Invoke();

            yield return StartCoroutine(game.PlayOutro());
            Destroy(game.gameObject);
        }

        private MicroGame GetMicroGamePrefab(BattleActionSelection _selection)
        {
            switch (_selection.type)
            {
                case BattleActionType.Attack:
                {
                    var weapon = _selection.member.inventory.weapon;
                    return weapon != null && weapon.microGamePrefab != null ? weapon.microGamePrefab : defaultAttackMicroGame;
                }
                case BattleActionType.Action:
                    return _selection.act != null ? _selection.act.microGamePrefab : null;
                default:
                    return null;
            }
        }

        private void ResolveAction(BattleActionSelection _selection, Pawn _actor, MicroGameResult _result)
        {
            switch (_selection.type)
            {
                case BattleActionType.Attack:
                {
                    var weapon = _selection.member.inventory.weapon;
                    var power = weapon != null ? weapon.attackPower : unarmedAttackPower;
                    var damage = power * _result.success;
                    if (damage > 0f)
                    {
                        BattleCombat.Damage(_selection.target, damage);
                        partyManager.GainSP(_selection.member, spGainOnAttack);
                    }
                    break;
                }
                case BattleActionType.Defend:
                    guardedPawns.Add(GetGuardRoot(GetPawn(_selection.member)));
                    partyManager.GainSP(_selection.member, spGainOnDefend);
                    break;
                case BattleActionType.Item:
                    if (_selection.item == null) break;
                    _selection.item.Use(_actor, _selection.target);
                    _selection.member.inventory.Remove(_selection.item);
                    break;
                case BattleActionType.Action:
                    break;
            }
        }

        private Pawn GetPawn(PartyMember _member)
        {
            var index = partyManager.currentParty.IndexOf(_member);
            return index >= 0 && index < PartyPawns.Count ? PartyPawns[index] : null;
        }

        private bool AllEnemiesDefeated()
        {
            foreach (var enemy in EnemyPawns)
                if (enemy != null && !enemy.isDead) return false;
            return true;
        }

        private void SetPhase(BattlePhase _phase)
        {
            phase = _phase;
            OnPhaseChanged?.Invoke(phase);
        }

        private void SetActiveMember(int _index)
        {
            activeMemberIndex = _index;
            OnActiveMemberChanged?.Invoke(_index);
        }
        
        private bool IsDown(int _index)
        {
            var pawn = _index >= 0 && _index < PartyPawns.Count ? PartyPawns[_index] : null;
            return pawn != null ? pawn.isDead : partyManager.Get(_index).currentStats.health <= 0f;
        }

        private int NextLivingMember(int _from)
        {
            for (var index = _from; index < partyManager.Count; index++)
                if (!IsDown(index)) return index;
            return -1;
        }

        private int PreviousLivingMember(int _from)
        {
            for (var index = _from; index >= 0; index--)
                if (!IsDown(index)) return index;
            return -1;
        }
        
        private static bool TargetIsValid(BattleActionSelection _selection)
        {
            if (_selection.target == null) return _selection.type == BattleActionType.Action && _selection.act != null && !_selection.act.requiresTarget;
            if (!_selection.target.isDead) return true;
            return _selection.type == BattleActionType.Item && _selection.item != null && _selection.item.CanUseOnDowned;
        }
        
        private bool CanPerform(BattleActionSelection _selection, Pawn _actor)
        {
            return _actor != null && !_actor.isDead && TargetIsValid(_selection);
        }

        private BattleActionSelection NextPerformedStep(List<BattleActionSelection> _steps, int _from)
        {
            for (var index = _from; index < _steps.Count; index++)
                if (CanPerform(_steps[index], GetPawn(_steps[index].member))) return _steps[index];
            return null;
        }

        private static bool NeedsPerspective(BattleActionSelection _selection, Pawn _actor)
        {
            if (_selection.target == null || _selection.target == _actor) return false;
            switch (_selection.type)
            {
                case BattleActionType.Attack: return true;
                case BattleActionType.Action: return _selection.act != null && _selection.act.usePerspectiveView;
                default: return false;
            }
        }
        
        private IEnumerator RunEnemyTurn()
        {
            var target = ChooseEnemyTarget();
            if (target == null) yield break;

            if (presenter != null) yield return StartCoroutine(presenter.EnterZone(target));

            var turnPrefab = battleScript != null ? battleScript.ChooseEnemyTurn() : null;
            var zone = presenter?.Zone;
            if (turnPrefab != null && zone != null)
            {
                var turn = Instantiate(turnPrefab, zone.transform);
                turn.Begin(new EnemyTurnContext
                {
                    target = target,
                    zone = zone,
                    enemies = EnemyPawns,
                    state = battleScript.state
                });

                var elapsed = 0f;
                while (!turn.isFinished && !target.isDead && elapsed < enemyTurnTimeout)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                if (!turn.isFinished) turn.Abort();

                yield return StartCoroutine(turn.PlayOutro());
                Destroy(turn.gameObject);
            }
            else
            {
                yield return new WaitForSeconds(placeholderEnemyTurnDuration);
            }

            if (presenter != null) yield return StartCoroutine(presenter.ExitZone(target));
            partyManager.NotifyStatsChanged();
        }

        private Pawn ChooseEnemyTarget()
        {
            var living = new List<Pawn>();
            foreach (var pawn in PartyPawns)
                if (pawn != null && !pawn.isDead) living.Add(pawn);
            if (living.Count == 0) return null;

            var chosen = living[UnityEngine.Random.Range(0, living.Count)];
            return FrontOfLine(chosen);
        }

        private Pawn FrontOfLine(Pawn _chosen)
        {
            var root = GetGuardRoot(_chosen);
            if (!guardedPawns.Contains(root)) return _chosen;

            var front = _chosen;
            foreach (var pawn in PartyPawns)
                if (pawn != null && !pawn.isDead && pawn != root && GetGuardRoot(pawn) == root) front = pawn;
            return front;
        }
        
        private BattleOutcome EvaluateOutcome(bool _includeScript = true)
        {
            if (AllEnemiesDefeated()) return BattleOutcome.Won;
            if (AllPartyDown()) return BattleOutcome.Lost;
            return _includeScript && battleScript != null ? battleScript.CheckOutcome() : BattleOutcome.None;
        }

        private bool AllPartyDown()
        {
            for (var index = 0; index < partyManager.Count; index++)
                if (!IsDown(index)) return false;
            return true;
        }

        private IEnumerator FinishBattle(BattleOutcome _outcome)
        {
            if (battleScript != null)
            {
                battleScript.SetOutcome(_outcome);
                yield return StartCoroutine(battleScript.OnBattleEnd(_outcome));
            }

            if (_outcome == BattleOutcome.Won) OnAllEnemiesDefeated?.Invoke();
            if (_outcome == BattleOutcome.Lost) OnPartyDefeated?.Invoke();
            OnBattleEnded?.Invoke(_outcome);
        }
        
        private static string GetPawnName(Pawn _pawn)
        {
            if (_pawn is TDPawn tdPawn && !string.IsNullOrEmpty(tdPawn.displayName)) return tdPawn.displayName;
            return _pawn.name.Replace("(Clone)", "").Trim();
        }

        private float Narrate(BattleActionSelection _selection)
        {
            if (_selection.type != BattleActionType.Action || _selection.act == null) return 0f;

            var text = FormatActText(GetActDescription(_selection.act, _selection.member), _selection.member, _selection.target);
            if (string.IsNullOrEmpty(text)) return 0f;

            OnNarration?.Invoke(text);
            var textbox = GameInstance.Get<GI_TextboxManager>();
            var delay = textbox != null ? textbox.normalTextTypeDelay : 0.03f;
            return Time.time + text.Length * delay + narrationHoldTime;
        }
        
        private bool TryPaySP(BattleActionSelection _selection)
        {
            if (_selection.type != BattleActionType.Action || _selection.act == null) return true;

            var cost = GetActCost(_selection.act, _selection.member);
            if (cost <= 0f) return true;

            paidSP.Add(_selection);
            if (partyManager.TrySpendSP(_selection.member, cost)) return true;

            Debug.Log($"{_selection.member.DisplayName} couldn't afford {_selection.act.displayName}");
            return false;
        }
        #endregion
        #endregion
    }

    public enum BattlePhase
    {
        None, 
        Action, 
        Execution, 
        Battlefield
    }

    public enum BattleActionType
    {
        Attack, 
        Action, 
        Item, 
        Defend
    }
    
    [Serializable]
    public class BattleActionSelection
    {
        public PartyMember member;
        public BattleActionType type;
        public Pawn target;
        public DA_Item_Consumable item;
        public DA_BattleAct act;
    }
    
    public class MicroGameResult
    {
        public float success = 1f;
        public MicroGameGrade grade = MicroGameGrade.Hit;
    }
    
    public interface IBattlePresenter
    {
        Transform MicroGameAnchor { get; }
        
        IEnumerator ShowPerspective(Pawn _attacker, Pawn _target);

        IEnumerator HidePerspective();
        
        IEnumerator EnterZone(Pawn _pawn);

        IEnumerator ExitZone(Pawn _pawn);
        
        Transform AttackerView { get; }
        Transform TargetView { get; }
        BattleZone Zone { get; }
    }