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

        /// <summary>
        /// This is used to disable a character's acts that don't make sense for this fight
        /// </summary>
        protected virtual bool IsActAllowed(DA_BattleAct _act, PartyMember _member)
        {
            return true;
        }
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

        public List<DA_BattleAct> GetActs(PartyMember _member)
        {
            var acts = new List<DA_BattleAct>();
            foreach (var act in _member.Acts)
                if (act != null && IsActAllowed(act, _member)) acts.Add(act);
            foreach (var act in battleActs)
                if (act != null && IsActAllowed(act, _member)) acts.Add(act);
            return acts;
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
        }

        protected IEnumerator ShowLine(string _speaker, string _text)
        {
            yield return ShowLines(_speaker, _text);
        }

        protected IEnumerator ShowLines(string _speaker, params string[] _lines)
        {
            var textEvent = new TextEvent();
            foreach (var line in _lines)
                textEvent.frames.Add(new TextFrames(line) { name = _speaker });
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
    }

    public enum BattleOutcome
    {
        None,
        Won,
        Lost,
        Resolved,
        Fled
    }