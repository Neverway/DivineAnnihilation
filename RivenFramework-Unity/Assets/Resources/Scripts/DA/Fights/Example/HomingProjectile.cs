using UnityEngine;

public class HomingProjectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 5f;

    [Tooltip("Maximum turning speed in degrees per second")]
    [SerializeField] private float homingStrength = 12f;

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 10f;

    private Transform target;
    private Vector2 direction;

    public void Initialize(Transform _target, Vector2 _direction)
    {
        target = _target;
        direction = _direction.normalized;

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (target != null)
        {
            Vector2 desiredDirection = (Vector2)target.position -
                                       (Vector2)transform.position;

            if (desiredDirection.sqrMagnitude > 0.001f)
            {
                desiredDirection.Normalize();

                float maxRadians = homingStrength * Mathf.Deg2Rad * Time.deltaTime;

                float angle = Vector2.SignedAngle(direction, desiredDirection);

                angle = Mathf.Clamp(angle, -homingStrength * Time.deltaTime,
                    homingStrength * Time.deltaTime);

                direction = Quaternion.Euler(0f, 0f, angle) * direction;
            }
        }

        transform.position += (Vector3)(direction * speed * Time.deltaTime);
    }
}