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

using System.Collections;
using UnityEngine;

    public class BattleRandom : BattleScript
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [SerializeField] private EnemyTurn[] turns;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        
        public override string GetFlavourText()
        {
            if (round == 1) return "Purple Cat phases in!";
            return "Purple Cat phases in!";
        }

        public override IEnumerator OnActionPerformed(BattleActionSelection _selection, MicroGameResult _result)
        {
            yield return new WaitForEndOfFrame();
        }

        public override EnemyTurn ChooseEnemyTurn()
        {
            if (turns == null || turns.Length == 0) return null;
            int randomIndex = Random.Range(0, turns.Length);
            Debug.Log($"randomIndex is {randomIndex}");
            return turns[randomIndex];
        }

        public override BattleOutcome CheckOutcome()
        {
            return false ? BattleOutcome.Resolved : BattleOutcome.None;
        }
        
        protected override bool IsActAllowed(DA_BattleAct _act, PartyMember _member)
        {
            return true;
        }

        public override string GetActName(DA_BattleAct _act, PartyMember _member)
        {
            return base.GetActName(_act, _member);
        }
        
        protected override void DefineSequence(BattleSequence _sequence)
        {
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
