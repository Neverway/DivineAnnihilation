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
        public static float speed { get; set; } = 1f;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private readonly List<GameObject> spawned = new();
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

        protected void OnDestroy()
        {
            foreach (var instance in spawned)
                if (instance != null) Destroy(instance);
            spawned.Clear();
        }

        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        protected static WaitForSeconds Wait(float _seconds) => new(_seconds / speed);
        protected GameObject Spawn(GameObject _prefab, Vector3 _position, Quaternion _rotation)
        {
            var instance = Instantiate(_prefab, _position, _rotation);
            spawned.Add(instance);
            return instance;
        }
        #endregion
        #endregion
    }

    
    public class EnemyTurnContext
    {
        public Pawn target;
        public BattleZone zone;
        public IReadOnlyList<Pawn> enemies;
        public BattleState state;
 
        public Vector2 TargetPoint
        {
            get
            {
                if (target == null) return Vector2.zero;
                if (zone != null && zone.TryGetFootprint(target, out var bounds)) return bounds.center;
                return target.transform.position;
            }
        }
    }

    