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
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Control
/// </summary>
    public class GI_PartyManager : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Tooltip("This holds the list of the players current party in order. The first character in the party is the leader.")]
        public List<PartyMember> currentParty;
        #endregion

        #region----------------( Reference )-------------------------------------------------------------------------- //
        public event Action OnPartyChanged;
        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //

        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //

        #endregion

        #endregion

        #region====================================( Functions )====================================================== //

        #region----------------( Inherited )-------------------------------------------------------------------------- //

        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //
        public int Count => currentParty.Count;
        public PartyMember Get(int index) => currentParty[index];
        public void AddMember(string characterId) { }
        public void RemoveMember(string characterId) { }
        public void Reorder(int from, int to) { }
        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //
        
        #endregion

        #endregion
    }

    [Serializable]
    public class PartyMember
    {
        public string characterId;
        public CharacterStats currentStats; // Cloned data.stast
        public List<string> equippedItemIds; // Stored in the order Weapon, Utility, Consumable, Defense
        public List<string> inventoryItemIds;

        [NonSerialized] public CharacterData data; // Resolved from ProjectDatabase on load

        public string DisplayName => data.actorName;
        public Sprite Icon => data.icon;
    }