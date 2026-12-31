//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//  The cat itches above the field. Fur balls rain down and build a pile from the bottom. Once the pile is tall
//  enough, fleas jump out of it in arcs and the turn ends.
//====================================================================================================================//

using System.Collections;
using UnityEngine;

public class ET_PurpleCat_Fleas : ET_PurpleCat_Base
    {
        [Header("Cat")]
        [SerializeField] private float catHeightAboveZone = 1.5f;
        [SerializeField] private float catMoveDuration = 0.6f;
        [SerializeField] private string itchBool = "Itching";

        [Header("Fur Balls")]
        [SerializeField] private GameObject furBallPrefab;
        [SerializeField] private float furBallInterval = 0.35f;
        [SerializeField] private float furBallFallSpeed = 2.5f;
        [SerializeField] private float furBallSway = 2.5f;
        [SerializeField] private int maxBounces = 2;
        [SerializeField] private float dropSpread = 1.5f;

        [Header("Fur Pile")]
        [SerializeField] private GameObject furPilePrefab;
        [SerializeField] private float heightPerFurBall = 0.12f;
        [SerializeField] private float pileRiseSpeed = 1f;
        [SerializeField] private float pileSinkSpeed = 3f;
        [SerializeField, Range(0.1f, 1f)] private float fleaHeight = 0.4f;

        [Header("Fleas")]
        [SerializeField] private GameObject fleaPrefab;
        [SerializeField] private int fleaCount = 8;
        [SerializeField] private float fleaInterval = 0.08f;
        [SerializeField] private Vector2 fleaSideSpeed = new Vector2(3f, 6f);
        [SerializeField] private Vector2 fleaUpSpeed = new Vector2(5f, 8f);
        [SerializeField] private float fleaGravity = 14f;
        [SerializeField] private float fleaEndDelay = 2f;

        private Transform pile;
        private Vector3 pileBaseScale = Vector3.one;
        private float pileHeight;
        private float targetPileHeight;
        private float zoneWidth, zoneBottom, zoneCenterX, planeZ;
        private int furBallsInFlight;
        private bool sinking;

        protected override void OnTurnBegin()
        {
            StartCoroutine(Run());
        }

        private void Update()
        {
            if (pile == null) return;
            var speed = sinking ? pileSinkSpeed : pileRiseSpeed;
            pileHeight = Mathf.MoveTowards(pileHeight, targetPileHeight, speed * Time.deltaTime);
            ApplyPile();
        }

        public override IEnumerator PlayOutro()
        {
            SetCatBool(itchBool, false);
            sinking = true;
            targetPileHeight = 0f;

            var waited = 0f;
            while (pile != null && pileHeight > 0.01f && waited < 3f)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            yield return base.PlayOutro();
        }

        private IEnumerator Run()
        {
            if (furBallPrefab == null || furPilePrefab == null || context.zone == null)
            {
                Finish();
                yield break;
            }

            var bounds = ZoneBounds;
            zoneWidth = bounds.size.x;
            zoneBottom = bounds.min.y;
            zoneCenterX = bounds.center.x;
            planeZ = PlaneZ;
            var threshold = bounds.size.y * fleaHeight;

            if (Cat != null)
                yield return MoveCat(new Vector3(bounds.center.x, bounds.max.y + catHeightAboveZone, Cat.position.z), catMoveDuration);
            SetCatBool(itchBool, true);

            pileBaseScale = furPilePrefab.transform.localScale;
            pile = Spawn(furPilePrefab, new Vector3(zoneCenterX, zoneBottom, planeZ), Quaternion.identity).transform;
            ApplyPile();

            while (targetPileHeight + furBallsInFlight * heightPerFurBall < threshold)
            {
                SpawnFurBall(bounds);
                yield return new WaitForSeconds(furBallInterval);
            }

            var waited = 0f;
            while ((pileHeight < threshold - 0.02f || furBallsInFlight > 0) && waited < 10f)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            SetCatBool(itchBool, false);
            for (var i = 0; i < fleaCount; i++)
            {
                SpawnFlea(bounds);
                yield return new WaitForSeconds(fleaInterval);
            }

            yield return new WaitForSeconds(fleaEndDelay);
            Finish();
        }

        private void ApplyPile()
        {
            pile.position = new Vector3(zoneCenterX, zoneBottom, planeZ);
            pile.localScale = new Vector3(zoneWidth, pileHeight, pileBaseScale.z);
        }

        private void SpawnFurBall(Bounds _bounds)
        {
            var catX = Cat != null ? Cat.position.x : _bounds.center.x;
            var x = Mathf.Clamp(catX + Random.Range(-dropSpread, dropSpread), _bounds.min.x, _bounds.max.x);
            var y = Cat != null ? Cat.position.y : _bounds.max.y + 1f;

            var instance = Spawn(furBallPrefab, new Vector3(x, y, planeZ), Quaternion.identity);
            if (!instance.TryGetComponent(out FurBall furBall)) return;

            furBallsInFlight++;
            furBall.Launch(
                _bounds,
                furBallFallSpeed,
                Random.Range(-furBallSway, furBallSway),
                Random.Range(0, maxBounces + 1),
                () => zoneBottom + pileHeight,
                () =>
                {
                    furBallsInFlight--;
                    targetPileHeight += heightPerFurBall;
                });
        }

        private void SpawnFlea(Bounds _bounds)
        {
            if (fleaPrefab == null) return;

            var x = Random.Range(_bounds.min.x + 0.5f, _bounds.max.x - 0.5f);
            var instance = Spawn(fleaPrefab, new Vector3(x, zoneBottom + pileHeight, planeZ), Quaternion.identity);
            if (!instance.TryGetComponent(out FleaProjectile flea)) return;

            var side = x < _bounds.center.x ? -1f : 1f;
            if (Random.value < 0.15f) side = -side;
            var velocity = new Vector2(side * Random.Range(fleaSideSpeed.x, fleaSideSpeed.y), Random.Range(fleaUpSpeed.x, fleaUpSpeed.y));
            flea.Launch(velocity, fleaGravity, _bounds.min.y - 3f);
        }
    }