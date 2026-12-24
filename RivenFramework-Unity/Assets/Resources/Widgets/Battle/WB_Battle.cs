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
using RivenFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WB_Battle : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [SerializeField] private float fillDuration = 0.2f;

        [Header("Action Colors")] 
        [SerializeField] private Color attackColor;
        [SerializeField] private Color actionColor;
        [SerializeField] private Color itemColor;
        [SerializeField] private Color defendColor;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        [Header("References")]
        [SerializeField] private WB_Battle_PartyShelf[] partyShelves;
        [SerializeField] private GameObject partySPBarRoot;
        [SerializeField] private Image partySPBar;
        [SerializeField] private GameObject partSPFire;
        [SerializeField] private TMP_Text partySP;
        [SerializeField] private Image partySPBarFade;
        [Header("Menu")]
        [SerializeField] private WidgetNavigator actionsNavigator;
        [SerializeField] private WB_Battle_Targeting targeting;
        [SerializeField] private WB_Battle_ItemList itemList;
        [SerializeField] private TMP_Text flavourText;
        private GI_PartyManager partyManager;
        private GI_BattleManager battleManager;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private Tween partySPTween;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//

        private void Start()
        {
            partyManager = GameInstance.Get<GI_PartyManager>();
            battleManager = GameInstance.Get<GI_BattleManager>();
            battleManager.OnFlavourTextChanged += HandleFlavourTextChanged;
            battleManager.OnBattleStarted += HandleBattleStarted;
            partyManager.OnPartyStatsChanged += RefreshAll;
            battleManager.OnActiveMemberChanged += HandleActiveMemberChanged;
            battleManager.OnActionCommitted += HandleActionCommitted;
            battleManager.OnActionCleared += HandleActionCleared;
            battleManager.OnPhaseChanged += HandlePhaseChanged;

            Canvas.ForceUpdateCanvases();
            InitializePartyShelves();
            RefreshPartySP(true);
        }

        
        private void OnDestroy()
        {
            if (partyManager != null) partyManager.OnPartyStatsChanged -= RefreshAll;
            if (battleManager != null)
            {
                battleManager.OnFlavourTextChanged -= HandleFlavourTextChanged;
                battleManager.OnBattleStarted -= HandleBattleStarted;
                battleManager.OnActiveMemberChanged -= HandleActiveMemberChanged;
                battleManager.OnActionCommitted -= HandleActionCommitted;
                battleManager.OnActionCleared -= HandleActionCleared;
                battleManager.OnPhaseChanged -= HandlePhaseChanged;
            }
            partySPTween?.Kill();
        }

        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void ChooseAttack()
        {
            BeginTargeting(BattleActionType.Attack, TargetDefault.Enemies);
        }

        public void ChooseDefend()
        {
            BeginTargeting(BattleActionType.Defend, TargetDefault.Self);
        }

        public void ChooseItem()
        {
            OpenItemList();
        }

        public void ChooseAction()
        {
            var acts = battleManager.GetActsFor(battleManager.GetActiveMember());
            if (acts.Count == 0) return;

            actionsNavigator.SetIsNavigating(false);
            itemList.OpenActs(
                acts,
                _index =>
                {
                    itemList.Close();
                    var act = acts[_index];
                    BeginTargeting(BattleActionType.Action, act.defaultTarget, null, ChooseAction, act);
                },
                () =>
                {
                    itemList.Close();
                    actionsNavigator.SetIsNavigating(true);
                });
        }
        
        public void GoBack()
        {
            battleManager.GoBack();
        }

        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void InitializePartyShelves()
        {
            for (var index = 0; index < partyShelves.Length; index++)
            {
                // Show only the shelves for the amount of characters in the party
                var isActive = index < partyManager.Count;
                partyShelves[index].gameObject.SetActive(isActive);
                // Link the shelf info to a party member
                if (isActive) partyShelves[index].Bind(partyManager.Get(index));
            }
        }
        
        private void RefreshAll()
        {
            foreach (var shelf in partyShelves)
                if (shelf.gameObject.activeSelf) shelf.Refresh();
            RefreshPartySP();
        }

        private void RefreshPartySP(bool _instant = false)
        {
            var max = partyManager.GetSharedMaxSP();
            var current = partyManager.GetSharedSP();
            var hasPool = max > 0;

            partySPBarRoot.gameObject.SetActive(hasPool);
            if (!hasPool) return;

            partySP.text = ToVerticalText($"SP {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}");
            SetPartySPFill(current / max, _instant);
            partSPFire.gameObject.SetActive(partySPBar.fillAmount > 0.9f);
        }
        
        private void SetPartySPFill(float _target, bool _instant)
        {
            partySPTween?.Kill();
            if (_instant)
            {
                ApplyPartySPFill(_target);
                return;
            }

            partySPTween = DOTween
                .To(() => partySPBar.fillAmount, ApplyPartySPFill, _target, fillDuration)
                .SetEase(Ease.OutCubic)
                .SetLink(gameObject);
        }
        
        private void ApplyPartySPFill(float _value)
        {
            partySPBar.fillAmount = _value;

            var gradient = partySPBarFade.rectTransform;
            var pos = gradient.anchoredPosition;
            pos.y = _value * partySPBar.rectTransform.rect.height;
            gradient.anchoredPosition = pos;
        }
        
        private static string ToVerticalText(string _text)
        {
            return string.Join("\n", _text.Replace(" ", "").ToCharArray());
        }
        
        private void HandleBattleStarted()
        {
            foreach (var shelf in partyShelves)
                if (shelf.gameObject.activeSelf) shelf.Refresh();
            RefreshPartySP(true);
        }
        
        private void HandleActiveMemberChanged(int _index)
        {
            RefreshShelfFocus();

            var isActionPhase = _index >= 0;
            if (isActionPhase) actionsNavigator.ResetSelectedIndex();

            if (actionsNavigator.activelyNavigating != isActionPhase)
                actionsNavigator.SetIsNavigating(isActionPhase);
        }

        private void HandleActionCommitted(int _index, BattleActionSelection _selection)
        {
            partyShelves[_index].SetActionColor(GetActionColor(_selection.type));
        }
        
        private void HandleActionCleared(int _index)
        {
            partyShelves[_index].ResetActionColor();
        }
        
        private void HandleFlavourTextChanged(string _text)
        {
            if (flavourText) flavourText.text = _text;
        }

        private void HandlePhaseChanged(BattlePhase _phase)
        {
            if (flavourText && _phase != BattlePhase.Action) flavourText.text = "";
            if (_phase != BattlePhase.Action) return;
            foreach (var shelf in partyShelves)
                if (shelf.gameObject.activeSelf) shelf.ResetActionColor();
        }

        private void RefreshShelfFocus()
        {
            var active = battleManager.activeMemberIndex;
            for (var index = 0; index < partyShelves.Length; index++)
            {
                if (!partyShelves[index].gameObject.activeSelf) continue;

                var focus = active < 0 ? ShelfFocus.Neutral
                    : index == active ? ShelfFocus.Active
                    : ShelfFocus.Dimmed;
                partyShelves[index].SetFocus(focus);
            }
        }

        private Color GetActionColor(BattleActionType _type) => _type switch
        {
            BattleActionType.Attack => attackColor,
            BattleActionType.Action => actionColor,
            BattleActionType.Item => itemColor,
            BattleActionType.Defend => defendColor,
            _ => Color.white
        };

        private void OpenItemList()
        {
            var consumables = battleManager.GetActiveMember().inventory.GetConsumables();
            if (consumables.Count == 0) return; // TODO: some "nothing to use" feedback

            actionsNavigator.SetIsNavigating(false);
            itemList.Open(
                consumables,
                _index =>
                {
                    itemList.Close();
                    BeginTargeting(BattleActionType.Item, consumables[_index].defaultTarget, consumables[_index], OpenItemList);                },
                () =>
                {
                    itemList.Close();
                    actionsNavigator.SetIsNavigating(true);
                });
        }
        
        private void BeginTargeting(BattleActionType _type, TargetDefault _default, DA_Item_Consumable _item = null, Action _onCancel = null, DA_BattleAct _act = null)
        {
            actionsNavigator.SetIsNavigating(false);
            targeting.BeginTargeting(
                _default,
                _target => battleManager.CommitAction(new BattleActionSelection { type = _type, target = _target, item = _item, act = _act }),
                _onCancel ?? (() => actionsNavigator.SetIsNavigating(true)));
        }
        #endregion
        #endregion
    }
