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
using RivenFramework;
using UnityEngine;

    public abstract class MicroGame : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Micro Game")]
        [Tooltip("How long to show shutuff like the results until the microgame is closed")]
        [SerializeField] private float outroDuration = 0.5f;
        [Tooltip("If success value is lower than this it counts as a miss")]
        [Range(0f, 1f)] [SerializeField] private float missBelow = 0.01f;
        [Tooltip("A success at or above this counts as perfect hit")]
        [Range(0f, 1f)] [SerializeField] private float perfectAtOrAbove = 0.95f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        [Tooltip("Who is doing what to who")]
        public MicroGameContext context { get; private set; }
        [Tooltip("Success results are sent once this gets set to true")]
        public bool isFinished { get; private set; }
        [Tooltip("A scale from 0-1 on how perfect the microgame result was")]
        public float success { get; private set; }
        public MicroGameGrade grade { get; private set; } = MicroGameGrade.Hit;
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        protected InputActions.Menu2DActions input;
        private InputActions inputActions;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        protected virtual void OnDestroy()
        {
            inputActions?.Dispose();
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        /// <summary>
        /// Called by the battle manager when this is created
        /// </summary>
        public void Begin(MicroGameContext _context)
        {
            context = _context;
            inputActions = new InputActions();
            input = inputActions.Menu2D;
            input.Enable();
            OnBegin();
        }

        /// <summary>
        /// Plays out once the microgame is finished, used for results and super amazing effects and stuff
        /// </summary>
        public virtual IEnumerator PlayOutro()
        {
            yield return new WaitForSeconds(outroDuration);
        }

        /// <summary>
        /// End the micro early and mark result as a miss
        /// </summary>
        public void Abort()
        {
            Finish(0f);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        /// <summary>
        /// Used when the micro is started to pull content from context for stuff like weapon types
        /// </summary>
        protected abstract void OnBegin();

        /// <summary>
        /// Called to finish the micro game and report its results
        /// </summary>
        protected void Finish(float _success)
        {
            if (isFinished) return;
            success = Mathf.Clamp01(_success);
            grade = success < missBelow ? MicroGameGrade.Miss : success >= perfectAtOrAbove ? MicroGameGrade.Perfect : MicroGameGrade.Hit;
            isFinished = true;
            input.Disable();
            OnFinished();
        }

        protected virtual void OnFinished()
        {
        }
        #endregion
        #endregion
    }

    public class MicroGameContext
    {
        public BattleActionSelection selection;
        public Pawn actor;
        public Pawn target;
        [Tooltip("The attackers equipped weapon")]
        public DA_Item_Weapon weapon;
        public Transform attackerView;
        public Transform targetView;
    }
    
    public enum MicroGameGrade
    {
        Miss,
        Hit,
        Perfect
    }