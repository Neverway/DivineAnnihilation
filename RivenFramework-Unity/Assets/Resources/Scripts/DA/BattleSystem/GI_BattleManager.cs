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
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

    public class GI_BattleManager : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        private GI_PartyManager partyManager;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public BattlePhase phase { get; private set; } = BattlePhase.None;
        public int activeMemberIndex { get; private set; } = -1;
        public IReadOnlyList<BattleActionSelection> Selections => selections;
        public event Action<BattlePhase> OnPhaseChanged;
        public event Action<int> OnActiveMemberChanged;
        public event Action<int, BattleActionSelection> OnActionCommitted;
        public event Action<int> OnActionCleared;
        public IReadOnlyList<Pawn> PartyPawns { get; private set; } = new List<Pawn>();
        public IReadOnlyList<Pawn> EnemyPawns { get; private set; } = new List<Pawn>();
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private readonly List<BattleActionSelection> selections = new();
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void BeginActionPhase()
        {
            partyManager = GameInstance.Get<GI_PartyManager>();
            selections.Clear();
            if (partyManager.Count == 0) return;

            SetPhase(BattlePhase.Action);
            SetActiveMember(0);
        }

        public PartyMember GetActiveMember() => activeMemberIndex >= 0 ? partyManager.Get(activeMemberIndex) : null;

        public void CommitAction(BattleActionSelection _selection)
        {
            if (phase != BattlePhase.Action || activeMemberIndex < 0) return;

            _selection.member = partyManager.Get(activeMemberIndex);
            selections.Add(_selection);
            OnActionCommitted?.Invoke(activeMemberIndex, _selection);

            if (activeMemberIndex + 1 < partyManager.Count) SetActiveMember(activeMemberIndex + 1);
            else BeginExecutionPhase();
        }
        
        public bool CanGoBack => phase == BattlePhase.Action && activeMemberIndex > 0;
        
        public void GoBack()
        {
            if (!CanGoBack) return;

            var previousIndex = activeMemberIndex - 1;
            if (selections.Count > previousIndex)
                selections.RemoveRange(previousIndex, selections.Count - previousIndex);

            OnActionCleared?.Invoke(previousIndex);
            SetActiveMember(previousIndex);
        }
        
        public void SetCombatants(IReadOnlyList<Pawn> _party, IReadOnlyList<Pawn> _enemies)
        {
            PartyPawns = _party;
            EnemyPawns = _enemies;
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void BeginExecutionPhase()
        {
            SetActiveMember(-1);
            SetPhase(BattlePhase.Execution);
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