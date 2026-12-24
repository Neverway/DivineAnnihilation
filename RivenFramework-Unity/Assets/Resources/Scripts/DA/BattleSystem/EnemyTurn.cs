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
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

    public abstract class EnemyTurn : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public EnemyTurnContext context { get; private set; }
        public bool isFinished { get; private set; }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        /// <summary>
        /// Called by the battle manager once the target character has been whisked into the battle zone
        /// </summary>
        public void Begin(EnemyTurnContext _context)
        {
            context = _context;
            OnBegin();
        }
        
        /// <summary>
        /// Called by the battle manager if the turn never ends (failsafe for my shitty code)
        /// </summary>
        public void Abort()
        {
            Finish();
        }
        
        /// <summary>
        /// Called right after the turn finishes but before it is despawned
        /// </summary>
        public virtual IEnumerator PlayOutro()
        {
            yield break;
        }
        
        /// <summary>
        /// Where the attack pattern begins
        /// </summary>
        protected abstract void OnBegin();
        
        /// <summary>
        /// Call when the attack pattern is finished
        /// </summary>
        protected void Finish()
        {
            if (isFinished) return;
            isFinished = true;
            OnFinished();
        }

        protected virtual void OnFinished()
        {
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }

    public class EnemyTurnContext
    {
        public Pawn target;
        public BattleZone zone;
        public IReadOnlyList<Pawn> enemies;
        public BattleState state;
    }

    