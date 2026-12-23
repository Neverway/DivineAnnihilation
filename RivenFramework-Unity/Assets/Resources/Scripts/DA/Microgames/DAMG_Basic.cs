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

    public class DAMG_Basic : MicroGame
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [Header("Target Bar")]
        public float targetBarSpeed;
        public int bounceTimes = 1;
        public StartSide startSide = StartSide.Random;
        
        [Header("Slice Angle")]
        public float sliceAngleSpinRate = 360f;
        public bool randomizeStartAngle = true;
        
        [Header("Scoring")]
        [Range(0f, 1f)] public float centerPerfectZone = 0.05f;
        public float anglePerfectZone = 10f;
        [Range(0f, 1f)] public float minAngleMultiplier = 0.5f;
        public bool logScores;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        [Header("References")]
        [Tooltip("This just represents the power of the attack, the closer the target bar is to its center the better the attack success is")]
        public SpriteRenderer backgroundBar;
        [Tooltip("This bar starts at one of the two start points and slides across the background bar and bounces " +
                 "when it hits the other start point, when it returns back and no attack has been made, the attack missed")]
        public SpriteRenderer targetBar;
        [Tooltip("This bar is parented to the target bar and spins around in a circle like a windmill, when its lined up with the target bar the attack slice angle is perfect" +
                 "The spin rate of this bar must spin fast enough that one of the two times the target bar crosses the center of the background bar it needs to be at the perfect angle")]
        public SpriteRenderer sliceAngleBar;

        public Transform leftStart, rightStart;
        [Tooltip("When the attack is performed, this fx object is enabled and plays a little slash fx over the target")]
        public GameObject attackFX;
        public Vector3 attackFXOffset;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private Vector3 legStart;
        private Vector3 legEnd;
        private float legLength;
        private float legProgress;
        private int legsRemaining;
        private float sliceAngle;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        protected override void OnBegin()
        {
            if (attackFX) attackFX.SetActive(false);

            var fromLeft = startSide == StartSide.Left || (startSide == StartSide.Random && Random.value < 0.5f);
            legStart = fromLeft ? leftStart.position : rightStart.position;
            legEnd = fromLeft ? rightStart.position : leftStart.position;
            legLength = Vector3.Distance(legStart, legEnd);
            legProgress = 0f;
            legsRemaining = Mathf.Max(0, bounceTimes) + 1;

            sliceAngle = randomizeStartAngle ? Random.Range(0f, 180f) : 0f;
            ApplyVisuals();

            if (legLength < 0.001f)
            {
                Finish(0f);
            }
        }

        private void Update()
        {
            if (context == null || isFinished) return;

            sliceAngle = Mathf.Repeat(sliceAngle + sliceAngleSpinRate * Time.deltaTime, 360f);
            AdvanceTargetBar();
            ApplyVisuals();

            if (!isFinished && input.Interact.WasPressedThisFrame()) Strike();
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private void AdvanceTargetBar()
        {
            legProgress += targetBarSpeed * Time.deltaTime / legLength;

            while (legProgress >= 1f)
            {
                legsRemaining--;
                if (legsRemaining <= 0)
                {
                    legProgress = 1f;
                    ApplyVisuals();
                    Finish(0f);
                    return;
                }

                legProgress -= 1f;
                (legStart, legEnd) = (legEnd, legStart);
            }
        }

        private void Strike()
        {
            var positionScore = GetPositionScore();
            var angleScore = GetAngleScore();
            var score = positionScore * Mathf.Lerp(minAngleMultiplier, 1f, angleScore);

            if (logScores) Debug.Log($"DAMG_Basic: position {positionScore:0.00}, angle {angleScore:0.00}, final {score:0.00}");

            PlayAttackFX();
            Finish(score);
        }

        private float GetPositionScore()
        {
            var center = (leftStart.position + rightStart.position) * 0.5f;
            var halfSpan = Vector3.Distance(leftStart.position, rightStart.position) * 0.5f;
            var offset = Vector3.Distance(targetBar.transform.position, center);

            var perfectDistance = halfSpan * centerPerfectZone;
            if (offset <= perfectDistance) return 1f;
            return Mathf.Clamp01(1f - (offset - perfectDistance) / Mathf.Max(0.0001f, halfSpan - perfectDistance));
        }

        private float GetAngleScore()
        {
            var wrapped = Mathf.Repeat(sliceAngle, 180f);
            var error = Mathf.Min(wrapped, 180f - wrapped);

            if (error <= anglePerfectZone) return 1f;
            return Mathf.Clamp01(1f - (error - anglePerfectZone) / Mathf.Max(0.0001f, 90f - anglePerfectZone));
        }

        private void PlayAttackFX()
        {
            if (!attackFX) return;

            if (context.targetView)
            {
                var position = context.targetView.TryGetComponent(out SpriteRenderer sprite) ? sprite.bounds.center : context.targetView.position;
                attackFX.transform.position = position + attackFXOffset;
            }

            attackFX.SetActive(true);
        }

        private void ApplyVisuals()
        {
            if (targetBar) targetBar.transform.position = Vector3.Lerp(legStart, legEnd, Mathf.Clamp01(legProgress));
            if (sliceAngleBar) sliceAngleBar.transform.localRotation = Quaternion.Euler(0f, 0f, sliceAngle);
        }
        #endregion
        #endregion
    }

    public enum StartSide
    {
        Random,
        Left,
        Right
    }
