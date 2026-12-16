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
using UnityEngine.UI;

public class FXPixelEcho : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Echo Rings")]
        [SerializeField] private Color echoColor = new Color32(47, 123, 224, 255);
        [SerializeField] private float pixelSize = 3f;
        [SerializeField] private int ringCount = 2;
        [SerializeField, Min(1)] private int sidewaysTravelPixels = 8;
        [SerializeField, Min(0)] private int upDownTravelPixels = 2;
        [SerializeField, Range(0f, 1f)] private float startingOpacity = 0.8f;
        [SerializeField] private float ringLifetime = 1.4f;
        [SerializeField] private bool snapToPixelGrid = false;
        [SerializeField] private bool prewarm = false;
        
        [Header("Selection Punch")]
        [SerializeField] private float punchStrength = 0.12f;
        [SerializeField] private float punchDuration = 0.25f;
        [SerializeField] private int punchVibrato = 8;
        [SerializeField] private float punchElasticity = 0.5f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private RectTransform[] rings;
        private Image[][] ringEdges;
        private Tween loopTween;
        private Tween punchTween;
        
        private const float LoopStart = 0f;
        private const float LoopEnd = 1f;
        private const int InfiniteLoops = -1;
        private const int FirstStep = 1;
 
        private const float Half = 0.5f;
        private const int HorizontalEdgeCount = 2;
        
        private static readonly Vector2 TopPivot = new Vector2(Half, 1f);
        private static readonly Vector2 BottomPivot = new Vector2(Half, 0f);
        private static readonly Vector2 LeftPivot = new Vector2(0f, Half);
        private static readonly Vector2 RightPivot = new Vector2(1f, Half);
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        private void OnDisable()
        {
            Stop();
        }

        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void Select()
        {
            Stop();
            if (rings == null) BuildRings();
 
            punchTween = transform.DOPunchScale(Vector3.one * punchStrength, punchDuration, punchVibrato, punchElasticity).SetUpdate(true).SetLink(gameObject);
 
            float loopProgress = LoopStart;
            loopTween = DOTween.To(() => loopProgress, newProgress => { loopProgress = newProgress; DrawRings(newProgress); }, LoopEnd, ringLifetime)
                .SetEase(Ease.Linear)
                .SetLoops(InfiniteLoops, LoopType.Restart)
                .SetUpdate(true)
                .SetLink(gameObject);
            if (prewarm) DrawRings(LoopStart);
        }
 
        public void Stop()
        {
            loopTween?.Kill();
            punchTween?.Kill(true);
            loopTween = null;
            punchTween = null;
 
            if (rings == null) return;
 
            foreach (RectTransform ring in rings)
            {
                if (ring) ring.gameObject.SetActive(false);
            }
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void DrawRings(float loopProgress)
        {
            for (int ringIndex = 0; ringIndex < rings.Length; ringIndex++)
            {
                float ringProgress = loopProgress - (float)ringIndex / rings.Length;
     
                bool isWaiting = !prewarm && ringProgress < LoopStart && loopTween.CompletedLoops() == 0;
                rings[ringIndex].gameObject.SetActive(!isWaiting);
                if (isWaiting) continue;
     
                ringProgress = Mathf.Repeat(ringProgress, LoopEnd);
     
                float travelled = ringProgress * sidewaysTravelPixels;
                if (snapToPixelGrid) travelled = Mathf.Floor(travelled);

                // Start one pixel out so a new ring doesn't flash over the button border
                float currentStep = FirstStep + travelled;

                MoveRing(rings[ringIndex], currentStep);
                FadeRing(ringEdges[ringIndex], currentStep);
            }
        }
     
        private void MoveRing(RectTransform ring, float currentStep)
        {
            float upDownRatio = (float)upDownTravelPixels / sidewaysTravelPixels;

            float sidewaysOffset = currentStep * pixelSize;
            float upDownStep = currentStep * upDownRatio;
            if (snapToPixelGrid) upDownStep = Mathf.Round(upDownStep);

            float upDownOffset = upDownStep * pixelSize;

            ring.offsetMin = new Vector2(-sidewaysOffset, -upDownOffset);
            ring.offsetMax = new Vector2(sidewaysOffset, upDownOffset);
        }

        private void FadeRing(Image[] edges, float currentStep)
        {
            // Fades in time with the movement
            float fadeAmount = (currentStep - FirstStep) / sidewaysTravelPixels;

            Color fadedColor = echoColor;
            fadedColor.a *= startingOpacity * (1f - fadeAmount);

            foreach (Image edge in edges)
            {
                edge.color = fadedColor;
            }
        }

        private void BuildRings()
        {
            rings = new RectTransform[ringCount];
            ringEdges = new Image[ringCount][];
     
            Vector2 horizontalSize = new Vector2(0f, pixelSize);
     
            // Side edges are shortened so they don't overlap the top and bottom
            Vector2 verticalSize = new Vector2(pixelSize, -HorizontalEdgeCount * pixelSize);
     
            for (int ringIndex = 0; ringIndex < ringCount; ringIndex++)
            {
                GameObject ringObject = new GameObject("Echo " + ringIndex, typeof(RectTransform), typeof(LayoutElement));
                ringObject.GetComponent<LayoutElement>().ignoreLayout = true;
     
                RectTransform ringTransform = (RectTransform)ringObject.transform;
                ringTransform.SetParent(transform, false);
                ringTransform.anchorMin = Vector2.zero;
                ringTransform.anchorMax = Vector2.one;
                rings[ringIndex] = ringTransform;
     
                ringEdges[ringIndex] = new[]
                {
                    CreateEdge(ringTransform, Vector2.up, Vector2.one, TopPivot, horizontalSize),
                    CreateEdge(ringTransform, Vector2.zero, Vector2.right, BottomPivot, horizontalSize),
                    CreateEdge(ringTransform, Vector2.zero, Vector2.up, LeftPivot, verticalSize),
                    CreateEdge(ringTransform, Vector2.right, Vector2.one, RightPivot, verticalSize),
                };
     
                ringObject.SetActive(false);
            }
        }
     
        private static Image CreateEdge(RectTransform parent, Vector2 anchorMinimum, Vector2 anchorMaximum, Vector2 pivot, Vector2 size)
        {
            GameObject edgeObject = new GameObject("Edge", typeof(RectTransform), typeof(Image));
     
            RectTransform edgeTransform = (RectTransform)edgeObject.transform;
            edgeTransform.SetParent(parent, false);
            edgeTransform.anchorMin = anchorMinimum;
            edgeTransform.anchorMax = anchorMaximum;
            edgeTransform.pivot = pivot;
            edgeTransform.anchoredPosition = Vector2.zero;
            edgeTransform.sizeDelta = size;
     
            Image edgeImage = edgeObject.GetComponent<Image>();
            edgeImage.raycastTarget = false;
            return edgeImage;
        }
        #endregion
        #endregion
    }