using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class StrifeBanner : MonoBehaviour
{
    [SerializeField] private Image strifeImage;
    [SerializeField] private float slamTime = 0.25f;
    [SerializeField] private float slamStrength = 25f;
    [SerializeField] private float holdTime = 1f;
    [SerializeField] private float exitTime = 0.2f;
    public AudioSource slamSource;

    private Sequence sequence;
    private Vector3 baseScale;
    private Vector2 basePosition;

    private void Awake()
    {
        baseScale = strifeImage.rectTransform.localScale;
        basePosition = strifeImage.rectTransform.anchoredPosition;
        strifeImage.enabled = false;
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        yield return new WaitForSeconds(0.1f);
        Play();
    }


    public void Play(Action onComplete = null)
    {
        RectTransform rect = strifeImage.rectTransform;

        // Reset, in case it's already playing
        sequence?.Kill();
        rect.anchoredPosition = basePosition;
        rect.localScale = baseScale * 3f;

        Color color = strifeImage.color;
        color.a = 0f;
        strifeImage.color = color;
        strifeImage.enabled = true;

        sequence = DOTween.Sequence()
            // Slam in
            .Append(rect.DOScale(baseScale, slamTime).SetEase(Ease.InCubic))
            .Join(strifeImage.DOFade(1f, slamTime * 0.5f))
            // Impact shake
            .Append(rect.DOShakeAnchorPos(0.2f, slamStrength, 30))
            .AppendCallback(() => slamSource.Play())
            // Hold
            .AppendInterval(holdTime)
            // Blow up and vanish
            .Append(rect.DOScale(baseScale * 1.5f, exitTime).SetEase(Ease.InQuad))
            .Join(strifeImage.DOFade(0f, exitTime))
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                strifeImage.enabled = false;
                onComplete?.Invoke();
            });
    }
}