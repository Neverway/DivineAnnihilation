//==========================================( Neverway 2025 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
//====================================================================================================================//

using System;
using System.Collections;
using System.Collections.Generic;
using RivenFramework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Uses button inputs to navigate through selectable elements on a widget
/// </summary>
public class WidgetNavigator : MonoBehaviour
{
    #region========================================( Variables )======================================================//
    /*-----[ Inspector Variables ]------------------------------------------------------------------------------------*/
    [Tooltip("If enabled, this menu is currently able to be navigated using button inputs")]
    public bool activelyNavigating;
    [Tooltip("Which directional inputs to use to navigate the menu")]
    [SerializeField] private NavigationMode navigationMode;
    private enum NavigationMode { Vertical, Horizontal }
    [Tooltip("If enabled, stops pressing right from activating the menu item (for the inspect menu mainly)")]
    [SerializeField] private bool pressingRightDoesNotTryNavigate = true;
    [Tooltip("If enabled, reaching either end of the button list will wrap back around when navigating")]
    [SerializeField] private bool enableWrapping;
    [Tooltip("If enabled, all elements will appear unselected when this menu is not set as activelyNavigating")]
    [SerializeField] private bool hideIndicatorOnInactive;

    [SerializeField] private bool resetSelectedOnInactive;
    
    [SerializeField] private float initialInputDelayDuration = 0.2f;
    [Tooltip("How far a direction has to be pushed to register an input")]
    [SerializeField] private float inputThreshold = 0.5f;
    [Tooltip("How long an input can be held before it repeats")]
    [SerializeField] private float repeatDelay = 0.4f;
    [Tooltip("How long between repeats")]
    [SerializeField] private float repeatInterval = 0.12f;


    /*-----[ External Variables ]-------------------------------------------------------------------------------------*/
    [Tooltip("The current position in the menu")]
    public int currentIndex = 0;


    /*-----[ Internal Variables ]-------------------------------------------------------------------------------------*/
    private bool initialized;
    [Tooltip("If this is enabled, navigation inputs are disabled")]
    private bool initialInputDelay;
    private Vector2Int heldDirection;
    private float nextRepeatTime;


    /*-----[ Reference Variables ]------------------------------------------------------------------------------------*/
    public List<WidgetSelectable> selectableElements;
    public UnityEvent OnNavigatable, OnBack;
    private InputActions.Menu2DActions inputActions;


    #endregion


    #region=======================================( Functions )======================================================= //
    /*-----[ Mono Functions ]-----------------------------------------------------------------------------------------*/
    private void Start()
    {
        // Setup inputs
        inputActions = new InputActions().Menu2D;
        inputActions.Enable();
    }

    private void Update()
    {
        if (!initialized && activelyNavigating)
        {
            initialized = true;
            // Initialize the element states
            SetElementStates();
        }
        if (activelyNavigating)
        {
            GetIndexingInputs();
            //selectableElements[currentIndex].SetSelected(true); 
            //Debug.Log("This is the SpaceCat Lore"); // This line is required here to fix a bug caused by the hideIndicatorOnInactive statement below
        }
        /*
        else if (hideIndicatorOnInactive)
        {
            selectableElements[currentIndex].SetSelected(false);
        }*/
    }
    private void OnEnable()
    {
        //This just gives the widgetnavigator a change
        if (selectableElements.IsIndexInRange(currentIndex) && selectableElements[currentIndex] is WidgetSelectable_Animator)
            selectableElements[currentIndex].SetSelected(true);
    }


    /*-----[ Internal Functions ]-------------------------------------------------------------------------------------*/
    /// <summary>
    /// Update the appearances of the elements
    /// </summary>
    private void SetElementStates()
    {
        foreach (var selectable in selectableElements)
        {
            selectable.SetSelected(false);
        }
        if (selectableElements.Count == 0) return;
        selectableElements[currentIndex].SetSelected(true);
    }

