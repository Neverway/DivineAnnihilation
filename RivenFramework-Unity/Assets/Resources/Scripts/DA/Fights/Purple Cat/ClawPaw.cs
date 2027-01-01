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

using DG.Tweening;
using UnityEngine;

public class ClawPaw : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite raisedSprite;
    [SerializeField] private Sprite clawsSprite;
    [SerializeField] private GameObject damageObject;
    [SerializeField] private float shakeStrength = 0.06f;

    private void Awake()
    {
        if (spriteRenderer && raisedSprite) spriteRenderer.sprite = raisedSprite;
        if (damageObject) damageObject.SetActive(false);
    }

    public void Appear(float _duration)
    {
        var scale = transform.localScale;
        transform.localScale = Vector3.zero;
        transform.DOScale(scale, _duration / EnemyTurn.speed).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    public void Shake(float _duration)
    {
        if (!spriteRenderer) return;
        spriteRenderer.transform.DOShakePosition(_duration / EnemyTurn.speed, new Vector3(shakeStrength, 0f, 0f), 30, 90f, false, true).SetLink(gameObject);
    }

    public void Extend()
    {
        if (spriteRenderer && clawsSprite) spriteRenderer.sprite = clawsSprite;
        if (damageObject) damageObject.SetActive(true);
    }

    public void Swipe(Vector3 _to, float _duration)
    {
        transform.DOMove(_to, _duration / EnemyTurn.speed).SetEase(Ease.InQuad).SetLink(gameObject).OnComplete(() => Destroy(gameObject));
    }
}