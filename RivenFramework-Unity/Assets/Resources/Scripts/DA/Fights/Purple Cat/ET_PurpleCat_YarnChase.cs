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

public class ET_PurpleCat_YarnChase : ET_PurpleCat_Base
    {
        [Header("Objects")]
        [SerializeField] private GameObject yarnBallPrefab;
        [SerializeField] private GameObject stringSegmentPrefab;

        [Header("Yarn")]
        [SerializeField] private int dashCount = 5;
        [SerializeField] private float dashSpeed = 14f;
        [SerializeField] private float turnPause = 0.15f;
        [SerializeField] private float startDelay = 0.6f;
        [SerializeField] private float offscreenMargin = 1.5f;
        [SerializeField] private float minDashDistance = 6f;
        [SerializeField] private float spinPerUnit = 120f;

        [Header("String")]
        [SerializeField] private float stringLength = 10f;
        [SerializeField] private float pointSpacing = 0.25f;
        [SerializeField] private float retractSpeed = 20f;

        [Header("Cat")]
        [SerializeField] private float catFollowDistance = 3f;
        [SerializeField] private float catArriveDuration = 0.5f;
        [SerializeField] private bool catSpriteFacesRight = true;

        private Transform yarn;
        private YarnTrail trail;
        private bool addingPoints;
        private bool catFollowing;

        protected override void OnTurnBegin()
        {
            StartCoroutine(Run());
        }
        
        protected override void OnFinished()
        {
            catFollowing = false;
            base.OnFinished();
        }

        private void Update()
        {
            if (trail == null || yarn == null) return;

            var head = (Vector2)yarn.position;
            trail.Update(head, addingPoints);

            var cat = Cat;
            if (!catFollowing || cat == null) return;

            var spot = trail.PointBehind(head, catFollowDistance);
            var toYarn = head - spot;
            cat.position = new Vector3(spot.x, spot.y, cat.position.z);

            if (Mathf.Abs(toYarn.x) > 0.05f)
            {
                var scale = cat.localScale;
                var facingRight = toYarn.x > 0f;
                scale.x = Mathf.Abs(scale.x) * (facingRight == catSpriteFacesRight ? 1f : -1f);
                cat.localScale = scale;
            }
        }

        private IEnumerator Run()
        {
            if (yarnBallPrefab == null || stringSegmentPrefab == null || context.zone == null)
            {
                Finish();
                yield break;
            }

            var bounds = ZoneBounds;
            var z = PlaneZ;

            var edge = Random.Range(0, 4);
            var start = EdgePoint(bounds, edge, Random.value, offscreenMargin);
            yarn = Spawn(yarnBallPrefab, new Vector3(start.x, start.y, z), Quaternion.identity).transform;

            trail = new YarnTrail(
                () => Spawn(stringSegmentPrefab, Vector3.zero, Quaternion.identity).transform,
                stringSegmentPrefab.transform.localScale,
                pointSpacing,
                stringLength,
                z);
            addingPoints = true;

            if (Cat != null) yield return MoveCat(new Vector3(start.x, start.y, Cat.position.z), catArriveDuration);
            catFollowing = true;
            yield return Wait(startDelay);

            for (var dash = 0; dash < dashCount; dash++)
            {
                var nextEdge = (edge + Random.Range(1, 4)) % 4;
                Vector2 target = Vector2.zero;
                for (var attempt = 0; attempt < 8; attempt++)
                {
                    target = EdgePoint(bounds, nextEdge, Random.value, offscreenMargin);
                    if (Vector2.Distance(yarn.position, target) >= minDashDistance) break;
                }

                var destination = new Vector3(target.x, target.y, z);
                while (Vector2.Distance(yarn.position, destination) > 0.01f)
                {
                    var before = yarn.position;
                    yarn.position = Vector3.MoveTowards(yarn.position, destination, dashSpeed * speed * Time.deltaTime);
                    yarn.Rotate(0f, 0f, -(yarn.position.x - before.x) * spinPerUnit);
                    yield return null;
                }

                edge = nextEdge;
                yield return Wait(turnPause);
            }

            addingPoints = false;
            while (trail.maxLength > 0.01f)
            {
                trail.maxLength = Mathf.MoveTowards(trail.maxLength, 0f, retractSpeed * speed * Time.deltaTime);
                yield return null;
            }

            catFollowing = false;
            Finish();
        }

        private static Vector2 EdgePoint(Bounds _bounds, int _edge, float _t, float _margin)
        {
            var min = (Vector2)_bounds.min - Vector2.one * _margin;
            var max = (Vector2)_bounds.max + Vector2.one * _margin;

            switch (_edge)
            {
                case 0: return new Vector2(Mathf.Lerp(min.x, max.x, _t), min.y);
                case 1: return new Vector2(max.x, Mathf.Lerp(min.y, max.y, _t));
                case 2: return new Vector2(Mathf.Lerp(max.x, min.x, _t), max.y);
                default: return new Vector2(min.x, Mathf.Lerp(max.y, min.y, _t));
            }
        }
    }