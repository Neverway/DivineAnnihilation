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
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
