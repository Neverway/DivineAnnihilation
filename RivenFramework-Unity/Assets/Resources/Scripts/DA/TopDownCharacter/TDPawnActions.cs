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

using RivenFramework;
using UnityEngine;

    public class TDPawnActions : PawnActions
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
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
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void Move(TDPawn _pawn, Vector2 _direction)
        {
            var body = _pawn.physicsbody;
            if (body == null || body.isKinematic) return;

            var stats = _pawn.TDCurrentStats;
            var wanted = Vector2.ClampMagnitude(_direction, 1f) * stats.moveSpeed;
            var current = new Vector2(body.velocity.x, body.velocity.y);

            var pushing = wanted.sqrMagnitude > 0.0001f;
            var reversing = pushing && Vector2.Dot(current, wanted) < 0f;
            var rate = pushing && !reversing ? stats.acceleration : stats.deceleration;

            var next = Vector2.MoveTowards(current, wanted, rate * Time.fixedDeltaTime);
            body.velocity = new Vector3(next.x, next.y, 0f);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        #endregion
        #endregion
    }
