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

    public class Battle_Example : BattleScript
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [SerializeField] private DA_BattleAct pleadAct;
        [SerializeField] private EnemyTurn[] turns;
        [SerializeField] private int hitsToOpenUp = 2;
        [SerializeField] private int pleasToEnd = 2;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private bool WantsToTalk => state.Get("hits") >= hitsToOpenUp;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        
        public override string GetFlavourText()
        {
            if (round == 1) return "Purple Cat approaches!";
            if (WantsToTalk && state.Get("mercy") == 0) return "Purple Cat looks like they want to say something...";
            return progressedLastRound ? "Purple Cat shifts uncomfortably." : "Purple Cat glares at you.";
        }

        public override IEnumerator OnActionPerformed(BattleActionSelection _selection, MicroGameResult _result)
        {
            // Fight Route
            if (_selection.type == BattleActionType.Attack && _result.grade != MicroGameGrade.Miss)
            {
                if (state.Add("hits") == hitsToOpenUp) MarkProgress();
            }

            // Talk Route
            if (_selection.type == BattleActionType.Action && _selection.act == pleadAct)
            {
                var name = _selection.member.DisplayName;
                if (WantsToTalk)
                {
                    state.Add("mercy");
                    MarkProgress();
                    yield return ShowLine("", $"{name} begs them not to fight");
                    yield return ShowLine(name, "*Please, I don't want to fight you!");
                    yield return ShowLine("Purplecat", "*...");
                }
                else
                {
                    state.Set("pleadRefused", 1);
                    yield return ShowLine("Purplecat", "*You had your chance to end this peacefully.");
                }
            }
        }

        public override EnemyTurn ChooseEnemyTurn()
        {
            if (turns == null || turns.Length == 0) return null;
            return turns[Mathf.Min(stage, turns.Length - 1)];
        }

        public override BattleOutcome CheckOutcome()
        {
            return state.Get("mercy") >= pleasToEnd ? BattleOutcome.Resolved : BattleOutcome.None;
        }
        
        protected override bool IsActAllowed(DA_BattleAct _act, PartyMember _member)
        {
            if (_act == pleadAct) return !state.Has("pleadRefused") || WantsToTalk;
            return true;
        }

        public override string GetActName(DA_BattleAct _act, PartyMember _member)
        {
            if (_act == pleadAct && state.Has("pleadRefused")) return "Plead again";
            return base.GetActName(_act, _member);
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
