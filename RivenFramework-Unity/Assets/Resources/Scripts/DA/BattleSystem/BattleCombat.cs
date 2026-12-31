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
        
        public static void Damage(Pawn _target, float _amount, bool _ignoreDefense = false)
        {
            if (_target == null || _target.isDead || _amount <= 0f) return;

            var defender = _target as TDPawn;
            if (defender != null && _ignoreDefense) defender.ignoreDefense = true;

            var stats = _target.currentStats;
            var original = stats.invulnerabilityTime;
            stats.invulnerabilityTime = 0f;
            _target.ModifyHealth(-_amount);
            stats.invulnerabilityTime = original;

            if (defender != null) defender.ignoreDefense = false;
        }

        public static void Heal(Pawn _target, float _amount, bool _canRevive = true)
        {
            if (_target == null || _amount <= 0f) return;
            
            var room = Mathf.Max(0f, _target.defaultStats.health - GetScorched(_target) - _target.currentStats.health);
            _amount = Mathf.Min(_amount, room);
            if (_amount <= 0f) return;

            if (_target.isDead)
            {
                if (!_canRevive) return;
                _target.isDead = false;
            }

            _target.ModifyHealth(_amount);
        }
        
        public static float GetScorched(Pawn _target)
        {
            return _target != null && _target.currentStats is TDPawnStats stats ? stats.scorchedHealth : 0f;
        }

        public static bool Scorch(Pawn _target, float _amount, float _minHealthLeft = 1f)
        {
            if (_target == null || _target.isDead || _amount <= 0f) return false;
            if (_target.currentStats is not TDPawnStats stats) return false;
            if (stats.health - _amount < _minHealthLeft) return false;

            OnScorched?.Invoke(_target, _amount);
            Damage(_target, _amount, true);
            stats.scorchedHealth = Mathf.Min(stats.scorchedHealth + _amount, _target.defaultStats.health);
            return true;
        }

        public static void Purify(Pawn _target, float _amount, bool _alsoHeal = false)
        {
            if (_target == null || _amount <= 0f) return;
            if (_target.currentStats is not TDPawnStats stats) return;

            var purified = Mathf.Min(stats.scorchedHealth, _amount);
            if (purified <= 0f) return;

            stats.scorchedHealth -= purified;
            if (_alsoHeal) Heal(_target, purified, false);
        }
        
        public static event Action<Pawn, float> OnScorched;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
