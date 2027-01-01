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

    [CreateAssetMenu(menuName = "DA/Battle/Act", fileName = "Act_")]
    public class DA_BattleAct : ScriptableObject
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        public string id;
        public string displayName;
        [TextArea] public string description;

        public List<TDPawn> onlyFor = new();
        [Tooltip("The act is cast without picking a target")]
        public bool requiresTarget = true;
        [Tooltip("Where the targeting cursor starts (set to self for no target)")]
        public TargetDefault defaultTarget = TargetDefault.Enemies;
        [Tooltip("The amount of spirit power required to perform this action")]
        public float spCost;
        [Tooltip("What sort of thing this act is. Drives how the party reacts when it's aimed at a friend. Unset counts as Utility")]
        public ActKind kind;
        [Tooltip("Moves the battle view over to the perspective view when performing the action")]
        public bool usePerspectiveView;
        [Tooltip("If enabled this act executes on targets even if they are dead")]
        public bool canUseOnDowned;
        [Tooltip("Optional micro game for this act")]
        public MicroGame microGamePrefab;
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
        public virtual IEnumerator Perform(BattleActContext _context)
        {
            yield break;
        }
        
        public bool CanBeUsedBy(PartyMember _member)
        {
            return onlyFor.Count == 0 || onlyFor.Contains(_member.prefab);
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }

    public class BattleActContext
    {
        public BattleActionSelection selection;
        public Pawn actor;
        public Pawn target;
        public MicroGameResult result;
    }