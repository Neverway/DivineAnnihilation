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
using UnityEngine;

    [Serializable]
    public class TDPawnInventory : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        public const int MaxItems = 10;
        
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public List<DA_Item> items = new();
        public DA_Item_Weapon weapon;
        public DA_Item_Utility utility;
        public DA_Item_Consumable consumable;
        public DA_Item_Defense defense;
        
        public event Action OnChanged;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public bool IsFull => items.Count >= MaxItems;
        
        public bool Add(DA_Item _item)
        {
            if (_item == null || IsFull) return false;
            items.Add(_item);
            OnChanged?.Invoke();
            return true;
        }

        public bool Remove(DA_Item _item)
        {
            var removed = items.Remove(_item) || ClearEquipped(_item);
            if (removed) OnChanged?.Invoke();
            return removed;
        }

        public bool Equip(DA_Item _item)
        {
            if (_item == null || !items.Contains(_item)) return false;
            var slot = SlotFor(_item);
            if (slot == null) return false;

            items.Remove(_item);
            var previous = Get(slot.Value);
            Set(slot.Value, _item);
            if (previous != null) items.Add(previous);
            OnChanged?.Invoke();
            return true;
        }

        public bool Unequip(EquipSlot _slot)
        {
            var equipped = Get(_slot);
            if (equipped == null || IsFull) return false;
            Set(_slot, null);
            items.Add(equipped);
            OnChanged?.Invoke();
            return true;
        }

        public DA_Item Get(EquipSlot _slot)
        {
            switch (_slot)
            {
                case EquipSlot.Weapon: return weapon;
                case EquipSlot.Utility: return utility;
                case EquipSlot.Consumable: return consumable;
                default: return defense;
            }
        }

        public static EquipSlot? SlotFor(DA_Item _item)
        {
            if (_item is DA_Item_Weapon) return EquipSlot.Weapon;
            if (_item is DA_Item_Utility) return EquipSlot.Utility;
            if (_item is DA_Item_Consumable) return EquipSlot.Consumable;
            if (_item is DA_Item_Defense) return EquipSlot.Defense;
            return null;
        }

        public List<DA_Item_Consumable> GetConsumables()
        {
            var result = new List<DA_Item_Consumable>();
            if (consumable != null) result.Add(consumable);
            foreach (var item in items)
                if (item is DA_Item_Consumable c) result.Add(c);
            return result;
        }

        public TDPawnInventory Clone() => new TDPawnInventory
        {
            items = new List<DA_Item>(items),
            weapon = weapon,
            utility = utility,
            consumable = consumable,
            defense = defense
        };
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void Set(EquipSlot _slot, DA_Item _item)
        {
            switch (_slot)
            {
                case EquipSlot.Weapon: weapon = (DA_Item_Weapon)_item; break;
                case EquipSlot.Utility: utility = (DA_Item_Utility)_item; break;
                case EquipSlot.Consumable: consumable = (DA_Item_Consumable)_item; break;
                default: defense = (DA_Item_Defense)_item; break;
            }
        }

        private bool ClearEquipped(DA_Item _item)
        {
            if (_item == null) return false;
            if (weapon == _item) { weapon = null; return true; }
            if (utility == _item) { utility = null; return true; }
            if (consumable == _item) { consumable = null; return true; }
            if (defense == _item) { defense = null; return true; }
            return false;
        }
        #endregion
        #endregion
    }

    public enum EquipSlot
    {
        Weapon, 
        Utility, 
        Consumable, 
        Defense
    }