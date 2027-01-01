//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//  Four stage fight. A stage is passed once BOTH of its conditions are met, and the fight moves on after that
//  round's enemy turn starts. Stage 4 (quantum box) is still to do.
//
//====================================================================================================================//

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

    public class Battle_PurpleCat : BattleScript
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Stage 1")]
        [Tooltip("Shoo, Pspsps, Hiss, and Bark")]
        [SerializeField] private DA_BattleAct[] stage1Acts;
        [SerializeField] private EnemyTurn[] stage1Turns;
        [SerializeField] private int stage1Hits = 4;
        [SerializeField] private int stage1Casters = 4;

        [Header("Stage 2")]
        [SerializeField] private DA_BattleAct sleepAct;
        [SerializeField] private DA_BattleAct lullabyAct;
        [SerializeField] private EnemyTurn[] stage2Turns;
        [SerializeField] private int stage2Hits = 4;
        [SerializeField] private int lullabySingers = 2;
        [SerializeField, Range(0.1f, 1f)] private float drowsySpeed = 0.5f;

        [Header("Stage 3")]
        [SerializeField] private DA_BattleAct focusAct;
        [SerializeField] private EnemyTurn[] stage3Turns;
        [SerializeField] private int stage3Hits = 2;
        [SerializeField] private int stage3Casters = 2;

        [Header("Stage 4")]
        [SerializeField] private EnemyTurn[] stage4Turns;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public override float EnemyTurnSpeed => drowsy ? drowsySpeed : 1f;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private const int PhaseIn = 0, Fleas = 1, Blurry = 2, Quantum = 3;

        private bool sleepCast;
        private readonly HashSet<PartyMember> singers = new();
        private bool drowsy;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        public override string GetFlavourText()
        {
            switch (stage)
            {
                case PhaseIn: return "Purple Cat phases in blocking your path!";
                case Fleas: return "Looks like they're getting irritated! Wait, never mind it's just fleas...";
                case Blurry: return "You've really rubbed them the wrong way now! They seem to be... getting blurry?";
                default: return "Uh Oh! The cat's <s>out of the bag</s> in the box!";
            }
        }

        public override IEnumerator OnActionPerformed(BattleActionSelection _selection, MicroGameResult _result)
        {
            if (_selection.type == BattleActionType.Attack && _result.grade != MicroGameGrade.Miss)
                state.Add(HitsKey(stage));

            if (_selection.type == BattleActionType.Action && _selection.act != null)
            {
                var act = _selection.act;
                var member = _selection.member;

                if (stage == PhaseIn && IsStage1Act(act)) RecordCaster(member);
                else if (stage == Fleas && act == sleepAct) sleepCast = true;
                else if (stage == Fleas && act == lullabyAct) singers.Add(member);
                else if (stage == Blurry && act == focusAct) RecordCaster(member);
            }

            yield break;
        }

        public override EnemyTurn ChooseEnemyTurn()
        {
            var turn = PickRandom(TurnsFor(stage));

            drowsy = sleepCast;
            if (sleepCast && singers.Count >= lullabySingers) state.Set("catAsleep", 1);
            sleepCast = false;
            singers.Clear();

            if (StagePassed()) MarkProgress();
            return turn;
        }

        protected override bool IsActAllowed(DA_BattleAct _act, PartyMember _member)
        {
            if (IsStage1Act(_act)) return stage == PhaseIn;
            if (_act == sleepAct || _act == lullabyAct) return stage == Fleas;
            if (_act == focusAct) return stage == Blurry;
            return true;
        }

        protected override void DefineSequence(BattleSequence _sequence)
        {
            _sequence.Node("hits1", "Stage 1 hits")
                .InLane("Attack")
                .Via("Attack (not a miss)")
                .Counts(HitsKey(PhaseIn), stage1Hits);
            _sequence.Node("acts1", "Everyone reacts to the cat")
                .InLane("Act")
                .Via("Shoo / Pspsps / Hiss / Bark")
                .Counts(CastersKey(PhaseIn), stage1Casters);

            _sequence.Node("hits2", "Stage 2 hits")
                .InLane("Attack")
                .Needs("hits1", "acts1")
                .Via("Attack (not a miss)")
                .Counts(HitsKey(Fleas), stage2Hits);
            _sequence.Node("sleep2", "Put the cat to sleep")
                .InLane("Act")
                .Needs("hits1", "acts1")
                .Via("Sleep Spell + Lullaby x2")
                .Flag("catAsleep")
                .Note("All three casts have to happen in the same turn");

            _sequence.Node("hits3", "Stage 3 hits")
                .InLane("Attack")
                .Needs("hits2", "sleep2")
                .Via("Attack (not a miss)")
                .Counts(HitsKey(Blurry), stage3Hits);
            _sequence.Node("focus3", "Focus on the cat")
                .InLane("Act")
                .Needs("hits2", "sleep2")
                .Via(focusAct)
                .Counts(CastersKey(Blurry), stage3Casters);

            // TODO: Quantum box stage
            _sequence.Node("quantum", "Quantum box")
                .InLane("Act")
                .Needs("hits3", "focus3")
                .Note("Not built yet");

            _sequence.Ending("won", "Purple Cat defeated", BattleOutcome.Won)
                .InLane("Attack");
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private static string HitsKey(int _stage) => "hits" + (_stage + 1);
        private static string CastersKey(int _stage) => "casters" + (_stage + 1);

        private bool IsStage1Act(DA_BattleAct _act) => System.Array.IndexOf(stage1Acts, _act) >= 0;

        private void RecordCaster(PartyMember _member)
        {
            var key = CastersKey(stage) + ":" + _member.DisplayName;
            if (state.Has(key)) return;
            state.Set(key, 1);
            state.Add(CastersKey(stage));
        }

        private bool StagePassed()
        {
            switch (stage)
            {
                case PhaseIn: return state.Get(HitsKey(stage)) >= stage1Hits && state.Get(CastersKey(stage)) >= stage1Casters;
                case Fleas: return state.Get(HitsKey(stage)) >= stage2Hits && state.Has("catAsleep");
                case Blurry: return state.Get(HitsKey(stage)) >= stage3Hits && state.Get(CastersKey(stage)) >= stage3Casters;
                default: return false;
            }
        }

        private EnemyTurn[] TurnsFor(int _stage)
        {
            switch (_stage)
            {
                case PhaseIn: return stage1Turns;
                case Fleas: return stage2Turns;
                case Blurry: return stage3Turns;
                default: return stage4Turns;
            }
        }

        private static EnemyTurn PickRandom(EnemyTurn[] _turns)
        {
            if (_turns == null || _turns.Length == 0) return null;
            return _turns[Random.Range(0, _turns.Length)];
        }
        #endregion
        #endregion
    }