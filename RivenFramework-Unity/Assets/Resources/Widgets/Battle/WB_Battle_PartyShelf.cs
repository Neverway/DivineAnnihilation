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
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WB_Battle_PartyShelf : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Focus")]
        [SerializeField] private float raiseHeight = 20f;
        [SerializeField] private float dimmedAlpha = 0.5f;
        [SerializeField] private float focusDuration = 0.15f;
        [SerializeField] private float downedLowerHeight = 20f;
        [SerializeField] private Color downedColor = new Color(0.35f, 0.05f, 0.05f);
        
        [Header("Scorch")]
        public Image hpbarPreview;
        private float burnPreview;
        private Color scorchColor = new Color(0.72f, 0.2f, 1f);
        private Material scorchMaterial;
        private Tween burnPreviewTween;
        private readonly Vector3[] scorchCorners = new Vector3[4];
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        [Header("References")]
        public TMP_Text nameText;
        public Image portrait;
        public TMP_Text hp; // "HP {character.currentStats.hp}/{character.currentStats.hpmax}"
        public TMP_Text sp; // "SP {character.currentStats.sp}/{character.currentStats.spmax}"
        public Image hpbar;
        public Image hpbarScorch;
        public Image spbar;
        public Image spbarPreview;
        [SerializeField] private Color spPreviewColorA = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color spPreviewColorB = new Color(1f, 0.85f, 0.2f, 0.9f);
        [SerializeField] private Color spGainColorA;
        [SerializeField] private Color spGainColorB;
        private float spProjected = -1f;
        private bool spPreviewGaining;
        public Image spfire;
        public Image action;

        public Image border;
        public Image backgroundGradient;

        public PartyMember member { get; private set; }

        public Sprite actionIconAttack, actionIconAction, actionIconItem, actionIconDefend;
        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //

        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //
        private RectTransform rect;
        private CanvasGroup canvasGroup;
        private float restY;
        private bool restCaptured;
        private Color defaultBorderColor;
        private Color defaultBackgroundColor;
        private bool downed;
        private ShelfFocus focus = ShelfFocus.Neutral;
        private Tween spPreviewTween;
        private Tween heatTween;
        private float lastScorchFill;
        #endregion

        #endregion

        #region====================================( Functions )====================================================== //

        #region----------------( Inherited )-------------------------------------------------------------------------- //
        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //
        public void Bind(PartyMember _member)
        {
            member = _member;
            defaultBorderColor = border.color;
            defaultBackgroundColor = backgroundGradient.color;
            nameText.text = member.DisplayName;
            portrait.sprite = member.Icon;
            Refresh();
        }

        public void Refresh()
        {
            SetDowned(member.currentStats.health <= 0f);

            RefreshHealth();

            var usesSP = member.MaxStats.spiritPower > 0;
            sp.gameObject.SetActive(usesSP);
            spbar.gameObject.SetActive(usesSP);
            if (!usesSP) return;

            var max = member.MaxStats.spiritPower;
            var current = member.currentStats.spiritPower;
            var level = spProjected >= 0f ? Mathf.Clamp(spProjected, 0f, max) : current;

            sp.text = $"SP {Mathf.Round(level)}/{max}";
            spbar.fillAmount = Mathf.Min(current, level) / max;
            spfire.gameObject.SetActive(level / max > 0.9f);

            if (!spbarPreview) return;

            var changing = !Mathf.Approximately(level, current);
            var gaining = level > current;
            spbarPreview.enabled = changing;
            spbarPreview.fillAmount = Mathf.Max(current, level) / max;

            if (!changing)
            {
                spPreviewTween?.Kill();
                spPreviewTween = null;
                return;
            }

            if (spPreviewTween == null || !spPreviewTween.IsActive() || spPreviewGaining != gaining)
            {
                spPreviewTween?.Kill();
                spPreviewGaining = gaining;
                spbarPreview.color = gaining ? spGainColorA : spPreviewColorA;
                spPreviewTween = spbarPreview
                    .DOColor(gaining ? spGainColorB : spPreviewColorB, 0.35f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetLink(spbarPreview.gameObject);
            }
        }

        public void SetActionColor(Color _color)
        {
            if (downed) return;
            ApplyColors(_color);
        }
        
        public void ResetActionColor()
        {
            ApplyColors(downed ? downedColor : defaultBorderColor, downed ? downedColor : defaultBackgroundColor);
        }

        public void SetActionIcon(BattleActionType _action)
        {
            action.enabled = true;
            switch (_action)
            {
                case BattleActionType.Attack:
                    action.sprite = actionIconAttack;
                    break;
                case BattleActionType.Action:
                    action.sprite = actionIconAction;
                    break;
                case BattleActionType.Item:
                    action.sprite = actionIconItem;
                    break;
                case BattleActionType.Defend:
                    action.sprite = actionIconDefend;
                    break;
            }
        }

        public void ResetActionIcon()
        {
            action.enabled = false;
        }
        
        public void SetFocus(ShelfFocus _focus)
        {
            focus = _focus;
            ApplyFocus();
        }
        
        public void SetSPProjected(float _amount)
        {
            spProjected = _amount;
        }
        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //
        private void SetDowned(bool _downed)
        {
            if (downed == _downed) return;
            downed = _downed;
            ResetActionColor();
            ApplyFocus();
        }

        private void ApplyColors(Color _color)
        {
            ApplyColors(_color, _color);
        }

        private void ApplyColors(Color _border, Color _background)
        {
            border.color = _border;
            backgroundGradient.color = _background;
        }

        private void ApplyFocus()
        {
            if (!restCaptured)
            {
                rect = (RectTransform)transform;
                canvasGroup = GetComponent<CanvasGroup>();
                if (!canvasGroup) canvasGroup = gameObject.AddComponent<CanvasGroup>();
                restY = rect.anchoredPosition.y;
                restCaptured = true;
            }

            var targetY = downed ? restY - downedLowerHeight : restY + (focus == ShelfFocus.Active ? raiseHeight : 0f);
            var targetAlpha = focus == ShelfFocus.Dimmed ? dimmedAlpha : 1f;

            rect.DOKill();
            canvasGroup.DOKill();
            rect.DOAnchorPosY(targetY, focusDuration).SetEase(Ease.OutCubic).SetLink(gameObject);
            canvasGroup.DOFade(targetAlpha, focusDuration).SetLink(gameObject);
        }
        
        public void SetBurnPreview(float _hp, Color _color)
        {
            burnPreview = _hp;
            scorchColor = _color;
        }

        private void RefreshHealth()
        {
            var max = member.MaxStats.health;
            var health = member.currentStats.health;
            var scorched = member.currentStats.scorchedHealth;
            var burn = Mathf.Clamp(burnPreview, 0f, health);

            hp.text = $"HP {Mathf.Round(health)}/{max}";

            hpbar.fillAmount = (health - burn) / max;
            if (hpbarScorch)
            {
                hpbarScorch.fillAmount = (scorched + burn) / max;
                ApplyScorchLook((scorched + burn) / max);
            }

            if (!hpbarPreview) return;
            hpbarPreview.enabled = burn > 0f;
            hpbarPreview.fillAmount = health / max;

            if (burn <= 0f)
            {
                burnPreviewTween?.Kill();
                burnPreviewTween = null;
                return;
            }

            if (burnPreviewTween == null || !burnPreviewTween.IsActive())
            {
                hpbarPreview.color = Color.Lerp(scorchColor, Color.white, 0.5f);
                burnPreviewTween = hpbarPreview.DOColor(scorchColor, 0.35f).SetLoops(-1, LoopType.Yoyo).SetLink(hpbarPreview.gameObject);
            }
        }

        private void ApplyScorchLook(float _fill)
        {
            if (scorchMaterial == null)
            {
                if (!hpbarScorch.material.HasProperty("_Fill")) return;
                scorchMaterial = new Material(hpbarScorch.material);
                hpbarScorch.material = scorchMaterial;
            }

            scorchMaterial.SetFloat("_Fill", _fill);
            scorchMaterial.SetFloat("_Vertical", hpbarScorch.fillMethod == Image.FillMethod.Vertical ? 1f : 0f);
            scorchMaterial.SetFloat("_FromEnd", hpbarScorch.fillOrigin == 1 ? 1f : 0f);
            scorchMaterial.SetColor("_Cinder", scorchColor);

            if (_fill > lastScorchFill + 0.001f)
            {
                heatTween?.Kill();
                scorchMaterial.SetFloat("_Heat", 1f);
                heatTween = DOTween.To(() => scorchMaterial.GetFloat("_Heat"), _x => scorchMaterial.SetFloat("_Heat", _x), 0f, 1.5f).SetEase(Ease.OutQuad);
            }
            lastScorchFill = _fill;

            UpdateScorchRect();
        }

        private void LateUpdate()
        {
            UpdateScorchRect();
        }

        private void OnDestroy()
        {
            heatTween?.Kill();
        }

        private void UpdateScorchRect()
        {
            if (scorchMaterial == null || hpbarScorch == null || hpbarScorch.canvas == null) return;

            var root = hpbarScorch.canvas.rootCanvas.transform;
            hpbarScorch.rectTransform.GetWorldCorners(scorchCorners);
            var min = root.InverseTransformPoint(scorchCorners[0]);
            var max = root.InverseTransformPoint(scorchCorners[2]);
            scorchMaterial.SetVector("_Rect", new Vector4(min.x, min.y, max.x - min.x, max.y - min.y));
        }
        #endregion

        #endregion
    }

    public enum ShelfFocus
    {
        Neutral, 
        Active, 
        Dimmed
    }