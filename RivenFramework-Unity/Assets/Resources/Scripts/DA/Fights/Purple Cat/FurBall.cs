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
        private float gravity;
        private float maxFallSpeed;
        private int bouncesLeft;
        private Func<float> floorY;
        private Action onLanded;

        public void Launch(Bounds _area, Vector2 _velocity, float _gravity, float _maxFallSpeed, int _bounces, Func<float> _floorY, Action _onLanded)
        {
            area = _area;
            velocity = _velocity;
            gravity = _gravity;
            maxFallSpeed = _maxFallSpeed;
            bouncesLeft = _bounces;
            floorY = _floorY;
            onLanded = _onLanded;
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime * EnemyTurn.speed;
            velocity.y = Mathf.Max(velocity.y - gravity * deltaTime, -maxFallSpeed);

            var position = transform.position;
            position.x += velocity.x * deltaTime;
            position.y += velocity.y * deltaTime;

            if (position.x < area.min.x || position.x > area.max.x)
            {
                position.x = Mathf.Clamp(position.x, area.min.x, area.max.x);
                velocity.x = bouncesLeft > 0 ? -velocity.x : 0f;
                if (bouncesLeft > 0) bouncesLeft--;
            }

            transform.position = position;
            transform.Rotate(0f, 0f, spinSpeed * deltaTime);

            if (floorY != null && position.y <= floorY())
            {
                onLanded?.Invoke();
                Destroy(gameObject);
            }
        }
    }