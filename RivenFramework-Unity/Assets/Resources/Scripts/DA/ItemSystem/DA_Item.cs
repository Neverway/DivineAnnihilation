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

using System.Text.RegularExpressions;
using UnityEngine;

    public class DA_Item : ScriptableObject
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public int stackSize = 1;
        public bool canDiscard = true;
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
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id)) id = name;
            if (string.IsNullOrEmpty(displayName)) GenerateDisplayName();
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        
            
        [ContextMenu("Generate ID & Name")]
        private void GenerateIDAndName()
        {
            GenerateID();
            GenerateDisplayName();
        }

        [ContextMenu("Generate ID")]
        private void GenerateID()
        {
            id = name;
        }

        [ContextMenu("Generate Display Name")]
        private void GenerateDisplayName()
        {
            displayName = Regex.Replace(name, "([a-z])([A-Z])", "$1 $2");
            displayName = Regex.Replace(displayName, "^[^_]*_", "");
        }
        #endregion
        #endregion
    }