    /// <summary>
    /// Get the button inputs for navigating through the index
    /// </summary>
    private void GetIndexingInputs()
    {
        Vector2Int moveDirection = ReadMoveDirection(out Vector2Int pressedDirection);
        if (initialInputDelay) return;
        switch (navigationMode)
        {
            case NavigationMode.Vertical:
                MoveIndexSelection(moveDirection.y > 0, -1);
                MoveIndexSelection(moveDirection.y < 0, 1);
                if (moveDirection.x < 0) AdjacentNavigation(true);
                if (moveDirection.x > 0) AdjacentNavigation(false);
                break;
            case NavigationMode.Horizontal:
                MoveIndexSelection(moveDirection.x < 0, -1);
                MoveIndexSelection(moveDirection.x > 0, 1);
                if (moveDirection.y > 0) AdjacentNavigation(true);
                if (moveDirection.y < 0) AdjacentNavigation(false);
                break;
        }

        if (inputActions.Interact.WasPressedThisFrame() || (!pressingRightDoesNotTryNavigate && pressedDirection.x > 0))
        {
            if (selectableElements.Count != 0) selectableElements[currentIndex].Interact();
        }
 
        if (inputActions.Action.WasPressedThisFrame() || (!pressingRightDoesNotTryNavigate && pressedDirection.x < 0))
        {
            OnBack.Invoke();
        }
    }    
    
    
    private Vector2Int ReadMoveDirection(out Vector2Int pressedDirection)
    {
        Vector2 input = inputActions.Move.ReadValue<Vector2>();
        Vector2Int currentDirection = new Vector2Int(ToStep(input.x), ToStep(input.y));
 
        pressedDirection = new Vector2Int(
            currentDirection.x != heldDirection.x ? currentDirection.x : 0,
            currentDirection.y != heldDirection.y ? currentDirection.y : 0);
 
        if (currentDirection != heldDirection)
        {
            heldDirection = currentDirection;
            nextRepeatTime = Time.unscaledTime + repeatDelay;
            return pressedDirection;
        }
 
        if (currentDirection != Vector2Int.zero && Time.unscaledTime >= nextRepeatTime)
        {
            nextRepeatTime = Time.unscaledTime + repeatInterval;
            return currentDirection;
        }
 
        return Vector2Int.zero;
    }
 
    private int ToStep(float axisValue)
    {
        if (axisValue > inputThreshold) return 1;
        if (axisValue < -inputThreshold) return -1;
        return 0;
    }
    
    private void MoveIndexSelection(bool check, int incrementIndex)
    {
        if (check)
        {
            if (selectableElements.Count == 0) return;
            
            // Help me Errynei!
            bool moveForwards = incrementIndex > 0;
            for (int i = 0; i < Mathf.Abs(incrementIndex); i++)
            {
                MoveIndexSelection(moveForwards);
            }
            // (Thank you Errynei :3)
        }
    }   
    
    private void MoveIndexSelection(bool moveForwards)
    {
        int oldIndex = currentIndex;
        // How many indexes to shift
        int incrementIndex = moveForwards ? 1 : -1;
        
        // Shift to target index
        if (enableWrapping)
        {
            currentIndex += incrementIndex;
            if (currentIndex < 0) currentIndex = selectableElements.Count-1;
            if (currentIndex >= selectableElements.Count) currentIndex = 0;
        }
        else
        {
            currentIndex += incrementIndex;
            currentIndex = Mathf.Clamp(currentIndex, 0, selectableElements.Count-1);
        }
        
        // Update the selectable elements
        SetElementStates();

        if (selectableElements[currentIndex].disableInteraction && currentIndex != oldIndex)
        {
            MoveIndexSelection(moveForwards);
        }
    }

    private void AdjacentNavigation(bool _isNegative)
    {
        selectableElements[currentIndex].NavigateAdjacent(_isNegative);
    }

    private IEnumerator StartInitialInputDelay()
    {
        initialInputDelay = true;
        yield return new WaitForSeconds(initialInputDelayDuration);
        initialInputDelay = false;
    }

    /*-----[ External Functions ]-------------------------------------------------------------------------------------*/
    public void SetIsNavigating(bool _isNavigating)
    {
        //print($"Navigation set to {_isNavigating} on {gameObject.name}");
        activelyNavigating = _isNavigating;
        if (_isNavigating)
        {
            GameInstance.SendCoroutine(StartInitialInputDelay());
            OnNavigatable.Invoke();
            if (hideIndicatorOnInactive && selectableElements.Count != 0)
            {
                selectableElements[currentIndex].SetSelected(true);
            }
        }
        else
        {
            if (hideIndicatorOnInactive && selectableElements.Count != 0)
            {
                selectableElements[currentIndex].SetSelected(false);
            }

            if (resetSelectedOnInactive)
            {
                ResetSelectedIndex();
            }
        }
    }

    public void ResetSelectedIndex()
    {
        currentIndex = 0;
        if (selectableElements.Count != 0)
        {
            SetElementStates();
        }
    }


    #endregion
}
