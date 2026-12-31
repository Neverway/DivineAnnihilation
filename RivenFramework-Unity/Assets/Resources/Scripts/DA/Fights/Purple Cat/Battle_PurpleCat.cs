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

    public class Battle_PurpleCat : BattleScript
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
                var member = _selection.member;
                if (WantsToTalk)
                {
                    state.Add("mercy");
                    MarkProgress();
                    yield return ShowLine(member, "*Please, I don't want to fight you!");
                    yield return ShowLine(Enemy(), "*...");
                }
                else
                {
                    state.Set("pleadRefused", 1);
                    yield return ShowLine(Enemy(), "*You had your chance to end this peacefully.");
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
        
        protected override void DefineSequence(BattleSequence _sequence)
        {
            // Fight route
            _sequence.Node("hits", "Land hits")
                .InLane("Fight")
                .Via("Attack (not a miss)")
                .Counts("hits", hitsToOpenUp)
                .Note("Landing enough hits makes Purple Cat willing to talk");
            _sequence.Ending("won", "Purple Cat defeated", BattleOutcome.Won)
                .InLane("Fight");

            // Talk route
            _sequence.Node("refused", "Plead too early")
                .InLane("Talk")
                .Via(pleadAct)
                .Flag("pleadRefused")
                .Note("Plead disappears until they're ready to listen, then comes back as Plead again");
            _sequence.Node("plead", "Plead")
                .InLane("Talk")
                .Needs("hits")
                .Via(pleadAct)
                .Counts("mercy", pleasToEnd);
            _sequence.Ending("resolved", "Peaceful ending", BattleOutcome.Resolved)
                .InLane("Talk")
                .Needs("plead");
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
