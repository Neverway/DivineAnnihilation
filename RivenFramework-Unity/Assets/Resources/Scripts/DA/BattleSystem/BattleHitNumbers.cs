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

using System.Collections.Generic;
using DG.Tweening;
using RivenFramework;
using TMPro;
using UnityEngine;

    public class BattleHitNumbers : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 1.4f, 0f);
        [SerializeField] private float riseDistance = 0.5f;
        [SerializeField] private float holdTime = 0.5f;
        [SerializeField] private Color damageColor = Color.white;
        [SerializeField] private Color healColor = new Color(0.1f, 1f, 0.1f);
        [SerializeField] private Color downColor = new Color(1f, 0.1f, 0.1f);
        
        [Header("Attack Results")]
        [SerializeField] private Color hitColor = new Color(1f, 0.1f, 0.1f);
        [SerializeField] private Color perfectColor = new Color(1f, 0.8f, 0.1f);
        [SerializeField] private Color missColor = Color.white;
        [SerializeField] private float perfectLabelHeight = 0.5f;
        [SerializeField] private float damageTintLifetime = 3f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        [SerializeField] private TextMeshPro numberPrefab;
        private class Watched
        {
            public Pawn pawn; 
            public float health; 
            public bool dead;
        }
        private readonly List<Watched> watched = new();
        private readonly Dictionary<Pawn, (Color color, float expires)> damageTints = new();
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        private readonly Dictionary<Pawn, Transform> anchors = new();
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        private void Update()
        {
            for (var i = watched.Count - 1; i >= 0; i--)
            {
                var entry = watched[i];
                if (entry.pawn == null) { watched.RemoveAt(i); continue; }

                var delta = entry.pawn.currentStats.health - entry.health;
                entry.health = entry.pawn.currentStats.health;

                if (delta < -0.001f) Spawn(entry.pawn, Mathf.CeilToInt(-delta).ToString(), TakeDamageColor(entry.pawn), 0f);
                else if (delta > 0.001f) Spawn(entry.pawn, Mathf.CeilToInt(delta).ToString(), healColor, 0f);

                if (entry.pawn.isDead && !entry.dead) Spawn(entry.pawn, "DOWN", downColor, -0.05f);
                entry.dead = entry.pawn.isDead;
            }
        }
        
        private void OnEnable()
        {
            BattleCombat.OnScorched += HandleScorched;
        }

        private void OnDisable()
        {
            BattleCombat.OnScorched -= HandleScorched;
        }

        private void HandleScorched(Pawn _pawn, float _amount)
        {
            var manager = GameInstance.Get<GI_BattleManager>();
            var color = manager != null ? manager.ScorchColor : new Color(0.72f, 0.2f, 1f);
            damageTints[_pawn] = (color, Time.time + damageTintLifetime);
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void Watch(Pawn _pawn)
        {
            watched.Add(new Watched
            {
                pawn = _pawn, 
                health = _pawn.currentStats.health, 
                dead = _pawn.isDead
            });
        }
        
        public void SetAnchor(Pawn _pawn, Transform _anchor) => anchors[_pawn] = _anchor;

        public void ClearAnchor(Pawn _pawn) => anchors.Remove(_pawn);
        
        public void ClearAllAnchors() => anchors.Clear();
        
        public void ShowGrade(Pawn _pawn, MicroGameGrade _grade)
        {
            if (_pawn == null) return;

            switch (_grade)
            {
                case MicroGameGrade.Miss:
                    Spawn(_pawn, "MISS", missColor, 0f);
                    break;
                case MicroGameGrade.Perfect:
                    damageTints[_pawn] = (perfectColor, Time.time + damageTintLifetime);
                    Spawn(_pawn, "PERFECT", perfectColor, perfectLabelHeight);
                    break;
                default:
                    damageTints[_pawn] = (hitColor, Time.time + damageTintLifetime);
                    break;
            }
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        
        private void Spawn(Pawn _pawn, string _text, Color _color, float _extraHeight)
        {
            var origin = anchors.TryGetValue(_pawn, out var anchor) && anchor ? anchor.position : _pawn.transform.position;
            var label = Instantiate(numberPrefab, origin + spawnOffset + Vector3.up * _extraHeight, Camera.main ? Camera.main.transform.rotation : Quaternion.identity);
            label.text = _text;
            label.color = _color;

            var baseScale = label.transform.localScale;
            var startY = label.transform.position.y;
            label.transform.localScale = baseScale * 1.8f;

            DOTween.Sequence().SetLink(label.gameObject)
                .Append(label.transform.DOScale(baseScale, 0.15f).SetEase(Ease.OutBack))
                .Join(label.transform.DOMoveY(startY + riseDistance, 0.35f).SetEase(Ease.OutCubic))
                .AppendInterval(holdTime)
                .Append(DOTween.To(() => label.alpha, a => label.alpha = a, 0f, 0.25f))
                .OnComplete(() => Destroy(label.gameObject));
        }
        
        private Color TakeDamageColor(Pawn _pawn)
        {
            if (damageTints.TryGetValue(_pawn, out var tint))
            {
                damageTints.Remove(_pawn);
                if (Time.time <= tint.expires) return tint.color;
            }
            return damageColor;
        }
        #endregion
        #endregion
    }
