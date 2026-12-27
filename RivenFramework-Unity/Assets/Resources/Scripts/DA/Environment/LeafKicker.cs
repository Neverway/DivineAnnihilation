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

using System.Collections.Generic;
using UnityEngine;

    public class LeafKicker : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        public Vector2 feetOffset = new Vector2(0f, -0.7f);
        public float radius = 0.45f;
        public float minSpeed = 0.3f;
        public float teleportDistance = 3f;   
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public Vector2 Previous { get; private set; }
        public Vector2 Current { get; private set; }
        public float Speed { get; private set; }
        Vector2 Feet => (Vector2)transform.position + feetOffset;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        public static readonly List<LeafKicker> All = new List<LeafKicker>();
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        
        void OnEnable()
        {
            Previous = Current = Feet;
            Speed = 0f;
            All.Add(this);
        }
 
        void OnDisable() => All.Remove(this);
 
        void LateUpdate()
        {
            Previous = Current;
            Current = Feet;
            float moved = Vector2.Distance(Previous, Current);
            Speed = Time.deltaTime > 0f && moved < teleportDistance ? moved / Time.deltaTime : 0f;
        }
 
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.matrix = Matrix4x4.TRS(Feet, Quaternion.identity, new Vector3(1f, 0.5f, 1f));
            Gizmos.DrawWireSphere(Vector3.zero, radius);
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
