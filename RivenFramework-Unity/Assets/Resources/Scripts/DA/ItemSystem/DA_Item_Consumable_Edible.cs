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

[CreateAssetMenu(menuName = "DA/Items/Consumable/Edible", fileName = "Edible_")]
    public class DA_Item_Consumable_Edible : DA_Item_Consumable
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        public float healAmount;
        public float purifyAmount;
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
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public override void Use(Pawn _user, Pawn _target)
        {
            BattleCombat.Purify(_target, purifyAmount);
            BattleCombat.Heal(_target, healAmount);
        }

        private void Reset()
        {
            defaultTarget = TargetDefault.Self;
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
