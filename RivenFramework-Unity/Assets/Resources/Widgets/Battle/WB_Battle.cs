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

using System;
using RivenFramework;
using UnityEngine;

    public class WB_Battle : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//

        [SerializeField] private WB_Battle_PartyShelf[] partyShelves;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//

        private void Start()
        {
            InitializePartyShelves();
        }

        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void InitializePartyShelves()
        {
            var partyManager = GameInstance.Get<GI_PartyManager>();
            
            var partyMemberCount = partyManager.currentParty.Count;
            for (var index = 0; index < partyShelves.Length; index++)
            {
                // Show only the shelves for the amount of characters in the party
                var partyShelf = partyShelves[index];
                partyShelf.gameObject.SetActive(index <= partyMemberCount);
                
                // Link the shelf info to a party member
            }
            
            
        }
        #endregion
        #endregion
    }
