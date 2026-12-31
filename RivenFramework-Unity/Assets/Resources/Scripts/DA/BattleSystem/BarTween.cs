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
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
    public class BarTween
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        public bool tween = true;
        public float duration = 0.2f;
        public Ease ease = Ease.OutCubic;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        [NonSerialized] private Dictionary<Image, Tween> running;
        [NonSerialized] private Dictionary<Image, float> targets;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        
        public void Set(Image _bar, float _target, bool _instant = false)
        {
            if (!_bar) return;
            if (running == null) running = new Dictionary<Image, Tween>();
            if (targets == null) targets = new Dictionary<Image, float>();

            if (running.TryGetValue(_bar, out var old) && old.IsActive())
            {
                if (!_instant && Mathf.Approximately(targets[_bar], _target)) return;
                old.Kill();
            }

            targets[_bar] = _target;

            if (_instant || !tween || duration <= 0f || !_bar.gameObject.activeInHierarchy)
            {
                _bar.fillAmount = _target;
                return;
            }

            running[_bar] = DOTween
                .To(() => _bar.fillAmount, _x => _bar.fillAmount = _x, _target, duration)
                .SetEase(ease)
                .SetLink(_bar.gameObject);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
