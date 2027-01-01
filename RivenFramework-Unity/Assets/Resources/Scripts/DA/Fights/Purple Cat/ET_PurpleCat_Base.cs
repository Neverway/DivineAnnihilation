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
using DG.Tweening;
using UnityEngine;

public abstract class ET_PurpleCat_Base : EnemyTurn
    {
        [Header("Cat")]
        [SerializeField] private int catIndex = 0;
        [SerializeField] private float catReturnDuration = 0.4f;

        private Vector3 catHomePosition;
        private Vector3 catHomeScale;
        private Animator catAnimator;

        protected Transform Cat
        {
            get
            {
                if (context == null || context.enemies == null || catIndex >= context.enemies.Count) return null;
                var pawn = context.enemies[catIndex];
                return pawn != null ? pawn.transform : null;
            }
        }

        protected Bounds ZoneBounds => context.zone.GetBounds();
        protected float PlaneZ => context.target != null ? context.target.transform.position.z : 0f;

        protected sealed override void OnBegin()
        {
            var cat = Cat;
            if (cat != null)
            {
                catHomePosition = cat.position;
                catHomeScale = cat.localScale;
                catAnimator = cat.GetComponentInChildren<Animator>();
            }
            OnTurnBegin();
        }
        
        protected override void OnFinished()
        {
            StopAllCoroutines();
        }

        protected abstract void OnTurnBegin();

        public override IEnumerator PlayOutro()
        {
            var cat = Cat;
            if (cat == null) yield break;

            cat.DOKill();
            cat.localScale = catHomeScale;
            yield return cat.DOMove(catHomePosition, catReturnDuration).SetEase(Ease.InOutCubic).SetLink(cat.gameObject).WaitForCompletion();
        }

        protected IEnumerator MoveCat(Vector3 _to, float _duration)
        {
            var cat = Cat;
            if (cat == null) yield break;
            yield return cat.DOMove(_to, _duration / speed).SetEase(Ease.InOutCubic).SetLink(cat.gameObject).WaitForCompletion();        
        }

        protected void SetCatBool(string _name, bool _value)
        {
            if (catAnimator == null || string.IsNullOrEmpty(_name)) return;
            foreach (var parameter in catAnimator.parameters)
            {
                if (parameter.name != _name || parameter.type != AnimatorControllerParameterType.Bool) continue;
                catAnimator.SetBool(_name, _value);
                return;
            }
        }
    }