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
using UnityEngine;

public class FurBall : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 90f;

    private Bounds area;
    private Vector2 velocity;
    private int bouncesLeft;
    private Func<float> floorY;
    private Action onLanded;

    public void Launch(Bounds _area, float _fallSpeed, float _sideSpeed, int _bounces, Func<float> _floorY, Action _onLanded)
    {
        area = _area;
        velocity = new Vector2(_sideSpeed, -_fallSpeed);
        bouncesLeft = _bounces;
        floorY = _floorY;
        onLanded = _onLanded;
    }

    private void Update()
    {
        var position = transform.position;
        position.x += velocity.x * Time.deltaTime;
        position.y += velocity.y * Time.deltaTime;

        if (position.x < area.min.x || position.x > area.max.x)
        {
            position.x = Mathf.Clamp(position.x, area.min.x, area.max.x);
            velocity.x = bouncesLeft > 0 ? -velocity.x : 0f;
            if (bouncesLeft > 0) bouncesLeft--;
        }

        transform.position = position;
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        if (floorY != null && position.y <= floorY())
        {
            onLanded?.Invoke();
            Destroy(gameObject);
        }
    }
}