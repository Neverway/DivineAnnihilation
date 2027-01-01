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

/// <summary>
/// Control
/// </summary>
    public class GI_PartyManager : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        public List<PartyMember> currentParty;
        [Tooltip("This holds the list of the players current party in order. The first character in the party is the leader.")]
        [SerializeField] private List<TDPawn> startingParty;
        #endregion

        #region----------------( Reference )-------------------------------------------------------------------------- //
        public event Action OnPartyChanged;
        public event Action OnPartyStatsChanged;
        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //

        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //

        #endregion

        #endregion

        #region====================================( Functions )====================================================== //

        #region----------------( Inherited )-------------------------------------------------------------------------- //
        private void Awake()
        {
            currentParty = new List<PartyMember>();
            foreach (var prefab in startingParty) AddMember(prefab);
        }
        #endregion

        #region----------------( External )--------------------------------------------------------------------------- //
        public int Count => currentParty.Count;
        public PartyMember Get(int index) => currentParty[index];
        public void AddMember(TDPawn _prefab)
        {
            currentParty.Add(new PartyMember
            {
                characterId = _prefab.id,
                prefab = _prefab,
                currentStats = (TDPawnStats)_prefab.TDDefaultStats.Clone(),
                inventory = _prefab.startingInventory.Clone()
            });
            OnPartyChanged?.Invoke();
        }

        public void RemoveMember(string _characterId)
        {
            currentParty.RemoveAll(_member => _member.characterId == _characterId);
            OnPartyChanged?.Invoke();
        }

        public void Reorder(int _from, int _to)
        {
            var member = currentParty[_from];
            currentParty.RemoveAt(_from);
            currentParty.Insert(_to, member);
            OnPartyChanged?.Invoke();
        }
        
        private static bool Shares(PartyMember _member) => _member.currentStats.shareSpiritPowerWithParty && !_member.withholdingSP;

        public float GetSharedSP()
        {
            float total = 0;
            foreach (var member in currentParty)
            {
                if (Shares(member)) total += member.currentStats.spiritPower;
            }
            return total;
        }

        public float GetSharedMaxSP()
        {
            float total = 0;
            foreach (var member in currentParty)
            {
                if (Shares(member)) total += member.MaxStats.spiritPower;
            }
            return total;
        }

        public bool TrySpendSP(PartyMember _caster, float _cost)
        {
            if (Shares(_caster))
            {
                if (GetSharedSP() < _cost) return false;
                var remaining = _cost - DrainSP(_caster, _cost); // caster pays first
                foreach (var member in currentParty)
                {
                    if (remaining <= 0) break;
                    if (member == _caster || !Shares(member)) continue;
                    remaining -= DrainSP(member, remaining);
                }
            }
            else
            {
                if (_caster.currentStats.spiritPower < _cost) return false;
                _caster.currentStats.spiritPower -= _cost;
            }
            NotifyStatsChanged();
            return true;
        }

        public void GainSP(PartyMember _member, float _amount)
        {
            _member.currentStats.spiritPower = Mathf.Min(_member.currentStats.spiritPower + _amount, _member.MaxStats.spiritPower);
            NotifyStatsChanged();
        }
        
        private float DrainSP(PartyMember _member, float _amount)
        {
            var taken = Mathf.Min(_member.currentStats.spiritPower, _amount);
            _member.currentStats.spiritPower -= taken;
            return taken;
        }
        
        public void ResetSP()
        {
            foreach (var member in currentParty) member.currentStats.spiritPower = 0f;
        }

        public void NotifyStatsChanged()
        {
            OnPartyStatsChanged?.Invoke();
        }

        #endregion

        #region----------------( Internal )--------------------------------------------------------------------------- //
        
        #endregion

        #endregion
    }

    [Serializable]
    public class PartyMember
    {
        public string characterId;
        public TDPawnStats currentStats; // Cloned data.stast
        public TDPawnInventory inventory;

        [NonSerialized] public TDPawn prefab;

        [NonSerialized] public bool withholdingSP; // Set by GI_ConductManager when trust hits tier 2
        public TDPawnStats MaxStats => prefab.TDDefaultStats;
        public IReadOnlyList<DA_BattleAct> Acts => prefab != null ? prefab.battleActs : System.Array.Empty<DA_BattleAct>();
        public string DisplayName => prefab.displayName;
        public Sprite Icon => prefab.portrait;
    }