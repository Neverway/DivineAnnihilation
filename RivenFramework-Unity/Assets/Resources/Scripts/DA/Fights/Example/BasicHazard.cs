using UnityEngine;

public class BasicHazard : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Vector2 direction;

    public bool useHoming;
    [Tooltip("Maximum turning speed in degrees per second")]
    [SerializeField] private float homingStrength = 12f;

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 10f;

    private EnemyTurnContext context;

   
    public void Initialize(EnemyTurnContext _context, Vector2 _direction)
    {
        context = _context;
        if (useHoming) direction = _direction.normalized;
 
        Destroy(gameObject, lifetime / EnemyTurn.speed);
    }
 
    private void Update()
    {
        if (direction == Vector2.zero) return;
 
        if (context != null && context.target != null)
        {
            if (useHoming)
            {
                var desiredDirection = context.TargetPoint - (Vector2)transform.position;
                if (desiredDirection.sqrMagnitude > 0.001f)
                {
                    var angle = Vector2.SignedAngle(direction, desiredDirection);
                    var maxTurn = homingStrength * EnemyTurn.speed * Time.deltaTime;
                    angle = Mathf.Clamp(angle, -maxTurn, maxTurn);
                    direction = Quaternion.Euler(0f, 0f, angle) * direction;
                }
            }
        }
 
        transform.position += (Vector3)(direction * moveSpeed * EnemyTurn.speed * Time.deltaTime);
    }
}