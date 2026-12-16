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
using UnityEngine;

    public class WB_Battle_ItemList : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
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
            gameObject.SetActive(true);

            foreach (var row in rows) Destroy(row.gameObject);
            rows.Clear();
            navigator.selectableElements.Clear();

            for (var index = 0; index < _items.Count; index++)
            {
                var item = _items[index];
                var chosenIndex = index;

                var row = Instantiate(rowPrefab, rowContainer);
                row.SetText(item.displayName);
                row.OnInteracted.AddListener(() => _onChosen(chosenIndex));
                row.OnSelected.AddListener(() => { if (descriptionText) descriptionText.text = item.description; });

                rows.Add(row);
                navigator.selectableElements.Add(row);
            }

            navigator.OnBack.RemoveAllListeners();
            navigator.OnBack.AddListener(() => _onBack());

            navigator.ResetSelectedIndex();
            navigator.SetIsNavigating(true);
        }

        public void Close()
        {
            navigator.SetIsNavigating(false);
            gameObject.SetActive(false);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
