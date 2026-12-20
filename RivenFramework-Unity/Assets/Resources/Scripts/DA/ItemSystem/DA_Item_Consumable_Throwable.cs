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

[CreateAssetMenu(menuName = "DA/Items/Consumable/Throwable", fileName = "Throwable_")]
    public class DA_Item_Consumable_Throwable : DA_Item_Consumable
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Tooltip("This is the object that gets created when this item is 'thrown'")]
        public GameObject throwableProjectilePrefab;
        public float damage;

        #endregion

        #region----------------( Reference )-------------------------------------------------------------------------- //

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
        public override void Use(Pawn _user, Pawn _target)
        {
            BattleCombat.Damage(_target, damage);
        }
        
        private void Reset()
        {
            defaultTarget = TargetDefault.Enemies;
        }

        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //

        #endregion

        #endregion
    }
