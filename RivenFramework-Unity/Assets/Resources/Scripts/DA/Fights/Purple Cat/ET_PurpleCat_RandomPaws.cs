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

    public class ET_PurpleCat_RandomPaws  : EnemyTurn
    {
        [Header("Spawning")]
        [SerializeField] private GameObject bulletProjectile;
        [SerializeField] private float duration = 5f;
        [SerializeField] private float spawnInterval = 0.25f;

        [Header("Spawn Position")]
        [SerializeField] private float spawnOutsideDistance = 2f;

        protected override void OnBegin()
        {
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
            if (bulletProjectile == null || context.target == null || context.zone == null) return;
            if (!context.zone.GetRandomOutsidePosition(spawnOutsideDistance, out var spawnPosition)) return;
 
            var direction = (context.TargetPoint - spawnPosition).normalized;
            var position = new Vector3(spawnPosition.x, spawnPosition.y, context.target.transform.position.z);
 
            var projectile = Spawn(bulletProjectile, position, Quaternion.identity);
            if (projectile.TryGetComponent(out HomingProjectile homing)) homing.Initialize(context, direction);
        }
    }
