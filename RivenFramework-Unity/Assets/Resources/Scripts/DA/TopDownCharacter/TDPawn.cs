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

using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

    public class TDPawn : Pawn
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Party Member")]
        public Sprite portrait;
        [Header("Items")]
        public TDPawnInventory startingInventory;
        [Tooltip("Acts this character will always have in battle")]
        public List<DA_BattleAct> battleActs = new();
        [Tooltip("The min amount of damage a character takes when the attack's dmg is subtarct from this character's def")]
        [SerializeField] private float minimumDamage = 1f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        public TDPawnStats TDDefaultStats;
        public TDPawnStats TDCurrentStats => (TDPawnStats)currentStats;
        public TDPawnActions TDaction => (TDPawnActions)action;
    
        [HideInInspector] public Rigidbody physicsbody;
        [SerializeField] public GameObject interactionPrefab;
        [HideInInspector] public TDPawnInventory inventory;
        [HideInInspector] public Animator animator;

        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        [HideInInspector] public bool isDefending;
        [HideInInspector] public bool ignoreDefense;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        public void Awake()
        {
            physicsbody = GetComponent<Rigidbody>();
            animator = GetComponentInChildren<Animator>();
            viewPoint = transform.Find("ViewPoint");

            defaultStats = TDDefaultStats;
            currentStats = (TDPawnStats)TDDefaultStats.Clone();
            inventory = startingInventory.Clone();
            action = new TDPawnActions();
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void BindToPartyMember(PartyMember _member)
        {
            currentStats = _member.currentStats;
            inventory = _member.inventory;
        }
        public float TotalActiveDefense => TDCurrentStats.activeDefense + (inventory?.defense != null ? inventory.defense.activeDefense : 0f);
        public float TotalPassiveDefense => TDCurrentStats.passiveDefense + (inventory?.defense != null ? inventory.defense.passiveDefense : 0f);

        public float CurrentDefense => TotalPassiveDefense + (isDefending ? TotalActiveDefense : 0f);

        public override void ModifyHealth(float _value)
        {
            if (_value < 0f && !ignoreDefense)
            {
                var incoming = -_value;
                var reduced = incoming - CurrentDefense;
                var floor = Mathf.Min(incoming, minimumDamage);
                _value = -Mathf.Max(floor, reduced);

                if (_value >= 0f) return;
            }

            base.ModifyHealth(_value);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
