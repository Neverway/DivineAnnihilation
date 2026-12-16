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
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        [Header("References")]
        public TMP_Text nameText;
        public Image portrait;
        public TMP_Text hp; // "HP {character.currentStats.hp}/{character.currentStats.hpmax}"
        public TMP_Text sp; // "SP {character.currentStats.sp}/{character.currentStats.spmax}"
        public Image hpbar;
        public Image spbar;

        public Image border; // recolored to whatever the characters selected action is
        public Image backgroundGradient; // recolored to whatever the characters selected action is

        public PartyMember member { get; private set; }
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
            hp.text = $"HP {member.currentStats.health}/{member.MaxStats.health}";
            hpbar.fillAmount = member.currentStats.health / member.MaxStats.health;

            var usesSP = member.MaxStats.spiritPower > 0;
            sp.gameObject.SetActive(usesSP);
            spbar.gameObject.SetActive(usesSP);
            if (!usesSP) return;

            sp.text = $"SP {member.currentStats.spiritPower}/{member.MaxStats.spiritPower}";
            spbar.fillAmount = member.currentStats.spiritPower / member.MaxStats.spiritPower;
        }

        public void SetActionColor(Color _color)
        {
            border.color = _color;
            backgroundGradient.color = _color;
        }
        
        public void ResetActionColor()
        {
            border.color = defaultBorderColor;
            backgroundGradient.color = defaultBackgroundColor;
        }
        
        public void SetFocus(ShelfFocus _focus)
        {
            if (!restCaptured)
            {
                rect = (RectTransform)transform;
                canvasGroup = GetComponent<CanvasGroup>();
                if (!canvasGroup) canvasGroup = gameObject.AddComponent<CanvasGroup>();
                restY = rect.anchoredPosition.y;
                restCaptured = true;
            }

            var targetY = restY + (_focus == ShelfFocus.Active ? raiseHeight : 0f);
            var targetAlpha = _focus == ShelfFocus.Dimmed ? dimmedAlpha : 1f;

            rect.DOKill();
            canvasGroup.DOKill();
            rect.DOAnchorPosY(targetY, focusDuration).SetEase(Ease.OutCubic).SetLink(gameObject);
            canvasGroup.DOFade(targetAlpha, focusDuration).SetLink(gameObject);
        }
        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //

        #endregion

        #endregion
    }

    public enum ShelfFocus
    {
        Neutral, 
        Active, 
        Dimmed
    }