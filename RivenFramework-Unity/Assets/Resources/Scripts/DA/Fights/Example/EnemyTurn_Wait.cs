using System.Collections;
using UnityEngine;

public class EnemyTurn_Wait : EnemyTurn
{
    [SerializeField] private float duration = 5f;

    protected override void OnBegin()
    {
        StartCoroutine(Wait());
    }

    private IEnumerator Wait()
    {
        yield return new WaitForSeconds(duration);
        Finish();
    }
}