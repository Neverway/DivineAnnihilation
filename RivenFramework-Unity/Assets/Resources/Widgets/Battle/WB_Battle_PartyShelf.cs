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

        [Header("Bar Tweening")]
        [SerializeField] private BarTween hpBarTween = new BarTween();
        [SerializeField] private BarTween hpPreviewBarTween = new BarTween();
        [SerializeField] private BarTween spBarTween = new BarTween();
        [SerializeField] private BarTween spPreviewBarTween = new BarTween();
        [SerializeField] private BarTween scorchBarTween = new BarTween();

        [Header("Scorch")]
        public Image hpbarPreview;
        public Image hpbarScorchOutline;
        [SerializeField] private float igniteDuration = 1.5f;
        [SerializeField] private float interiorInset = 3f;
        private float burnPreview;
        private Color scorchColor = new Color(0.72f, 0.2f, 1f);
        private Tween burnPreviewTween;
        private readonly Vector3[] scorchCorners = new Vector3[4];
        private readonly ScorchLayer scorchMain = new ScorchLayer();
        private readonly ScorchLayer scorchOutline = new ScorchLayer();
        private float heat;
        private float lastScorchTarget;
        private float lastHealth = -1f;
        private float lastScorched = -1f;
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
        #endregion

        #endregion

        #region====================================( Functions )====================================================== //

        #region----------------( Inherited )-------------------------------------------------------------------------- //
        private void Update()
        {
            if (member == null) return;
            var stats = member.currentStats;
            if (!Mathf.Approximately(stats.health, lastHealth) || !Mathf.Approximately(stats.scorchedHealth, lastScorched))
                Refresh();
        }

        private void LateUpdate()
        {
            scorchMain.Push(heat, scorchColor, scorchCorners);
            scorchOutline.Push(heat, scorchColor, scorchCorners);
        }

        private void OnDestroy()
        {
            heatTween?.Kill();
            scorchMain.Dispose();
            scorchOutline.Dispose();
        }
        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //
        public void Bind(PartyMember _member)
        {
            member = _member;
            defaultBorderColor = border.color;
            defaultBackgroundColor = backgroundGradient.color;
            nameText.text = member.DisplayName;
            portrait.sprite = member.Icon;

            scorchMain.Init(hpbarScorch);
            scorchOutline.Init(hpbarScorchOutline);

            Refresh(true);
        }

        public void Refresh(bool _instant = false)
        {
            SetDowned(member.currentStats.health <= 0f);

            RefreshHealth(_instant);

            var usesSP = member.MaxStats.spiritPower > 0;
            sp.gameObject.SetActive(usesSP);
            spbar.gameObject.SetActive(usesSP);
            if (!usesSP) return;

            var max = member.MaxStats.spiritPower;
            var current = member.currentStats.spiritPower;
            var level = spProjected >= 0f ? Mathf.Clamp(spProjected, 0f, max) : current;

            sp.text = $"SP {Mathf.Round(level)}/{max}";
            spBarTween.Set(spbar, Mathf.Min(current, level) / max, _instant);
            spfire.gameObject.SetActive(level / max > 0.9f);

            if (!spbarPreview) return;

            var changing = !Mathf.Approximately(level, current);
            var gaining = level > current;
            var wasShowing = spbarPreview.enabled;
            spbarPreview.enabled = changing;
            spPreviewBarTween.Set(spbarPreview, Mathf.Max(current, level) / max, _instant || !wasShowing);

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

        public void SetBurnPreview(float _hp, Color _color)
        {
            burnPreview = _hp;
            scorchColor = _color;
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

        private void RefreshHealth(bool _instant)
        {
            var max = member.MaxStats.health;
            var health = member.currentStats.health;
            var scorched = member.currentStats.scorchedHealth;
            var burn = Mathf.Clamp(burnPreview, 0f, health);

            lastHealth = health;
            lastScorched = scorched;

            hp.text = $"HP {Mathf.Round(health)}/{max}";

            hpBarTween.Set(hpbar, (health - burn) / max, _instant);
            SetScorchTarget(scorched / max, _instant);

            if (!hpbarPreview) return;

            var wasShowing = hpbarPreview.enabled;
            hpbarPreview.enabled = burn > 0f;
            hpPreviewBarTween.Set(hpbarPreview, health / max, _instant || !wasShowing);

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

        private void SetScorchTarget(float _fill, bool _instant)
        {
            if (!_instant && _fill > lastScorchTarget + 0.001f) Ignite();
            lastScorchTarget = _fill;

            scorchBarTween.Set(hpbarScorch, _fill, _instant);
            scorchBarTween.Set(hpbarScorchOutline, InteriorFill(_fill), _instant);
        }
        private float InteriorFill(float _fill)
        {
            if (_fill <= 0f || !hpbarScorchOutline) return _fill;

            var size = hpbarScorchOutline.rectTransform.rect;
            var length = hpbarScorchOutline.fillMethod == Image.FillMethod.Vertical ? size.height : size.width;
            if (length <= 0f) return _fill;

            return Mathf.Max(0f, _fill - interiorInset / length);
        }

        private void Ignite()
        {
            heatTween?.Kill();
            heat = 1f;
            heatTween = DOTween.To(() => heat, _x => heat = _x, 0f, igniteDuration).SetEase(Ease.OutQuad).SetLink(gameObject);
        }
        #endregion
        
        private class ScorchLayer
        {
            private Image image;
            private Material material;

            public void Init(Image _image)
            {
                image = _image;
                if (!image || material != null || !image.material.HasProperty("_Fill")) return; // not using the scorch shader
                material = new Material(image.material);
                image.material = material;
            }

            public void Push(float _heat, Color _cinder, Vector3[] _corners)
            {
                if (material == null || image.canvas == null) return;

                material.SetFloat("_Fill", image.fillAmount);
                material.SetFloat("_Vertical", image.fillMethod == Image.FillMethod.Vertical ? 1f : 0f);
                material.SetFloat("_FromEnd", image.fillOrigin == 1 ? 1f : 0f);
                material.SetFloat("_Heat", _heat);
                material.SetColor("_Cinder", _cinder);

                var root = image.canvas.rootCanvas.transform;
                image.rectTransform.GetWorldCorners(_corners);
                var min = root.InverseTransformPoint(_corners[0]);
                var max = root.InverseTransformPoint(_corners[2]);
                material.SetVector("_Rect", new Vector4(min.x, min.y, max.x - min.x, max.y - min.y));
            }

            public void Dispose()
            {
                if (material != null) Destroy(material);
            }
        }

        #endregion
    }

    public enum ShelfFocus
    {
        Neutral, 
        Active, 
        Dimmed
    }