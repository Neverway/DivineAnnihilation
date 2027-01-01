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

using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "Act_EM_", menuName = "Neverway/Battle/Acts/EffectModifier")]
    public class DA_BattleAct_EffectModifier : DA_BattleAct
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Heal")]
        [SerializeField] private float purifyAmount;
        [SerializeField] private float healAmount;
        [Tooltip("Scale the effects by how well the micro went")]
        [SerializeField] private bool scaleWithResult = true;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        public override IEnumerator Perform(BattleActContext _context)
        {
            if (_context.target == null) yield break;
            if (_context.target.isDead && !canUseOnDowned) yield break;

            var scaledPurifyAmount = scaleWithResult ? purifyAmount * _context.result.success : purifyAmount;
            var scaledHealAmount = scaleWithResult ? healAmount * _context.result.success : healAmount;
            BattleCombat.Purify(_context.target, scaledPurifyAmount);
            BattleCombat.Heal(_context.target, scaledHealAmount);

            yield return null;
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
