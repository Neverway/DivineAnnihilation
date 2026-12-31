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
using DG.Tweening;
using RivenFramework;
using UnityEngine;

    public class BattleZone : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Shape")]
        [SerializeField] private Transform[] corners;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float edgePadding = 0.25f;

        [Header("Visuals")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float openDuration = 0.3f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        private class Occupant
        {
            public Pawn pawn;
            public Rigidbody body;
            public Collider footprint;
            public TDPawn_PlayerControl control;
            public TDPawn_BattleAnimator animator;
        }
        private readonly List<Occupant> occupants = new();
        private readonly Vector2[] testPoints = new Vector2[4];
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public Vector3 SpawnPosition => spawnPoint ? spawnPoint.position : transform.position;
        public bool IsOpen { get; private set; }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private Vector3 openScale = Vector3.one;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        private void Awake()
        {
            if (!visualRoot) return;
            openScale = visualRoot.localScale;
            visualRoot.gameObject.SetActive(false);
        }

        private void FixedUpdate()
        {
            foreach (var occupant in occupants)
            {
                if (occupant.body == null) continue;

                var velocity = (Vector2)occupant.body.velocity;
                if (KeepInside(occupant, ref velocity))
                    occupant.body.velocity = new Vector3(velocity.x, velocity.y, 0f);

                if (occupant.animator != null) occupant.animator.SetMovement(velocity);
            }
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public IEnumerator Open()
        {
            if (IsOpen) yield break;
            IsOpen = true;
            if (!visualRoot) yield break;

            visualRoot.gameObject.SetActive(true);
            visualRoot.localScale = Vector3.zero;
            yield return visualRoot.DOScale(openScale, openDuration).SetEase(Ease.OutBack).SetLink(gameObject).WaitForCompletion();
        }

        public IEnumerator Close()
        {
            if (!IsOpen) yield break;
            IsOpen = false;
            if (!visualRoot) yield break;

            yield return visualRoot.DOScale(Vector3.zero, openDuration).SetEase(Ease.InCubic).SetLink(gameObject).WaitForCompletion();
            visualRoot.gameObject.SetActive(false);
        }

        public bool IsOccupied(Pawn _pawn)
        {
            return occupants.Exists(occupant => occupant.pawn == _pawn);
        }

        public void Occupy(Pawn _pawn)
        {
            if (IsOccupied(_pawn)) return;

            _pawn.TryGetComponent(out Rigidbody body);
            _pawn.TryGetComponent(out TDPawn_PlayerControl control);
            _pawn.TryGetComponent(out TDPawn_BattleAnimator animator);

            if (body != null)
            {
                body.isKinematic = false;
                body.useGravity = false;
                body.drag = 0f;
                body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
                body.velocity = Vector3.zero;
            }
            if (control != null) control.enabled = true;
            
            Collider footprint = null;
            foreach (var candidate in _pawn.GetComponentsInChildren<Collider>())
            {
                if (!candidate.enabled || candidate.isTrigger) continue;
                footprint = candidate;
                break;
            }
            occupants.Add(new Occupant { pawn = _pawn, body = body, footprint = footprint, control = control, animator = animator });
        }

        public void Release(Pawn _pawn)
        {
            var index = occupants.FindIndex(occupant => occupant.pawn == _pawn);
            if (index < 0) return;

            var occupant = occupants[index];
            occupants.RemoveAt(index);

            if (occupant.control != null) occupant.control.enabled = false;
            if (occupant.animator != null) occupant.animator.SetMovement(Vector2.zero);
            if (occupant.body != null)
            {
                occupant.body.velocity = Vector3.zero;
                occupant.body.isKinematic = true;
                occupant.body.constraints = RigidbodyConstraints.None;
            }
        }

        public bool Constrain(Vector2 _position, out Vector2 _corrected, out Vector2 _inward)
        {
            _corrected = _position;
            _inward = Vector2.zero;
            if (corners == null || corners.Length < 3) return false;

            var closest = ClosestEdgePoint(_position);
            var inside = Contains(_position);
            if (inside && Vector2.Distance(_position, closest) >= edgePadding) return false;

            var intoZone = inside ? _position - closest : closest - _position;
            _inward = intoZone.sqrMagnitude > 0.000001f ? intoZone.normalized : (Center() - _position).normalized;
            _corrected = closest + _inward * edgePadding;
            return true;
        }
        
        public bool GetRandomOutsidePosition(float _distance, out Vector2 _position)
        {
            _position = Vector2.zero;

            if (corners == null || corners.Length < 3)
                return false;

            float perimeter = 0f;

            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 a = corners[i].position;
                Vector2 b = corners[(i + 1) % corners.Length].position;

                perimeter += Vector2.Distance(a, b);
            }

            if (perimeter <= 0f)
                return false;

            float distance = Random.Range(0f, perimeter);

            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 a = corners[i].position;
                Vector2 b = corners[(i + 1) % corners.Length].position;

                Vector2 edge = b - a;
                float edgeLength = edge.magnitude;

                if (distance > edgeLength)
                {
                    distance -= edgeLength;
                    continue;
                }

                Vector2 edgeDirection = edge / edgeLength;
                Vector2 edgePosition = a + edgeDirection * distance;

                Vector2 outward = Vector2.Perpendicular(edgeDirection);

                Vector2 center = Center();

                if (Vector2.Dot(outward, center - edgePosition) > 0f)
                    outward = -outward;

                _position = edgePosition + outward * _distance;
                return true;
            }

            return false;
        }
        
        public Bounds GetBounds()
        {
            if (corners == null || corners.Length == 0) return new Bounds(transform.position, Vector3.zero);

            var bounds = new Bounds(corners[0].position, Vector3.zero);
            for (var i = 1; i < corners.Length; i++) bounds.Encapsulate(corners[i].position);
            return bounds;
        }
        
        public bool TryGetFootprint(Pawn _pawn, out Bounds _bounds)
        {
            foreach (var occupant in occupants)
            {
                if (occupant.pawn != _pawn) continue;
                _bounds = occupant.footprint != null
                    ? occupant.footprint.bounds
                    : new Bounds(_pawn.transform.position, Vector3.one * 0.5f);
                return true;
            }
            _bounds = default;
            return false;
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private bool Contains(Vector2 _point)
        {
            var inside = false;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                Vector2 a = corners[i].position;
                Vector2 b = corners[j].position;
                if ((a.y > _point.y) != (b.y > _point.y) &&
                    _point.x < (b.x - a.x) * (_point.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private Vector2 ClosestEdgePoint(Vector2 _point)
        {
            var best = Vector2.zero;
            var bestDistance = float.MaxValue;

            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                Vector2 a = corners[j].position;
                Vector2 b = corners[i].position;
                var edge = b - a;
                var t = edge.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(_point - a, edge) / edge.sqrMagnitude) : 0f;
                var candidate = a + edge * t;
                var distance = (candidate - _point).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }
            return best;
        }

        private Vector2 Center()
        {
            Vector2 total = Vector2.zero;
            foreach (var corner in corners) total += (Vector2)corner.position;
            return total / corners.Length;
        }

        private void OnDrawGizmos()
        {
            if (corners == null || corners.Length < 2) return;
            Gizmos.color = Color.cyan;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
                if (corners[i] && corners[j]) Gizmos.DrawLine(corners[j].position, corners[i].position);
            if (spawnPoint)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(spawnPoint.position, 0.2f);
            }
        }
        
        private int GatherTestPoints(Occupant _occupant)
        {
            if (_occupant.footprint != null)
            {
                var bounds = _occupant.footprint.bounds;
                testPoints[0] = new Vector2(bounds.min.x, bounds.min.y);
                testPoints[1] = new Vector2(bounds.max.x, bounds.min.y);
                testPoints[2] = new Vector2(bounds.max.x, bounds.max.y);
                testPoints[3] = new Vector2(bounds.min.x, bounds.max.y);
                return 4;
            }

            testPoints[0] = _occupant.body.position;
            return 1;
        }

        private bool KeepInside(Occupant _occupant, ref Vector2 _velocity)
        {
            var count = GatherTestPoints(_occupant);
            var shift = Vector2.zero;
            var moved = false;

            for (var pass = 0; pass < 3; pass++)
            {
                var worstPush = Vector2.zero;
                var worstInward = Vector2.zero;
                var worstSqr = 0.000001f;

                for (var i = 0; i < count; i++)
                {
                    var point = testPoints[i] + shift;
                    if (!Constrain(point, out var corrected, out var inward)) continue;

                    var push = corrected - point;
                    if (push.sqrMagnitude <= worstSqr) continue;
                    worstSqr = push.sqrMagnitude;
                    worstPush = push;
                    worstInward = inward;
                }

                if (worstInward == Vector2.zero) break;

                shift += worstPush;
                moved = true;

                var into = Vector2.Dot(_velocity, worstInward);
                if (into < 0f) _velocity -= worstInward * into;
            }

            if (moved)
            {
                var position = _occupant.body.position;
                _occupant.body.position = new Vector3(position.x + shift.x, position.y + shift.y, position.z);
            }
            return moved;
        }
        #endregion
        #endregion
    }
