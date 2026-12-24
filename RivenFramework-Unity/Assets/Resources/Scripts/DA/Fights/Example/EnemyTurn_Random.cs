using System.Collections;
using UnityEngine;

public class EnemyTurn_Random : EnemyTurn
{
    [Header("Spawning")]
    [SerializeField] private GameObject bulletProjectile;
    [SerializeField] private float duration = 5f;
    [SerializeField] private float spawnInterval = 0.25f;

    [Header("Spawn Position")]
    [SerializeField] private float spawnOutsideDistance = 2f;

    private Transform target;

    protected override void OnBegin()
    {
        target = context.target.transform;
        StartCoroutine(SpawnProjectiles());
    }

    private IEnumerator SpawnProjectiles()
    {
        float endTime = Time.time + duration;

        while (Time.time < endTime)
        {
            SpawnProjectile();
            yield return new WaitForSeconds(spawnInterval);
        }

        Finish();
    }

    private void SpawnProjectile()
    {
        if (bulletProjectile == null || target == null || context.zone == null)
            return;

        if (!context.zone.GetRandomOutsidePosition(
                spawnOutsideDistance, out Vector2 spawnPosition))
            return;

        Vector2 direction = (Vector2)target.position - spawnPosition;
        direction.Normalize();

        Vector3 position = new Vector3(
            spawnPosition.x,
            spawnPosition.y,
            target.position.z
        );

        GameObject projectile = Instantiate(
            bulletProjectile,
            position,
            Quaternion.identity
        );

        HomingProjectile homing = projectile.GetComponent<HomingProjectile>();

        if (homing != null)
            homing.Initialize(target, direction);
    }
}