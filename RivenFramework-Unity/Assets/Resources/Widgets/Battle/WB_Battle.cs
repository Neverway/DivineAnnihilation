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
        [SerializeField] private Image introImage;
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
        private UI_Typewriter flavourTypewriter;
        private GI_PartyManager partyManager;
        private GI_BattleManager battleManager;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private Tween partySPTween;
        private bool narrating;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//

        private void Start()
        {
            partyManager = GameInstance.Get<GI_PartyManager>();
            battleManager = GameInstance.Get<GI_BattleManager>();
            battleManager.OnFlavourTextChanged += HandleFlavourTextChanged;
            battleManager.OnNarration += HandleNarration;
            battleManager.OnBattleStarted += HandleBattleStarted;
            partyManager.OnPartyStatsChanged += RefreshAll;
            battleManager.OnActiveMemberChanged += HandleActiveMemberChanged;
            battleManager.OnActionCommitted += HandleActionCommitted;
            battleManager.OnActionCleared += HandleActionCleared;
            battleManager.OnPhaseChanged += HandlePhaseChanged;

            Canvas.ForceUpdateCanvases();
            if (flavourText)
            {
                flavourTypewriter = flavourText.GetComponent<UI_Typewriter>();
                if (!flavourTypewriter) flavourTypewriter = flavourText.gameObject.AddComponent<UI_Typewriter>();
                flavourTypewriter.Hide();
            }
            InitializePartyShelves();
            RefreshPartySP(true);
        }

        
        private void OnDestroy()
        {
            if (partyManager != null) partyManager.OnPartyStatsChanged -= RefreshAll;
            if (battleManager != null)
            {
                battleManager.OnFlavourTextChanged -= HandleFlavourTextChanged;
                battleManager.OnNarration -= HandleNarration;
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
            var member = battleManager.GetActiveMember();
            var acts = battleManager.GetActsFor(member);
            if (acts.Count == 0) return;

            SetActionsNavigating(false);
            itemList.OpenActs(
                acts,
                _act => battleManager.GetActName(_act, member),
                _act => battleManager.FormatActText(battleManager.GetActDescription(_act, member), member, null),
                _index =>
                {
                    itemList.Close();
                    var act = acts[_index];
                    if (act.requiresTarget)
                        BeginTargeting(BattleActionType.Action, act.defaultTarget, null, ChooseAction, act);
                    else
                        battleManager.CommitAction(new BattleActionSelection { type = BattleActionType.Action, act = act });
                },
                () =>
                {
                    itemList.Close();
                    SetActionsNavigating(true);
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
                SetActionsNavigating(isActionPhase);
        }
        
        private void HandleActionCommitted(int _index, BattleActionSelection _selection)
        {
            partyShelves[_index].SetActionColor(GetActionColor(_selection.type));
            partyShelves[_index].SetActionIcon(_selection.type);
        }
        
        private void HandleActionCleared(int _index)
        {
            partyShelves[_index].ResetActionColor();
            partyShelves[_index].ResetActionIcon();
        }
        
        private void HandleFlavourTextChanged(string _text)
        {
            if (flavourTypewriter) flavourTypewriter.SetText(_text);
        }

        private void HandlePhaseChanged(BattlePhase _phase)
        {
            RefreshFlavourText();
            if (_phase != BattlePhase.Action) return;
            foreach (var shelf in partyShelves)
                if (shelf.gameObject.activeSelf)
                {
                    shelf.ResetActionColor();
                    shelf.ResetActionIcon();
                }
        }
        
        private void SetActionsNavigating(bool _isNavigating)
        {
            actionsNavigator.SetIsNavigating(_isNavigating);
            RefreshFlavourText();
        }

        private void HandleNarration(string _text)
        {
            if (!flavourTypewriter) return;
            narrating = !string.IsNullOrEmpty(_text);
            flavourTypewriter.Hide();
            if (!narrating) return;
            flavourTypewriter.SetText(_text);
            flavourTypewriter.Show();
        }

        private void RefreshFlavourText()
        {
            if (!flavourTypewriter || narrating) return;
            var visible = battleManager.phase == BattlePhase.Action && actionsNavigator.activelyNavigating;
            if (visible) flavourTypewriter.Show();
            else flavourTypewriter.Hide();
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
            if (consumables.Count == 0) return;

            SetActionsNavigating(false);
            itemList.Open(
                consumables,
                _index =>
                {
                    itemList.Close();
                    BeginTargeting(BattleActionType.Item, consumables[_index].defaultTarget, consumables[_index], OpenItemList);
                },
                () =>
                {
                    itemList.Close();
                    SetActionsNavigating(true);
                });
        }

        private void BeginTargeting(BattleActionType _type, TargetDefault _default, DA_Item_Consumable _item = null, Action _onCancel = null, DA_BattleAct _act = null)
        {
            SetActionsNavigating(false);
            targeting.BeginTargeting(
                _default,
                _target => battleManager.CommitAction(new BattleActionSelection { type = _type, target = _target, item = _item, act = _act }),
                _onCancel ?? (() => SetActionsNavigating(true)));
        }
        #endregion
        #endregion
    }
