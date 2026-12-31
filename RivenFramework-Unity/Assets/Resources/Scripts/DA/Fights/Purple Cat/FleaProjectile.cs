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

using UnityEngine;

public class FleaProjectile : MonoBehaviour
{
    private Vector2 velocity;
    private float gravity;
    private float killY;

    public void Launch(Vector2 _velocity, float _gravity, float _killY)
    {
        velocity = _velocity;
        gravity = _gravity;
        killY = _killY;
    }

    private void Update()
    {
        velocity.y -= gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);

        if (transform.position.y < killY) Destroy(gameObject);
    }
}