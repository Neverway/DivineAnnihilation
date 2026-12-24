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

using UnityEngine;

    [RequireComponent(typeof(TDPawn))]
    public class TDPawn_PlayerControl : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        private TDPawn pawn;
        private InputActions inputActions;
        private InputActions.TopDownActions input;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private Vector2 moveDirection;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        private void Awake()
        {
            pawn = GetComponent<TDPawn>();
            inputActions = new InputActions();
            input = inputActions.TopDown;
        }

        private void OnEnable()
        {
            input.Enable();
        }

        private void OnDisable()
        {
            input.Disable();
            moveDirection = Vector2.zero;
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
        }

        private void Update()
        {
            if (pawn.IsPaused || pawn.isDead)
            {
                moveDirection = Vector2.zero;
                return;
            }

            moveDirection = input.Move.ReadValue<Vector2>();
        }

        private void FixedUpdate()
        {
            pawn.TDaction.Move(pawn, moveDirection);
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
