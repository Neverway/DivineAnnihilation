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
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

    public class WB_Battle_ItemList : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [SerializeField] private Color unaffordableColor = new Color(1f, 1f, 1f, 0.2f);
        [SerializeField] private Color unaffordableSelectedColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private static Color hpScorchingColor = new Color(0.8f, 0.1f, 0.2f, 1f);
        [SerializeField] private string unaffordableIndicator = "X";
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        [SerializeField] private WidgetNavigator navigator;
        [SerializeField] private Transform rowContainer;
        [SerializeField] private WidgetSelectable_TMPText rowPrefab;
        [SerializeField] private TMP_Text descriptionText;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private readonly List<WidgetSelectable_TMPText> rows = new();
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        
        public void Open(IReadOnlyList<DA_Item> _items, Action<int> _onChosen, Action _onBack)
        {
            OpenRows(_items.Count, index => _items[index].displayName, index => _items[index].description, null, _onChosen, _onBack, null);
        }

        
        public void OpenActs(IReadOnlyList<DA_BattleAct> _acts, Func<DA_BattleAct, ActListEntry> _describe, Action<int> _onChosen, Action _onBack, Action<int> _onHover = null)
        {
            var entries = new List<ActListEntry>();
            foreach (var act in _acts) entries.Add(_describe(act));
 
            OpenRows(
                entries.Count,
                index => FormatActRow(entries[index]),
                index => entries[index].description,
                index => entries[index].affordable,
                _onChosen, _onBack, _onHover);
        }

        public void Close()
        {
            navigator.SetIsNavigating(false);
            gameObject.SetActive(false);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void OpenRows(int _count, Func<int, string> _getName, Func<int, string> _getDescription, Func<int, bool> _isEnabled, Action<int> _onChosen, Action _onBack, Action<int> _onHover)
        {
            gameObject.SetActive(true);
 
            foreach (var row in rows) Destroy(row.gameObject);
            rows.Clear();
            navigator.selectableElements.Clear();
 
            for (var index = 0; index < _count; index++)
            {
                var chosenIndex = index;
                var description = _getDescription(index);
                var enabled = _isEnabled == null || _isEnabled(index);
 
                var row = Instantiate(rowPrefab, rowContainer);
                row.SetText(_getName(index));
                if (!enabled)
                {
                    row.selectedIndicator = unaffordableIndicator;
                    row.selectedColor = unaffordableSelectedColor;
                    row.unselectedColor = unaffordableColor;
                }
                row.OnInteracted.AddListener(() => { if (enabled) _onChosen(chosenIndex); });
                row.OnSelected.AddListener(() =>
                {
                    if (descriptionText) descriptionText.text = description;
                    _onHover?.Invoke(chosenIndex);
                });
 
                rows.Add(row);
                navigator.selectableElements.Add(row);
            }
 
            navigator.OnBack.RemoveAllListeners();
            navigator.OnBack.AddListener(() => _onBack());
 
            navigator.ResetSelectedIndex();
            navigator.SetIsNavigating(true);
        }
        
        private static string FormatActRow(ActListEntry _entry)
        {
            if (_entry.spCost <= 0f) return _entry.name;
            var text = $"{_entry.name}  {_entry.spCost:0} SP";
            if (_entry.scorchHP > 0f && _entry.affordable) text += $"  <color=#{hpScorchingColor.ToHexString()}>-{_entry.scorchHP:0} HP</color>";
            return text;
        }
        #endregion
        #endregion
    }

    public struct ActListEntry
    {
        public string name;
        public string description;
        public float spCost;
        public float scorchHP;
        public bool affordable;
    }