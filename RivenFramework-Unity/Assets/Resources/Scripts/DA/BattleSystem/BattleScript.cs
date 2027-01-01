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
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

    public abstract class BattleScript : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Tooltip("Acts that only exist for this fight")]
        [SerializeField] private List<DA_BattleAct> battleActs = new();
        [Tooltip("This fight's own reactions")]
        [SerializeField] private DA_ReactionSet fightReactions;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        [Tooltip("Story and progression flags for this fight")]
        public BattleState state { get; } = new();
        [Tooltip("Keeps track of what round the fight is on")]
        public int round { get; private set; }
        [Tooltip("Keeps track of how many times the fight has progressed")]
        public int stage { get; private set; }
        public bool progressedLastRound { get; private set; }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private bool progressedThisRound;
        private readonly List<DA_BattleAct> fightActs = new();
        private readonly HashSet<DA_BattleAct> hiddenActs = new();
        private readonly Dictionary<DA_BattleAct, (string name, string description)> reworded = new();
        private bool fightActsReady;
        
        private BattleSequence sequenceCache;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        public virtual IEnumerator OnBattleStart()
        {
            yield break;
        }

        /// <summary>
        /// The text shown next to the action buttons at the start of each round (use the round, stage, and progressed last round variables to vary them! >:3)
        /// </summary>
        public virtual string GetFlavourText()
        {
            return "";
        }

        /// <summary>
        /// This runs after the execution phase finishes, it's where dialogue plays out, the story flags change, and the progress of the battle is set
        /// </summary>
        public virtual IEnumerator OnActionPerformed(BattleActionSelection _selection, MicroGameResult _result)
        {
            yield break;
        }

        /// <summary>
        /// What attack pattern the enemy will use this round
        /// </summary>
        public virtual EnemyTurn ChooseEnemyTurn()
        {
            return null;
        }

        /// <summary>
        /// This is checked after the battlefield phase and can be used to set up custom endings for battles
        /// </summary>
        public virtual BattleOutcome CheckOutcome()
        {
            return BattleOutcome.None;
        }

        /// <summary>
        /// This is called after the fight end and is used for like final cutscenes and shtuff
        /// </summary>
        public virtual IEnumerator OnBattleEnd(BattleOutcome _outcome)
        {
            yield break;
        }
        
        public virtual IEnumerator AfterEnemyTurn()
        {
            yield break;
        }
        
        /// <summary>Runs once after every action has played out, before the enemy turn. Stage changes belong here</summary>
        public virtual IEnumerator AfterActions()
        {
            yield break;
        }

        /// <summary>Return true for things that make sense in this fight even though they'd normally upset the party (mind control, etc.)</summary>
        public virtual bool IsJustified(BattleEvent _event) => false;

        /// <summary>Logs what the player did, then plays the party's reactions to it</summary>
        public virtual IEnumerator RunConduct(BattleActionSelection _selection, MicroGameResult _result)
        {
            var conduct = GameInstance.Get<GI_ConductManager>();
            if (conduct == null) yield break;
            var battleEvent = conduct.Build(_selection, _result);
            if (battleEvent == null) yield break;

            var outcome = conduct.Record(battleEvent, IsJustified(battleEvent));
            yield return PlayLines(conduct.PickConduct(battleEvent, fightReactions));
            if (outcome.rewardGiven) yield return PlayLines(conduct.PickReward(battleEvent, fightReactions));
            foreach (var change in outcome.tierChanges)
                if (change.to > change.from) yield return PlayLines(conduct.PickTier(change.id, change.to, fightReactions));
        }

        protected IEnumerator PlayLines(List<ResolvedLine> _lines)
        {
            if (_lines == null) yield break;
            foreach (var line in _lines) yield return ShowLine(line.who, line.text);
        }

        /// <summary>
        /// This is used to disable a character's acts that don't make sense for this fight
        /// </summary>
        protected virtual bool IsActAllowed(DA_BattleAct _act, PartyMember _member)
        {
            return true;
        }
        
        protected virtual void DefineSequence(BattleSequence _sequence)
        {
        }
        
        public virtual float EnemyTurnSpeed => 1f;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void BeginRound()
        {
            round++;
        }

        public void EndRound()
        {
            progressedLastRound = progressedThisRound;
            progressedThisRound = false;
        }
        
        private void EnsureFightActs()
        {
            if (fightActsReady) return;
            fightActsReady = true;
            fightActs.AddRange(battleActs);
        }

        public List<DA_BattleAct> GetActs(PartyMember _member)
        {
            EnsureFightActs();
            var acts = new List<DA_BattleAct>();
            foreach (var act in _member.Acts) TryAddAct(acts, act, _member);
            foreach (var act in fightActs) TryAddAct(acts, act, _member);
            return acts;
        }

        private void TryAddAct(List<DA_BattleAct> _list, DA_BattleAct _act, PartyMember _member)
        {
            if (_act == null || _list.Contains(_act) || hiddenActs.Contains(_act)) return;
            if (!_act.CanBeUsedBy(_member)) return;
            if (!IsActAllowed(_act, _member)) return;
            _list.Add(_act);
        }

        public void AddAct(DA_BattleAct _act)
        {
            EnsureFightActs();
            hiddenActs.Remove(_act);
            if (!fightActs.Contains(_act)) fightActs.Add(_act);
        }

        public void RemoveAct(DA_BattleAct _act)
        {
            EnsureFightActs();
            fightActs.Remove(_act);
            hiddenActs.Add(_act);
        }

        public void RewordAct(DA_BattleAct _act, string _name, string _description = null)
        {
            reworded[_act] = (_name, _description);
        }

        public void ResetActWording(DA_BattleAct _act) => reworded.Remove(_act);

        public virtual string GetActName(DA_BattleAct _act, PartyMember _member)
        {
            return reworded.TryGetValue(_act, out var wording) && !string.IsNullOrEmpty(wording.name) ? wording.name : _act.displayName;
        }
        
        public virtual float GetActCost(DA_BattleAct _act, PartyMember _member)
        {
            return _act.spCost;
        }
        
        public virtual bool? ScorchingOverride => null;

        public virtual string GetActDescription(DA_BattleAct _act, PartyMember _member)
        {
            return reworded.TryGetValue(_act, out var wording) && wording.description != null ? wording.description : _act.description;
        }
        
        
        public BattleSequence sequence
        {
            get
            {
                if (sequenceCache == null) RebuildSequence();
                return sequenceCache;
            }
        }

        public BattleSequence RebuildSequence()
        {
            var rebuilt = new BattleSequence(state);
            if (sequenceCache != null) rebuilt.outcome = sequenceCache.outcome;
            sequenceCache = rebuilt;

            try { DefineSequence(rebuilt); }
            catch (System.Exception exception) { rebuilt.ReportProblem("DefineSequence threw: " + exception.Message); }
            return rebuilt;
        }

        public void SetOutcome(BattleOutcome _outcome)
        {
            sequence.outcome = _outcome;
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        protected void MarkProgress()
        {
            if (progressedThisRound) return;
            progressedThisRound = true;
            stage++;
        }

        protected IEnumerator ShowText(TextEvent _text)
        {
            var textbox = GameInstance.Get<GI_TextboxManager>();
            if (textbox == null || _text == null || _text.frames.Count == 0) yield break;
            if (!textbox.TryStartTextEvent(_text, true)) yield break;

            yield return null;
            while (textbox.HasActiveTextEvent) yield return null;
            
            yield return null;
        }

        protected IEnumerator ShowLine(string _speaker, string _text)
        {
            yield return PlayFrames(_speaker, null, new[] { _text });
        }

        protected IEnumerator ShowLines(string _speaker, params string[] _lines)
        {
            yield return PlayFrames(_speaker, null, _lines);
        }

        protected IEnumerator ShowLine(TDPawn _speaker, string _text)
        {
            yield return PlayFrames(_speaker ? _speaker.displayName : "", _speaker ? _speaker.portrait : null, new[] { _text });
        }

        protected IEnumerator ShowLines(TDPawn _speaker, params string[] _lines)
        {
            yield return PlayFrames(_speaker ? _speaker.displayName : "", _speaker ? _speaker.portrait : null, _lines);
        }

        protected IEnumerator ShowLine(PartyMember _speaker, string _text)
        {
            yield return PlayFrames(_speaker.DisplayName, _speaker.Icon, new[] { _text });
        }

        protected IEnumerator ShowLines(PartyMember _speaker, params string[] _lines)
        {
            yield return PlayFrames(_speaker.DisplayName, _speaker.Icon, _lines);
        }

        protected TDPawn Enemy(int _index = 0)
        {
            var enemies = GameInstance.Get<GI_BattleManager>().EnemyPawns;
            return _index >= 0 && _index < enemies.Count ? enemies[_index] as TDPawn : null;
        }

        private IEnumerator PlayFrames(string _name, Sprite _portrait, string[] _lines)
        {
            var displayMode = _portrait != null ? TextboxDisplayMode.dialogue
                : !string.IsNullOrEmpty(_name) ? TextboxDisplayMode.dialogueNoPortrait
                : TextboxDisplayMode.monologue;

            var textEvent = new TextEvent();
            foreach (var line in _lines)
                textEvent.frames.Add(new TextFrames(line) { name = _name, portrait = _portrait, displayMode = displayMode });
            yield return ShowText(textEvent);
        }
        #endregion
        #endregion
    }

    public class BattleState
    {
        private readonly Dictionary<string, int> values = new();

        public int Get(string _key) => values.TryGetValue(_key, out var value) ? value : 0;
        public void Set(string _key, int _value) => values[_key] = _value;
        public bool Has(string _key) => Get(_key) > 0;

        public int Add(string _key, int _amount = 1)
        {
            var value = Get(_key) + _amount;
            values[_key] = value;
            return value;
        }
        
        public IEnumerable<KeyValuePair<string, int>> All => values;
    }

    public enum BattleOutcome
    {
        None,
        Won,
        Lost,
        Resolved,
        Fled
    }