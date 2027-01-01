//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//====================================================================================================================//

using System.Collections;
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

public class Battle_PurpleCat : BattleScript
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Party")]
        [Tooltip("The party's prefabs")]
        [SerializeField] private TDPawn fox;
        [SerializeField] private TDPawn miyu;
        [SerializeField] private TDPawn casey;
        [SerializeField] private TDPawn sam;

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
        [SerializeField] private int stage3Focuses = 2;

        [Header("Stage 4")]
        [SerializeField] private EnemyTurn[] stage4Turns;

        [Header("Hints")]
        [Tooltip("If the party hasn't cleared a stage after this many rounds, someone drops a hint. 0 turns hints off")]
        [SerializeField] private int hintEveryRounds = 1;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public override float EnemyTurnSpeed => drowsy ? drowsySpeed : 1f;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private const int PhaseIn = 0, Fleas = 1, Blurry = 2, Quantum = 3;

        private bool sleepCast;
        private readonly HashSet<PartyMember> singers = new();
        private bool drowsy;

        private int introducedStage = -1;
        private int roundsInStage;

        private class Reaction
        {
            public DA_BattleAct act;
            public TDPawn caster;
            public TDPawn target;
            public (TDPawn who, string text)[] lines;
        }
        private List<Reaction> reactions;
        
        private int lastReactionRound = -1;
        private int lastReactionLine = -1;

        private static readonly string[] stage1CatReactions =
        {
            "Purple cat seems completely unbothered by your attempts.",
            "You are starting to think the cat is ignoring you.",
            "The acts were super effective! Just kidding, the cat does not even care a little bit."
        };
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
                case Blurry: return "The cat recovered from their daze! That seems to have REALLY rubbed them the wrong way! They seem to be... getting blurry?";
                default: return "Uh Oh! The cat's <s>out of the bag</s> in the box!";
            }
        }

        public override IEnumerator OnBattleStart()
        {
            introducedStage = PhaseIn;
            yield return StageIntro(PhaseIn);
        }

        public override IEnumerator OnActionPerformed(BattleActionSelection _selection, MicroGameResult _result)
        {
            if (_selection.type == BattleActionType.Attack && _result.grade != MicroGameGrade.Miss)
                state.Add(HitsKey(stage));

            if (_selection.type != BattleActionType.Action || _selection.act == null) yield break;

            var act = _selection.act;
            var member = _selection.member;
            if (!IsCatAct(act)) yield break;

            if (_selection.target != null && !IsEnemy(_selection.target))
            {
                yield return OffTarget(_selection);
                yield break;
            }

            if (stage == PhaseIn && IsStage1Act(act))
            {
                RecordCaster(member);
                state.Set("used:" + act.name, 1);

                if (lastReactionRound != round)
                {
                    lastReactionRound = round;
                    yield return Narrate(NextCatReaction());
                }
            }
            else if (stage == Fleas && act == sleepAct)
            {
                sleepCast = true;
                yield return Narrate("*Purple Cat begins to feel drowsy!");
            }
            else if (stage == Fleas && act == lullabyAct)
            {
                singers.Add(member);
                yield return Narrate("*The lullaby drifts through the air...");
            }
            else if (stage == Blurry && act == focusAct)
            {
                state.Add("focuses");
                yield return Narrate(member.DisplayName + " attempted to put the cat back in focus! They are starting to stabilize!");
            }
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

        public override IEnumerator AfterEnemyTurn()
        {
            var wasDrowsy = drowsy;
            drowsy = false;

            if (state.Has("catAsleep") && !state.Has("asleepShown"))
            {
                state.Set("asleepShown", 1);
                yield return Narrate("*Purple Cat is beginning to fall asleep!");
            }
            else if (wasDrowsy && stage == Fleas)
            {
                yield return Narrate("*Purple cat shook off their drowsiness!");
                yield return Say(miyu, "That was close! Sam, Casey, can you guys both try singing?");
            }

            if (stage != introducedStage)
            {
                introducedStage = stage;
                roundsInStage = 0;
                yield return StageIntro(stage);
                yield break;
            }

            roundsInStage++;
            if (hintEveryRounds > 0 && roundsInStage % hintEveryRounds == 0)
                yield return Hint();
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
            // Stage 1
            _sequence.Node("hits1", "Stage 1 hits")
                .InLane("Attack")
                .Via("Attack (not a miss)")
                .Counts(HitsKey(PhaseIn), stage1Hits);

            _sequence.Node("acts1", "Everyone reacts to the cat")
                .InLane("Act")
                .Via("Shoo / Pspsps / Hiss / Bark")
                .Counts(CastersKey(PhaseIn), stage1Casters);

            _sequence.Node("clear1", "Stage 1 cleared")
                .InLane("Stage")
                .Needs("hits1", "acts1")
                .Note("Either route clears it")
                .When(() => stage > PhaseIn);

            // Stage 2
            _sequence.Node("hits2", "Stage 2 hits")
                .InLane("Attack")
                .Needs("clear1")
                .Via("Attack (not a miss)")
                .Counts(HitsKey(Fleas), stage2Hits);

            _sequence.Node("sleep2", "Put the cat to sleep")
                .InLane("Act")
                .Needs("clear1")
                .Via("Sleep Spell + Lullaby x2")
                .Flag("catAsleep")
                .Note("All three casts have to happen in the same turn");

            _sequence.Node("clear2", "Stage 2 cleared")
                .InLane("Stage")
                .Needs("hits2", "sleep2")
                .Note("Either route clears it")
                .When(() => stage > Fleas);

            // Stage 3
            _sequence.Node("hits3", "Stage 3 hits")
                .InLane("Attack")
                .Needs("clear2")
                .Via("Attack (not a miss)")
                .Counts(HitsKey(Blurry), stage3Hits);

            _sequence.Node("focus3", "Focus on the cat")
                .InLane("Act")
                .Needs("clear2")
                .Via(focusAct)
                .Counts("focuses", stage3Focuses)
                .Note("Fox or Miyu, two casts in total");

            _sequence.Node("clear3", "Stage 3 cleared")
                .InLane("Stage")
                .Needs("hits3", "focus3")
                .Note("Either route clears it")
                .When(() => stage > Blurry);

            // TODO: Quantum box stage
            _sequence.Node("quantum", "Quantum box")
                .InLane("Act")
                .Needs("clear3")
                .Note("Not built yet");

            _sequence.Ending("won", "Purple Cat defeated", BattleOutcome.Won)
                .InLane("Attack");
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private static string HitsKey(int _stage) => "hits" + (_stage + 1);
        private static string CastersKey(int _stage) => "casters" + (_stage + 1);

        private bool IsStage1Act(DA_BattleAct _act) => System.Array.IndexOf(stage1Acts, _act) >= 0;
        private bool IsCatAct(DA_BattleAct _act) => IsStage1Act(_act) || _act == sleepAct || _act == lullabyAct || _act == focusAct;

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
                case PhaseIn: return state.Get(HitsKey(stage)) >= stage1Hits || state.Get(CastersKey(stage)) >= stage1Casters;
                case Fleas: return state.Get(HitsKey(stage)) >= stage2Hits || state.Has("catAsleep");
                case Blurry: return state.Get(HitsKey(stage)) >= stage3Hits || state.Get("focuses") >= stage3Focuses;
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

        private static bool IsEnemy(Pawn _pawn)
        {
            var enemies = GameInstance.Get<GI_BattleManager>().EnemyPawns;
            for (var i = 0; i < enemies.Count; i++)
                if (enemies[i] == _pawn) return true;
            return false;
        }

        private TDPawn PrefabOf(Pawn _pawn)
        {
            var scenePawn = _pawn as TDPawn;
            if (scenePawn == null) return null;
            foreach (var candidate in new[] { fox, miyu, casey, sam })
                if (candidate != null && candidate.displayName == scenePawn.displayName) return candidate;
            return null;
        }
        #endregion

        #region----------------( Dialogue )---------------------------------------------------------------------------//
        private IEnumerator Say(TDPawn _who, string _text) => ShowLine(_who, _text);
        private IEnumerator Narrate(string _text) => ShowLine("", _text);
        
        private string NextCatReaction()
        {
            int line;
            do { line = Random.Range(0, stage1CatReactions.Length); }
            while (line == lastReactionLine && stage1CatReactions.Length > 1);

            lastReactionLine = line;
            return stage1CatReactions[line];
        }

        private IEnumerator StageIntro(int _stage)
        {
            switch (_stage)
            {
                case PhaseIn:
                    break;

                case Fleas:
                    break;

                case Blurry:
                    yield return Say(casey, "Is it just me, or are they... getting blurry?");
                    yield return Say(miyu, "No~, I see that too...");
                    yield return Say(sam, "This cat is starting to creep me out.");
                    break;

                default:
                    break;
            }
        }

        private IEnumerator Hint()
        {
            switch (stage)
            {
                case PhaseIn:
                    var speakers = new[] { fox, miyu, casey, sam };
                    var lines = new[]
                    {
                        "Maybe I should try shooing them away?",
                        "Cats come when you call them, right? Pspsps?",
                        "Should I hiss at them? Would that be weird?",
                        "Should I bark at them? Is that a bad idea? It feels like a bad idea."
                    };
                    for (var i = 0; i < stage1Acts.Length && i < speakers.Length; i++)
                    {
                        if (stage1Acts[i] == null || state.Has("used:" + stage1Acts[i].name)) continue;
                        yield return Say(speakers[i], lines[i]);
                        break;
                    }
                    break;

                case Fleas:
                    yield return Say(miyu, "Maybe we can try and calm it down?");
                    break;

                case Blurry:

                    if (state.Get("focuses") == 0)
                    {
                        
                    }
                    else
                    {
                        yield return Say(fox, "One more time!");
                    }
                    break;
            }
        }

        private IEnumerator OffTarget(BattleActionSelection _selection)
        {
            var caster = _selection.member.prefab;
            var target = PrefabOf(_selection.target);

            var reaction = FindReaction(_selection.act, caster, target);
            if (reaction != null)
            {
                foreach (var line in reaction.lines)
                    yield return Say(line.who, line.text);
                yield break;
            }

            if (target != null && target != caster) yield return Say(target, "Uh... I think that was meant for the cat.");
            else yield return Say(caster, "...Wait, that was meant for the cat, wasn't it?");
        }

        private Reaction FindReaction(DA_BattleAct _act, TDPawn _caster, TDPawn _target)
        {
            if (reactions == null) BuildReactions();

            Reaction anyCaster = null;
            foreach (var reaction in reactions)
            {
                if (reaction.act != _act || reaction.target != _target) continue;
                if (reaction.caster == _caster) return reaction;
                if (reaction.caster == null) anyCaster = reaction;
            }
            return anyCaster;
        }

        private void AddReaction(DA_BattleAct _act, TDPawn _caster, TDPawn _target, params (TDPawn who, string text)[] _lines)
        {
            reactions.Add(new Reaction { act = _act, caster = _caster, target = _target, lines = _lines });
        }

        private void BuildReactions()
        {
            reactions = new List<Reaction>();

            // Lullaby sung at the party
            AddReaction(lullabyAct, casey, fox,
                (fox, "Uh, I meant for you to sing to the cat."),
                (casey, "I know. Sounds nice though, right?"));

            AddReaction(lullabyAct, casey, miyu,
                (miyu, "I think that'd be better used on the cat, but I'm not gonna stop you."));

            AddReaction(lullabyAct, casey, sam,
                (sam, "Oh! Uh, thanks? Shouldn't that be for the cat?"),
                (casey, "Can't I sing to my friends too?"));

            AddReaction(lullabyAct, sam, fox,
                (fox, "Uh, I meant for you to sing to the cat."),
                (sam, "Oh, uh, right."));

            AddReaction(lullabyAct, sam, miyu,
                (miyu, "I think that'd be better used on the cat, but I'm not gonna stop you."));

            AddReaction(lullabyAct, sam, casey,
                (casey, "You sound lovely, but I think you should try that on the purple cat."),
                (sam, "Right, right, sorry. <i>(Wait, you think I sound lovely?)</i>"));
        }
        #endregion

        #endregion
    }