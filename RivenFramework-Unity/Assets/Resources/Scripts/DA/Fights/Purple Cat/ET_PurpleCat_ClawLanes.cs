//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//  Big paws appear above the field, show their claws, then swipe down fast. Each volley uses one or two of the lanes,
//  and there's always a clear lane left.
//====================================================================================================================//

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ET_PurpleCat_ClawLanes : EnemyTurn
    {
        [Header("Paws")]
        [SerializeField] private GameObject clawPawPrefab;
        [SerializeField] private int laneCount = 3;
        [SerializeField] private int volleys = 4;
        [SerializeField] private int maxSimultaneous = 2;

        [Header("Timing")]
        [SerializeField] private float startDelay = 0.5f;
        [SerializeField] private float appearDuration = 0.2f;
        [SerializeField] private float telegraphTime = 0.8f;
        [SerializeField] private float clawsHoldTime = 0.15f;
        [SerializeField] private float swipeDuration = 0.25f;
        [SerializeField] private float volleyInterval = 0.5f;
        [SerializeField] private float endDelay = 0.5f;

        [Header("Position")]
        [SerializeField] private float appearHeightAboveZone = 1.5f;
        [SerializeField] private float swipeOvershoot = 2f;

        private List<int> previousLanes = new List<int>();

        protected override void OnBegin()
        {
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (clawPawPrefab == null || context.zone == null)
            {
                Finish();
                yield break;
            }

            yield return new WaitForSeconds(startDelay);

            var bounds = context.zone.GetBounds();
            var z = context.target != null ? context.target.transform.position.z : 0f;

            for (var volley = 0; volley < volleys; volley++)
            {
                var lanes = PickLanes();
                var paws = new List<ClawPaw>();

                foreach (var lane in lanes)
                {
                    var x = bounds.min.x + bounds.size.x * (lane + 0.5f) / laneCount;
                    var instance = Spawn(clawPawPrefab, new Vector3(x, bounds.max.y + appearHeightAboveZone, z), Quaternion.identity);
                    if (!instance.TryGetComponent(out ClawPaw paw)) continue;

                    paw.Appear(appearDuration);
                    paw.Shake(telegraphTime);
                    paws.Add(paw);
                }

                yield return new WaitForSeconds(telegraphTime);

                foreach (var paw in paws) if (paw != null) paw.Extend();
                yield return new WaitForSeconds(clawsHoldTime);

                foreach (var paw in paws)
                {
                    if (paw == null) continue;
                    paw.Swipe(new Vector3(paw.transform.position.x, bounds.min.y - swipeOvershoot, z), swipeDuration);
                }

                yield return new WaitForSeconds(swipeDuration + volleyInterval);
            }

            yield return new WaitForSeconds(endDelay);
            Finish();
        }

        private List<int> PickLanes()
        {
            var count = Mathf.Clamp(Random.Range(1, maxSimultaneous + 1), 1, Mathf.Max(1, laneCount - 1));
            List<int> chosen = null;

            for (var attempt = 0; attempt < 4; attempt++)
            {
                var pool = new List<int>();
                for (var i = 0; i < laneCount; i++) pool.Add(i);

                chosen = new List<int>();
                for (var i = 0; i < count; i++)
                {
                    var pick = Random.Range(0, pool.Count);
                    chosen.Add(pool[pick]);
                    pool.RemoveAt(pick);
                }

                chosen.Sort();
                if (!SameLanes(chosen, previousLanes)) break;
            }

            previousLanes = chosen;
            return chosen;
        }

        private static bool SameLanes(List<int> _a, List<int> _b)
        {
            if (_a.Count != _b.Count) return false;
            for (var i = 0; i < _a.Count; i++)
                if (_a[i] != _b[i]) return false;
            return true;
        }
    }