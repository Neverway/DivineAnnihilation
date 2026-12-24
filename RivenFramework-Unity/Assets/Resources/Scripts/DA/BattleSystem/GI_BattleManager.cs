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
        
        [Header("Micro Games")]
        [Tooltip("Used when an weapon doesnt have a microgame assigned or if the attacker has no weapon")]
        [SerializeField] private MicroGame defaultAttackMicroGame;
        [Tooltip("If a microgame doesnt report back after this duration, just abort and assume it was a miss (used for when I REALLY messed up micro game code)")]
        [SerializeField] private float microGameTimeout = 20f;
        
        [Header("Enemy Turn")]
        [SerializeField] private float placeholderEnemyTurnDuration = 8f;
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
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private readonly List<BattleActionSelection> selections = new();
        private readonly HashSet<Pawn> guardedPawns = new();
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void StartBattle()
        {
            partyManager = GameInstance.Get<GI_PartyManager>();
            partyManager.ResetSP();
            OnBattleStarted?.Invoke();
            BeginActionPhase();
        }
        
        public void BeginActionPhase()
        {
            partyManager = GameInstance.Get<GI_PartyManager>();
            selections.Clear();
            guardedPawns.Clear();
            if (partyManager.Count == 0) return;

            var first = NextLivingMember(0);
            if (first < 0)
            {
                OnPartyDefeated?.Invoke();
                return;
            }

            SetPhase(BattlePhase.Action);
            SetActiveMember(first);
        }

        public PartyMember GetActiveMember() => activeMemberIndex >= 0 ? partyManager.Get(activeMemberIndex) : null;
        
        public void CommitAction(BattleActionSelection _selection)
        {
            if (phase != BattlePhase.Action || activeMemberIndex < 0) return;

            _selection.member = partyManager.Get(activeMemberIndex);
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
            for (var i = 0; i < steps.Count; i++)
            {
                var selection = steps[i];
                var actor = GetPawn(selection.member);
                var usedPerspective = false;

                var canPerform = CanPerform(selection, actor);
                if (canPerform)
                {
                    OnExecutionStepStarted?.Invoke(selection);

                    if (presenter != null && NeedsPerspective(selection, actor))
                    {
                        usedPerspective = true;
                        yield return StartCoroutine(presenter.ShowPerspective(actor, selection.target));
                    }

                    var result = new MicroGameResult();
                    yield return StartCoroutine(PlayMicroGame(selection, actor, result, () =>
                    {
                        ResolveAction(selection, actor, result);
                        partyManager.NotifyStatsChanged();
                    }));
                }
                else Debug.Log($"Skipped {selection.type} for {selection.member.DisplayName}: actor or target is down");

                partyManager.NotifyStatsChanged();
                OnExecutionStepFinished?.Invoke(selection, canPerform);
                if (canPerform) yield return new WaitForSeconds(stepDelay);

                if (usedPerspective)
                {
                    var next = NextPerformedStep(steps, i + 1);
                    if (next == null || !NeedsPerspective(next, GetPawn(next.member)))
                        yield return StartCoroutine(presenter.HidePerspective());
                }
            }

            if (AllEnemiesDefeated())
            {
                OnAllEnemiesDefeated?.Invoke();
                yield break;
            }

            SetPhase(BattlePhase.Battlefield);
            yield return StartCoroutine(RunEnemyTurn());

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
                default:
                    return null; // TODO: abilities (and maybe defend) get their own micro-games later?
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
            if (_selection.target == null) return false;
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
            return _selection.type == BattleActionType.Attack || _selection.type == BattleActionType.Action;
        }
        
        private IEnumerator RunEnemyTurn()
        {
            var target = ChooseEnemyTarget();
            if (target == null) yield break;

            if (presenter != null) yield return StartCoroutine(presenter.EnterZone(target));

            yield return new WaitForSeconds(placeholderEnemyTurnDuration);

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
    }