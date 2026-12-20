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

    public static class BattleCombat
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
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
        
        public static void Damage(Pawn _target, float _amount)
        {
            if (_target == null || _target.isDead || _amount <= 0f) return;

            var stats = _target.currentStats;
            var original = stats.invulnerabilityTime;
            stats.invulnerabilityTime = 0f;
            _target.ModifyHealth(-_amount);
            stats.invulnerabilityTime = original;
        }

        public static void Heal(Pawn _target, float _amount, bool _canRevive = true)
        {
            if (_target == null || _amount <= 0f) return;

            if (_target.isDead)
            {
                if (!_canRevive) return;
                _target.isDead = false;
            }

            _target.ModifyHealth(_amount);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
