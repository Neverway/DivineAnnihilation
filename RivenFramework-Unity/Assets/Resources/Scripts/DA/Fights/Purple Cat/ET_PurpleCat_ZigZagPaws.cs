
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
using UnityEngine;
using Random = UnityEngine.Random;

public class ET_PurpleCat_ZigZagPaws  : EnemyTurn
    {
        [Header("Spawning")]
        [SerializeField] private GameObject ZigZagPawjectile;
        [SerializeField] private float duration = 5f;
        [SerializeField] private float spawnInterval = 0.25f;

        [Header("Spawn Position")]
        public Transform spawnPointLeft, spawnPointRight;

        public Vector3 initialScale;

        private int spawnSide = 0;
        private Vector3 spawnScale = Vector3.one;
        private int sign;

        protected override void OnBegin()
        {
            sign = Random.Range(0, 2) == 0 ? -1 : 1;
            initialScale = ZigZagPawjectile.transform.localScale;
            StartCoroutine(SpawnProjectiles());
        }

    
        private IEnumerator SpawnProjectiles()
        {
            var endTime = Time.time + duration;
 
            while (Time.time < endTime)
            {
                SpawnProjectile();
                yield return new WaitForSeconds(spawnInterval);
            }
 
            Finish();
        }

        private void SpawnProjectile()
        {
            if (ZigZagPawjectile == null || context.target == null || context.zone == null) return;

            var position = FlipFlopPosition();
            var projectile = Spawn(ZigZagPawjectile, position, Quaternion.identity);
            projectile.transform.localScale = spawnScale;
            
            var direction = (context.TargetPoint - new Vector2(position.x, position.y)).normalized;
            if (projectile.TryGetComponent(out HomingProjectile homing)) homing.Initialize(context, direction);
            if (projectile.TryGetComponent(out BasicHazard homing2)) homing2.Initialize(context, direction);
        }

        private Vector3 FlipFlopPosition()
        {
            if (sign == -1)
            {
                sign = 1;
                spawnScale = new Vector3(-initialScale.x, initialScale.y, initialScale.z);
                return new Vector3(spawnPointLeft.position.x, spawnPointLeft.position.y, context.target.transform.position.z);
            }

            if (sign == 1)
            {
                sign = -1;
                spawnScale = new Vector3(initialScale.x, initialScale.y, initialScale.z);
                return new Vector3(spawnPointRight.position.x, spawnPointRight.position.y, context.target.transform.position.z);
            }
            return new Vector3(0, 0, context.target.transform.position.z);
        }
    }
