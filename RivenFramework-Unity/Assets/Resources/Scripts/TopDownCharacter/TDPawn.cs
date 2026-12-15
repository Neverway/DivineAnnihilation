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

using RivenFramework;
using UnityEngine;

    public class TDPawn : Pawn
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Party Member")]
        public Sprite portrait;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        public TDPawnStats TDDefaultStats;
        public TDPawnStats TDCurrentStats => (TDPawnStats)currentStats;
        public TDPawnActions TDaction => (TDPawnActions)action;
    
        [HideInInspector] public Rigidbody physicsbody;
        [SerializeField] public GameObject interactionPrefab;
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
            viewPoint = transform.Find("ViewPoint");

            defaultStats = TDDefaultStats;
            currentStats = (TDPawnStats)TDDefaultStats.Clone();
            action = new TDPawnActions();
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void BindToPartyMember(PartyMember _member)
        {
            currentStats = _member.currentStats;
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
