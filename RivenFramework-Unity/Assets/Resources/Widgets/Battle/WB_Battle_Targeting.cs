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
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;

    public class WB_Battle_Targeting : MonoBehaviour
    {
        #region====================================( Variables )======================================================//
        #region----------------( Inspector )--------------------------------------------------------------------------//
        [SerializeField] private RectTransform reticle;
        [SerializeField] private Camera battleCamera;
        [Tooltip("Where the targeting retical floats relative to the pawn's position")]
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private bool enableWrapping;
        [SerializeField] private float inputThreshold = 0.5f;
        #endregion

        #region----------------( Reference )--------------------------------------------------------------------------//
        private GI_BattleManager battleManager;
        private Canvas rootCanvas;
        [SerializeField] private LB_Battle battleLogic;
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private InputActions.Menu2DActions inputActions;
        private bool isTargeting;
        private int startFrame;
        private TargetSide side;
        private int index;
        private Vector2Int heldDirection;
        private Action<Pawn> onConfirm;
        private Action onCancel;
        private Pawn highlighted;
        #endregion
        #endregion

        #region====================================( Functions )======================================================//
        #region----------------( Inherited )--------------------------------------------------------------------------//
        private void Start()
        {
            inputActions = new InputActions().Menu2D;
            inputActions.Enable();
            rootCanvas = reticle.GetComponentInParent<Canvas>().rootCanvas;
            reticle.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            inputActions.Disable();
        }

        private void Update()
        {
            if (!isTargeting || Time.frameCount == startFrame) return;

            var pressed = ReadPressedDirection();
            if (pressed.y != 0) StepTarget(pressed.y > 0 ? -1 : 1);
            if (pressed.x < 0) SwitchSide(TargetSide.Party);
            if (pressed.x > 0) SwitchSide(TargetSide.Enemies);

            if (inputActions.Interact.WasPressedThisFrame()) Confirm();
            else if (inputActions.Action.WasPressedThisFrame()) Cancel();
            else MoveReticle();
        }
        #endregion

        #region----------------( External )---------------------------------------------------------------------------//
        public void BeginTargeting(TargetDefault _default, Action<Pawn> _onConfirm, Action _onCancel)
        {
            battleManager ??= GameInstance.Get<GI_BattleManager>();

            switch (_default)
            {
                case TargetDefault.Self:
                    side = TargetSide.Party;
                    index = Mathf.Max(0, battleManager.activeMemberIndex);
                    break;
                case TargetDefault.Party:
                    side = TargetSide.Party;
                    index = 0;
                    break;
                default:
                    side = TargetSide.Enemies;
                    index = 0;
                    break;
            }

            onConfirm = _onConfirm;
            onCancel = _onCancel;
            startFrame = Time.frameCount;
            ReadPressedDirection();
            isTargeting = true;
            reticle.gameObject.SetActive(true);
            MoveReticle();
        }
        #endregion

        #region----------------( Internal )---------------------------------------------------------------------------//
        private IReadOnlyList<Pawn> CurrentList()
        {
            return side == TargetSide.Party ? battleManager.PartyPawns : battleManager.EnemyPawns;
        }

        private void StepTarget(int _step)
        {
            var count = CurrentList().Count;
            if (count == 0) return;
            index = enableWrapping ? (index + _step + count) % count : Mathf.Clamp(index + _step, 0, count - 1);
        }

        private void SwitchSide(TargetSide _newSide)
        {
            if (side == _newSide) return;
            side = _newSide;
            var count = CurrentList().Count;
            index = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
        }

        private void Confirm()
        {
            var list = CurrentList();
            if (list.Count == 0) return;
            var target = list[Mathf.Clamp(index, 0, list.Count - 1)];
            EndTargeting();
            onConfirm?.Invoke(target);
        }

        private void Cancel()
        {
            EndTargeting();
            onCancel?.Invoke();
        }
        
        private void SetHighlight(Pawn _pawn)
        {
            if (_pawn == highlighted) return;
            if (highlighted != null && highlighted.TryGetComponent(out TDPawn_BattleAnimator previous)) previous.SetTargeted(false);
            highlighted = _pawn;
            if (highlighted != null && highlighted.TryGetComponent(out TDPawn_BattleAnimator next)) next.SetTargeted(true);
        }
        
        private void EndTargeting()
        {
            isTargeting = false;
            reticle.gameObject.SetActive(false);
            SetHighlight(null);
        }

        private void MoveReticle()
        {
            var list = CurrentList();
            if (list.Count == 0) return;
            var pawn = list[Mathf.Clamp(index, 0, list.Count - 1)];
            SetHighlight(pawn);

            if (!battleCamera) battleCamera = FindObjectOfType<Camera>(false);
            if (!battleLogic) battleLogic = FindObjectOfType<LB_Battle>();

            var home = battleLogic ? battleLogic.HomePositionOf(pawn) : pawn.transform.position;
            var screenPoint = battleCamera.WorldToScreenPoint(home + worldOffset);
            var uiCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)reticle.parent, screenPoint, uiCamera, out var localPoint))
            {
                reticle.localPosition = new Vector3(localPoint.x, localPoint.y, 0f);
            }
        }

        private Vector2Int ReadPressedDirection()
        {
            var input = inputActions.Move.ReadValue<Vector2>();
            var current = new Vector2Int(ToStep(input.x), ToStep(input.y));
            var pressed = new Vector2Int(
                current.x != heldDirection.x ? current.x : 0,
                current.y != heldDirection.y ? current.y : 0);
            heldDirection = current;
            return pressed;
        }

        private int ToStep(float _axis)
        {
            return _axis > inputThreshold ? 1 : _axis < -inputThreshold ? -1 : 0;
        }

        #endregion
        #endregion
    }

    public enum TargetDefault
    {
        Self, 
        Party, 
        Enemies
    }

    public enum TargetSide
    {
        Party, 
        Enemies
    }