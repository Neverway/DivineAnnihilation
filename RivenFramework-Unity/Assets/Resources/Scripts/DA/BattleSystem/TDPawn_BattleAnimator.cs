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

using System.Collections;
using DG.Tweening;
using RivenFramework;
using UnityEngine;

[RequireComponent(typeof(Pawn))]
    public class TDPawn_BattleAnimator : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [SerializeField] private bool spriteFacesRight = true;
        [SerializeField] private float fallbackOneShotDuration = 0.4f;
        [Header("Targeting")]
        [SerializeField] private float targetBlinkDuration = 0.6f;
        [Range(0f, 1f)] [SerializeField] private float targetBlinkStrength = 0.8f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        private Pawn pawn;
        private Coroutine oneShot;
        [Header("Sounds")]
        public AudioClip hurt, heal, down;

        public AudioSource fxplayer;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private BattlePose pose = BattlePose.Stance;
        private string currentLoop;
        private bool downed;
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private MaterialPropertyBlock flashBlock;
        private Tween targetedTween;
        private static readonly int IdleXId = Animator.StringToHash("IdleX");
        private static readonly int IdleYId = Animator.StringToHash("IdleY");
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        
        private void Awake()
        {
            pawn = GetComponent<Pawn>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!spriteRenderer) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            pawn.OnPawnHurt += HandleHurt;
            pawn.OnPawnDeath += HandleDeath;
            pawn.OnPawnHeal += HandleHeal;
        }

        private void OnDisable()
        {
            pawn.OnPawnHurt -= HandleHurt;
            pawn.OnPawnDeath -= HandleDeath;
            pawn.OnPawnHeal -= HandleHeal;
            targetedTween?.Kill();
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void SetPose(BattlePose _pose)
        {
            pose = _pose;
            if (!downed && oneShot == null) PlayLoop(false);
        }

        public void PlayOneShot(string _state)
        {
            if (downed || !HasState(_state)) return;
            if (oneShot != null) StopCoroutine(oneShot);
            oneShot = StartCoroutine(OneShot(_state));
        }

        public void SetFacing(float _direction)
        {
            if (!animator) return;
            animator.SetFloat(IdleXId, _direction > 0f ? 1f : -1f);
            animator.SetFloat(IdleYId, 0f);
        }
        
        public SpriteRenderer Sprite => spriteRenderer;
        
        public void SetFacingDirection(Vector2 _direction)
        {
            if (!animator) return;
            animator.SetFloat(IdleXId, _direction.x);
            animator.SetFloat(IdleYId, _direction.y);
        }
        
        public void SetTargeted(bool _targeted)
        {
            targetedTween?.Kill();
            SetFlash(0f);
            if (!_targeted || !spriteRenderer) return;

            var amount = 0f;
            targetedTween = DOTween
                .To(() => amount, value => { amount = value; SetFlash(value); }, targetBlinkStrength, targetBlinkDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        

        private IEnumerator OneShot(string _state)
        {
            animator.Play(_state, 0, 0f);
            currentLoop = null;
            yield return null;
            var length = animator.GetCurrentAnimatorStateInfo(0).length;
            yield return new WaitForSeconds(length > 0f ? length : fallbackOneShotDuration);
            oneShot = null;
            PlayLoop(true);
        }

        private void PlayLoop(bool _force)
        {
            var state = downed ? "Down" : StateFor(pose);
            if (!_force && state == currentLoop) return;
            currentLoop = state;
            if (HasState(state)) animator.Play(state, 0, 0f);
        }

        private static string StateFor(BattlePose _pose)
        {
            switch (_pose)
            {
                case BattlePose.Think: return "Think";
                case BattlePose.Attack: return "BattleActionAttack";
                case BattlePose.Defend: return "Defend";
                case BattlePose.Item: return "BattleActionItem";
                default: return "Idle";
            }
        }

        private bool HasState(string _state)
        {
            return animator && animator.HasState(0, Animator.StringToHash(_state));
        }

        private void HandleHurt()
        {
            PlayOneShot("Hurt");
            fxplayer.PlayOneShot(hurt);
        }

        private void HandleDeath()
        {
            downed = true;
            if (oneShot != null)
            {
                StopCoroutine(oneShot); oneShot = null;
            }
            PlayLoop(true);
            fxplayer.PlayOneShot(down);
        }

        private void HandleHeal()
        {
            fxplayer.PlayOneShot(heal);
            if (!downed || pawn.isDead) return;
            downed = false;
            PlayLoop(true);
        }

        private void SetFlash(float _amount)
        {
            if (!spriteRenderer) return;
            flashBlock ??= new MaterialPropertyBlock();
            spriteRenderer.GetPropertyBlock(flashBlock);
            flashBlock.SetFloat(FlashAmountId, _amount);
            spriteRenderer.SetPropertyBlock(flashBlock);
        }
        #endregion
        #endregion
    }

    public enum BattlePose { Stance, Think, Attack, Defend, Item }
