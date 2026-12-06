using Core;
using Core.Events;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XInput;
using static GameplayTest;

public class PlayerInputController : NetworkBehaviour
{
    public readonly SyncVar<int> SourcePlayerId = new(-1);
    [Space]
    private bool _hasInitialized;
    [SerializeField] private bool _lockInputUntilNextSync;
    //[SerializeField] private string _inputActionString; // just for debugging
    //[SerializeField] private bool _inputIsActive; // just for debugging
    //[SerializeField] private string _inputActionString; // just for debugging
    
    //private PlayerState _playerState;
    [SerializeField] private GameplayTest _gameplayTest;
    public PlayerInput PlayerInput => playerInput;

    [SerializeField] private CurrentDevice device;
    [SerializeField] private EntityPiece assignedPlayer;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private GameplayTest.GamePhase previousGamePhase = GamePhase.InitialTurnMenu;

    [SerializeField] private InputActionMap currActionMap;
    public enum CurrentDevice
    {
        Keyboard,
        Xbox,
        PS,
        Switch
    }
    [Header("Listen on GameState Channel")]
    public GameStateEventChannelSO _gameStateEvent;

    [Header("Broadcast on Event Channels")]

    public Vector2EventChannelSO m_FreeviewReticleMove;

    public VoidEventChannelSO m_ExitLevelUp;
    public VoidEventChannelSO m_ExitBlessingsTree;

    public VoidEventChannelSO m_HoldPlayerInfo;
    public VoidEventChannelSO m_ReleasePlayerInfo;


    public VoidEventChannelSO m_ReturnToMainMenu; // also listening

    [Header("Listen on Event Channels")]
    // Store-based Event Channels
    public PlayerEventChannelSO m_ConfirmBuildStore;
    //public VoidEventChannelSO m_CancelBuildStore;
    public PlayerEventChannelSO m_AskRestockStore;
    //public PlayerEventChannelSO m_TryRestockStore;
    public NodeEventChannelSO m_TryRelocateStore;

    public NodeEventChannelSO m_LandOnStorefront;
    public VoidEventChannelSO m_ExitStorefront;
    public ItemEventChannelSO m_ItemBought;

    public PlayerEventChannelSO m_FullInventory;
    [Space]
    public PlayerEventChannelSO m_WarpStarted;
    public PlayerEventChannelSO m_WarpOver;

    public NodeEventChannelSO m_LandOnVendor;
    public NodeEventChannelSO m_LandOnCoconutTree;

    public PlayerListEventChannelSO m_LandOnMultipleEntities;

    public VoidEventChannelSO m_EnteredCombatScene;
    public PlayerEventChannelSO m_InitiateCombatOnPassBy;

    public PlayerEventChannelSO m_EnterLevelUp;
    public PlayerEventChannelSO m_EnterStatAllocation;
    public PlayerEventChannelSO m_EnterBlessingsTree;

    //public EntityActionEventChannelSO m_BothActionsSelected;
    //public PlayerEventChannelSO m_SwapPhase;
    //public PlayerEventChannelSO m_CombatDiceRolled;

    public PlayerEventChannelSO m_PlayerWon;

    public override void OnStartClient()
    {
        base.OnStartClient();

        _gameplayTest = FindFirstObjectByType<GameplayTest>();

        if (!IsOwner)
        {
            Debug.Log($"{name} | This is not mine!");
            playerInput.enabled = false;
        }
        else
        {
            SourcePlayerId.OnChange += OnSourcePlayerIdChanged;

            //if (_gameplayTest == null) _gameplayTest = GameplayTest.Instance;

            Initialize();
        }
    }

    public override void OnStopClient()
    {
        base.OnStopClient();

        if (IsOwner)
        {
            SourcePlayerId.OnChange -= OnSourcePlayerIdChanged;
        }
    }

    private void OnSourcePlayerIdChanged(int prev, int next, bool asServer)
    {
        Debug.Log($"[Client] PIC assigned to source player ID = {next} (was {prev})");

    }
    private bool CanCurrentlyAct()
    {
        if (!IsOwner || _gameplayTest == null || _lockInputUntilNextSync) return false;
        else return true;
    }

    private void SendCommand(GameCommand cmd)
    {
        if (!CanCurrentlyAct()) return;

        //_lockInputUntilNextSync = true;
        cmd.SourcePlayerId = SourcePlayerId.Value;
        //cmd.PlayerSlotId = PlayerSlotId;

        _gameplayTest.RequestQueueCommandServerRpc(cmd);
    }

    public void Initialize()
    {
        //_playerState = ps;
        //_gameplayTest = gt;

        //var e = GetComponentInChildren<EventSystemEnabler>();
        //e.DisablePlayerCanvases();

        Debug.Log(playerInput.currentActionMap);
        currActionMap = playerInput.currentActionMap;

        playerInput.SwitchCurrentActionMap("UI"); // FUCK YOU
        playerInput.currentActionMap.Disable();
        playerInput.SwitchCurrentActionMap("Inactive");
        playerInput.currentActionMap.Enable();

        //_inputActionString = playerInput.currentActionMap.name;
        _hasInitialized = true;
        //AssignPlayerToController();
    }

    // temp delete for real builds
    //private void Update()
    //{
    //    _inputActionString = playerInput.currentActionMap.name;
    //    _inputIsActive = playerInput.isActiveAndEnabled;
    //}

    private void OnEnable()
    {
        _gameStateEvent.OnEventRaised += SwitchActionMapOnStateChange;
        //m_EnableFreeview.OnEventRaised += FreeviewEnabled;
        //m_DisableFreeview.OnEventRaised += FreeviewDisabled;

        //m_NextPlayerTurn.OnEventRaised += SetCurrentPlayer;

        m_ConfirmBuildStore.OnEventRaised += OnConfirmBuildStore;
        //m_CancelBuildStore.OnEventRaised += OnCancelBuildStore;

        m_AskRestockStore.OnEventRaised += OnAskRestockStore;
        //m_TryRestockStore.OnEventRaised += OnTryRestockStore;
        m_TryRelocateStore.OnEventRaised += OnTryRelocateStore;

        //m_BackRenovateStore.OnEventRaised += OnCancelRestockStore;
        //m_RestockStore.OnEventRaised += OnRestockStore;
        //m_FinishStockingStore.OnEventRaised += OnFinishStockingStore;

        m_LandOnStorefront.OnEventRaised += OnLandOnStorefront;
        m_ExitStorefront.OnEventRaised += OnExitStorefront;
        m_ItemBought.OnEventRaised += OnItemBought;

        m_WarpStarted.OnEventRaised += OnWarpStarted;
        m_WarpOver.OnEventRaised += OnWarpOver;

        m_LandOnVendor.OnEventRaised += OnLandOnVendor;
        m_LandOnCoconutTree.OnEventRaised += OnLandOnCoconutTree;

        m_LandOnMultipleEntities.OnEventRaised += OnLandOnMultipleEntities;

        m_EnteredCombatScene.OnEventRaised += OnEnteredCombatScene;
        m_InitiateCombatOnPassBy.OnEventRaised += OnInitiateCombatOnPassBy;

        //m_AssignPlayerToController.OnEventRaised += OnAssignPlayerToController;

        m_EnterLevelUp.OnEventRaised += OnEnterLevelUp;
        m_ExitLevelUp.OnEventRaised += OnExitLevelUp;

        //m_ExitInventory.OnEventRaised += OnExitInventory;
        m_FullInventory.OnEventRaised += OnFullInventory;

        //m_BothActionsSelected.OnEventRaised += OnBothActionsSelected;
        //m_SwapPhase.OnEventRaised += OnSwapPhase;
        
        m_PlayerWon.OnEventRaised += OnPlayerWon;
        m_ReturnToMainMenu.OnEventRaised += OnReturnToMainMenu;
    }

    private void OnDisable()
    {
        _gameStateEvent.OnEventRaised -= SwitchActionMapOnStateChange;

        //m_EnableFreeview.OnEventRaised -= FreeviewEnabled;
        //m_DisableFreeview.OnEventRaised -= FreeviewDisabled;

        //m_NextPlayerTurn.OnEventRaised -= SetCurrentPlayer;

        m_ConfirmBuildStore.OnEventRaised -= OnConfirmBuildStore;
        //m_CancelBuildStore.OnEventRaised -= OnCancelBuildStore;

        m_AskRestockStore.OnEventRaised -= OnAskRestockStore;
        //m_TryRestockStore.OnEventRaised -= OnTryRestockStore;
        m_TryRelocateStore.OnEventRaised -= OnTryRelocateStore;

        //m_BackRenovateStore.OnEventRaised -= OnCancelRestockStore;
        //m_RestockStore.OnEventRaised -= OnRestockStore;
        //m_FinishStockingStore.OnEventRaised -= OnFinishStockingStore;

        m_LandOnStorefront.OnEventRaised -= OnLandOnStorefront;
        m_ExitStorefront.OnEventRaised -= OnExitStorefront;
        m_ItemBought.OnEventRaised -= OnItemBought;

        m_WarpStarted.OnEventRaised -= OnWarpStarted;
        m_WarpOver.OnEventRaised -= OnWarpOver;

        m_LandOnVendor.OnEventRaised -= OnLandOnVendor;
        m_LandOnCoconutTree.OnEventRaised -= OnLandOnCoconutTree;

        m_LandOnMultipleEntities.OnEventRaised -= OnLandOnMultipleEntities;

        m_EnteredCombatScene.OnEventRaised -= OnEnteredCombatScene;
        m_InitiateCombatOnPassBy.OnEventRaised -= OnInitiateCombatOnPassBy;

        //m_AssignPlayerToController.OnEventRaised -= OnAssignPlayerToController;

        m_EnterLevelUp.OnEventRaised -= OnEnterLevelUp;
        m_ExitLevelUp.OnEventRaised -= OnExitLevelUp;

        //m_ExitInventory.OnEventRaised -= OnExitInventory;
        m_FullInventory.OnEventRaised -= OnFullInventory;

        //m_BothActionsSelected.OnEventRaised -= OnBothActionsSelected;
        //m_SwapPhase.OnEventRaised -= OnSwapPhase;

        m_PlayerWon.OnEventRaised -= OnPlayerWon;
        m_ReturnToMainMenu.OnEventRaised -= OnReturnToMainMenu;
    }

    private void SwitchActionMapOnStateChange(FrameGameState state)
    {
        if (!_hasInitialized || !IsOwner) return;
        //Debug.Log("guh");
        if (state.NewState.GamePhase is not GamePhase.CombatTime)
        {
            if (state.NewState.CurrPlayerId == SourcePlayerId.Value ||
                SourcePlayerId.Value == -1)
            {
                // Current Player
                //Debug.Log($"guh | {state.NewState.GamePhase}");
                SwitchActionMapRewrite(state.NewState.GamePhase);
            }
            else
            {
                SwitchActionMapRewrite(GamePhase.None);
            }
        }
        else
        {
            var playerIsCurrentlyFighting = false;

            foreach (var team in state.NewState.CurrentCombatInstance.Teams)
            {
                for (int j = 0; j < team.Fighters.Length; j++)
                {
                    if (team.Fighters[j].EntityId == SourcePlayerId.Value ||
                        SourcePlayerId.Value == -1)
                    {
                        //_inputControllers[i].SwitchActionMapCombat(_currentGameState.CurrentCombatInstance.Fighters[j].FighterPhase);
                        playerIsCurrentlyFighting = true;
                        SwitchActionMapCombat(team.Fighters[j].FighterPhase);
                        return;
                    }
                }

                if (playerIsCurrentlyFighting) break;
            }

            if (!playerIsCurrentlyFighting)
            {
                SwitchActionMapCombat(FighterPhase.None); // not in current fight
            }
        }
    }

    #region 'Inital Turn Menu' Action Map
    private void OnView()
    {
        //if (!CanCurrentlyAct()) return;
        Debug.Log($"Player [{playerInput.playerIndex}] | View pressed as message");
        //_gameplayTest.QueueCommand(new ITMCommand(ITMCommand.ITMAction.View));
        //SendCommand(new ITMCommand(SourcePlayerId.Value, ITMCommand.ITMAction.View));
        SendCommand(GameCommand.ITM_View());
    }

    private void OnRoll()
    {
        //var p = GameplayTest.instance.currentPlayer;
        Debug.Log($"Player [{playerInput.playerIndex}] | Roll pressed as message");
        previousGamePhase = GamePhase.InitialTurnMenu;

        //_gameplayTest.QueueCommand(new ITMCommand(ITMCommand.ITMAction.Roll));
        //SendCommand(new ITMCommand(SourcePlayerId.Value, ITMCommand.ITMAction.Roll));
        SendCommand(GameCommand.ITM_Move());

        //_gameplayTest.QueueCommand(new GameCommand(GameCommandType.InitialTurnMenuRollMoveDie));
        //SwitchActionMap(GamePhase.RollDice);
    }

    private void OnInv()
    {
        //if (!CanCurrentlyAct()) return;
        Debug.Log($"Player [{playerInput.playerIndex}] | pressed as message");

        //_gameplayTest.QueueCommand(new ITMCommand(ITMCommand.ITMAction.Inv));
        //SendCommand(new ITMCommand(SourcePlayerId.Value, ITMCommand.ITMAction.Inv));
        SendCommand(GameCommand.ITM_Inv());
    }

    private void OnBuild()
    {
        if (!CanCurrentlyAct()) return;
        Debug.Log($"Player [{playerInput.playerIndex}] | Build presed");

        //_gameplayTest.QueueCommand(new ITMCommand(ITMCommand.ITMAction.Build));
        //SendCommand(new ITMCommand(SourcePlayerId.Value, ITMCommand.ITMAction.Build));
        SendCommand(GameCommand.ITM_Build());
    }

    // This function is used in the following Action Maps (Moving, Freeview, UI)
    private void OnInfo(InputValue value)
    {
        var hold = value.isPressed;
        if (hold)
        {
            // Lift up scoreboard to show additional info
            m_HoldPlayerInfo.RaiseEvent();
        }
        else
        {
            // Bring scoreboard back down to normal
            m_ReleasePlayerInfo.RaiseEvent();
        }
    }
    #endregion

    # region 'UI' Action Map
    private void OnNavigate(InputValue value)
    {
        if (!CanCurrentlyAct()) return;
        Debug.Log($"Player ID: {playerInput.playerIndex} - PS ID: {SourcePlayerId.Value} | UI Action Map | Navigating... | {value.Get()}");
    }
    
    private void OnSubmit()
    {
        if (!CanCurrentlyAct()) return;
        Debug.Log($"Player ID: {playerInput.playerIndex} - PS ID: {SourcePlayerId.Value} | UI Action Map | Submiting...");
    }
    private void OnCancel()
    {
        if (!CanCurrentlyAct()) return;
        //_gameplayTest.QueueCommand(new UICancelCommand());
        //SendCommand(new UICancelCommand(SourcePlayerId.Value));
        SendCommand(GameCommand.UI_Cancel());

        // Not in a game session
        //if (GameplayTest.instance == null) return;

        //switch (GameplayTest.instance.phase)
        //{
        //    case GamePhase.StockStore:
        //        m_FinishStockingStore.RaiseEvent(GameplayTest.instance.currentPlayer);
        //        break;
        //    case GamePhase.Inventory:
        //        m_ExitInventory.RaiseEvent();
        //        break;
        //    case GamePhase.PreStockStore:
        //        m_BackRenovateStore.RaiseEvent();
        //        break;
        //    case GamePhase.BuildingStore:
        //        m_CancelBuildStore.RaiseEvent();
        //        break;
        //    case GamePhase.LevelUp:
        //        m_ExitLevelUp.RaiseEvent();
        //        break;
        //    case GamePhase.BlessingTree:
        //        m_ExitBlessingsTree.RaiseEvent();
        //        m_EnterStatAllocation.RaiseEvent(assignedPlayer);
        //        break;
        //}
        //SwitchActionMap(previousGamePhase);
    }

    #endregion

    #region 'Moving' Action Map
    private void OnMove(InputValue value)
    {
        if (!CanCurrentlyAct()) return;
        var direction = value.Get<Vector2>();
        //_gameplayTest.QueueCommand(new MovingCommand(PlayerSlotId, direction));
        //SendCommand(new MovingCommand(SourcePlayerId.Value, direction));
        SendCommand(GameCommand.Moving_Move(direction));

        //var gp = GameplayTest.instance;
        //var p = GameplayTest.instance.currentPlayer;

        //var x = value.Get<Vector2>().x;
        //var y = value.Get<Vector2>().y;

        //float angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;

        //Debug.Log($"MOVING | {value.Get<Vector2>()} | Angle: {angle}\'");
        //// Angles | 0 = Right, 90 = Up, 180 = Left, -90 = Down

        //if (angle <= 135 && angle >= 45)
        //{
        //    //Debug.Log("MOVE UP/NORTH");
        //    gp.wantedNode = p.occupiedNode.north;
        //}
        //else if (angle < 45 && angle > -45 && x != 0)
        //{
        //    //Debug.Log("MOVE RIGHT/EAST");
        //    gp.wantedNode = p.occupiedNode.east;
        //    p.playerSprite.flipX = true;
        //}
        //else if (angle <= -45 && angle >= -135)
        //{
        //    //Debug.Log("MOVE DOWN/SOUTH");
        //    gp.wantedNode = p.occupiedNode.south;
        //}
        //else if (angle < -135 || angle > 135)
        //{
        //    //Debug.Log("MOVE LEFT/WEST");
        //    gp.wantedNode = p.occupiedNode.west;
        //    p.playerSprite.flipX = false;
        //}

        //if(gp.wantedNode != null && !(gp.wantedNode == p.previousNode && p.traveledNodes.Count <= 1))
        //{
        //    GameplayTest.instance.phase = GamePhase.MoveAround;
        //    // prob replace this part w/ an event call
        //}
    }

    private void OnToggleFreeview()
    {
        if (!CanCurrentlyAct()) return;
        //previousGamePhase = GamePhase.PickDirection;
        //m_EnableFreeview.RaiseEvent();

        //_gameplayTest.QueueCommand(new ITMCommand(ITMCommand.ITMAction.Inv));
        //SendCommand(new ITMCommand(SourcePlayerId.Value, ITMCommand.ITMAction.View));
        SendCommand(GameCommand.ITM_View());
    }
    #endregion

    #region 'Freeview' Action Map
    private void OnFreeviewMove(InputValue value)
    {
        if (!CanCurrentlyAct()) return;
        var freeviewMoveInput = value.Get<Vector2>();
        m_FreeviewReticleMove.RaiseEvent(freeviewMoveInput);

        //var freeviewMoveInput = value.Get<Vector2>();
        //_gameplayTest.QueueCommand(new MovingCommand(freeviewMoveInput));
    }

    private void OnFreeviewExamine()
    {
        if (!CanCurrentlyAct()) return;
        //m_TryExamineTile.RaiseEvent(GameObject.Find("Freeview Reticle").transform.position); //change this code later
        //if (GameplayTest.instance.phase == GamePhase.RaycastTargetSelection)
        //{
        //    GameplayTest.instance.OnSelectRaycastTarget();
        //}

        SendCommand(GameCommand.Freeview_Examine());
        //_gameplayTest.QueueCommand(new FreeviewExamineCommand());
    }

    private void OnFreeviewExit()
    {
        if (!CanCurrentlyAct()) return;
        SendCommand(GameCommand.Freeview_Exit());
        //_gameplayTest.QueueCommand(new FreeviewExitCommand());
        //if (previousGamePhase == GamePhase.PreStockStore)
        //{
        //    m_BackRenovateStore.RaiseEvent();
        //}

        //m_DisableFreeview.RaiseEvent();
    }
    #endregion

    #region 'Confirmation' Action Map
    private void OnYes()
    {
        if (!CanCurrentlyAct()) return;
        //_gameplayTest.QueueCommand(new ConfirmationYesCommand());
        SendCommand(GameCommand.Confirmation_Yes());

        //switch (GameplayTest.instance.phase)
        //{
        //    case GamePhase.RollDice:
        //        m_DiceRolled.RaiseEvent(); // Player proceeds with rolling the dice to move
        //        //m_RollForMovement.RaiseEvent(33);
        //        //currentPlayer.movementTotal = currentPlayer.movementLeft = 33;
        //        SwitchActionMap(GamePhase.PickDirection);
        //        break;
        //    case GamePhase.InVendor:
        //        Debug.Log($"{assignedPlayer} buys from vendor");
        //        m_BuyFromVendor.RaiseEvent(assignedPlayer);
        //        //GameplayTest.instance.phase = GamePhase.EndTurn;
        //        GameplayTest.instance.phase = GamePhase.ConfirmContinue;
        //        break;
        //    case GamePhase.ConfirmContinue:
        //        Debug.Log("confirm to continued!");
        //        GameplayTest.instance.ConfirmContinue();
        //        break;
        //    case GamePhase.GameOver:
        //        Debug.Log("YES | Game Finished, go to results scene?");
        //        m_ReturnToMainMenu.RaiseEvent();
        //        break;
        //}
    }

    private void OnNo()
    {
        if (!CanCurrentlyAct()) return;
        SendCommand(GameCommand.Confirmation_No());

        //switch (GameplayTest.instance.phase)
        //{
        //    case GamePhase.RollDice:
        //        Debug.Log("undo confirm pressed");
        //        if(previousGamePhase == GamePhase.InitialTurnMenu)
        //        {
        //            m_DiceRollUndo.RaiseEvent(GameplayTest.instance.currentPlayer);
        //            SwitchActionMap(GamePhase.InitialTurnMenu);
        //        }
        //        break;
        //    case GamePhase.InVendor:
        //        Debug.Log($"{assignedPlayer} leaves the vendor");
        //        m_ExitVendor.RaiseEvent();
        //        GameplayTest.instance.phase = GamePhase.EndTurn;
        //        break;
        //    case GamePhase.ConfirmContinue:
        //        GameplayTest.instance.ConfirmContinue();
        //        break;
        //    case GamePhase.GameOver:
        //        Debug.Log("NO | Game Finished, go to results scene?");
        //        break;
        //}
    }

    private void OnChange()
    {
        if (!CanCurrentlyAct()) return;
        SendCommand(GameCommand.Confirmation_Change());
        //_gameplayTest.QueueCommand(new ConfirmationChangeCommand());

        //switch (GameplayTest.instance.phase)
        //{
        //    case GamePhase.RollDice:
        //        if (assignedPlayer.currentStatsModifier.canUseSpeedDie && assignedPlayer.health > 25)
        //        {
        //            // swap to the other die not being shown
        //            // temp
        //            if (GameplayTest.instance.usingSpeedDieToMove)
        //            {
        //                GameplayTest.instance.usingSpeedDieToMove = false;
        //                m_ChangeToMoveDie.RaiseEvent(0);
        //            }
        //            else
        //            {
        //                GameplayTest.instance.usingSpeedDieToMove = true;
        //                m_ChangeToMoveDie.RaiseEvent(1);
        //            }
        //        }
        //        break;
        //}
    }
    #endregion

    #region 'Combat' Action Map
    private void OnUpAction()
    {
        if (!CanCurrentlyAct()) return;
        //if()
        Debug.Log($"CONFIG[{playerInput.playerIndex}] ps.id = {SourcePlayerId.Value}| " + "P1 Up action pressed");
        //m_PlayerActionSelected.RaiseEvent(assignedPlayer, 1);
        TryRumbling(0.5f, .25f, .15f);
        SendCommand(GameCommand.CombatAction(0));
        //_gameplayTest.QueueCommand(new CombatActionCommand(PlayerSlotId, 0, _playerState.Id));
    }

    private void OnRightAction()
    {
        if (!CanCurrentlyAct()) return;
        Debug.Log($"CONFIG[{playerInput.playerIndex}] ps.id = {SourcePlayerId.Value}| " + "P1 Right action pressed");
        //m_PlayerActionSelected.RaiseEvent(assignedPlayer, 0);
        TryRumbling(0.5f, .25f, .15f);
        SendCommand(GameCommand.CombatAction(1));
        //_gameplayTest.QueueCommand(new CombatActionCommand(1, _playerState.Id));

    }

    private void OnDownAction()
    {
        if (!CanCurrentlyAct()) return;
        Debug.Log($"CONFIG[{playerInput.playerIndex}] ps.id = {SourcePlayerId.Value}| " + "P1 Down action pressed");
        //m_PlayerActionSelected.RaiseEvent(assignedPlayer, 2);
        TryRumbling(0.5f, .25f, .15f);
        SendCommand(GameCommand.CombatAction(2));
        //_gameplayTest.QueueCommand(new CombatActionCommand(2, _playerState.Id));

    }
    /*
    private void OnUpActionP2()
    {
        Debug.Log("CONFIG[" + playerInput.playerIndex + "] | " + "P2 Upppp action pressed");
        m_PlayerActionSelected.RaiseEvent(assignedPlayer, 1);
        //sendAction(false, 1); // Player  second element (melee)
    }

    private void OnRightActionP2()
    {
        Debug.Log("CONFIG[" + playerInput.playerIndex + "] | " + "P2 Righto action pressed");
        m_PlayerActionSelected.RaiseEvent(assignedPlayer, 0);
        //sendAction(false, 0); // Player 2 first element (gun)
    }

    private void OnDownActionP2()
    {
        Debug.Log("CONFIG[" + playerInput.playerIndex + "] | " + "P2 Downo action pressed");
        m_PlayerActionSelected.RaiseEvent(assignedPlayer, 2);
        //sendAction(false, 2); // Player 2 first element (magic)
    }
    */
    #endregion

    #region 'Combat Roll' Action Map
    private void OnCombatRoll()
    {
        if (!CanCurrentlyAct()) return;
        Debug.Log("CONFIG[" + playerInput.playerIndex + "] | " + " Combat Roll Pressed!");
        //m_CombatDiceRolled.RaiseEvent(assignedPlayer);
        //playerInput.currentActionMap.Disable();
        TryRumbling(0.5f, .25f, .15f);

        SendCommand(GameCommand.CombatRoll());
        //_gameplayTest.QueueCommand(new CombatRollCommand(PlayerSlotId));
    }

    #endregion
    #region 'Inactive' Action Map
    private void OnQuack()
    {
        Debug.Log($"Inactive | Player [{SourcePlayerId.Value}] quacked!");
    }
    #endregion

    #region 'Standby' Action Map
    private void OnSkip()
    {
        Debug.Log($"Standby | Player [{SourcePlayerId.Value}] wants to skip!!");
    }
    #endregion
    public void SwitchActionMap(GameplayTest.GamePhase phase)
    {
        if (!playerInput.inputIsActive) return;

        m_ReleasePlayerInfo.RaiseEvent(); //temporary fix for holding down

        playerInput.currentActionMap.Disable();
        GameplayTest.Instance.phase = phase;
        switch (phase)
        {
            // Pick choices
            case GamePhase.InitialTurnMenu:
                playerInput.SwitchCurrentActionMap("Initial Turn Menu");
                break;

            case GamePhase.RaycastTargetSelection:
                playerInput.SwitchCurrentActionMap("Freeview");
                break;

            case GamePhase.Freeview:
                playerInput.SwitchCurrentActionMap("Freeview");
                break;

            case GamePhase.Inventory:
                playerInput.SwitchCurrentActionMap("UI");
                break;

            case GamePhase.DiscardItem:
                playerInput.SwitchCurrentActionMap("UI");
                break;

            // Roll Phase 
            case GamePhase.RollDice:
                playerInput.SwitchCurrentActionMap("Confirmation");
                break;

            // Pick Direction to Go Phase
            case GamePhase.PickDirection:
                playerInput.SwitchCurrentActionMap("Moving");
                break;

            case GamePhase.BuildingStore:
                playerInput.SwitchCurrentActionMap("UI");
                break;

            case GamePhase.InStore:
                playerInput.SwitchCurrentActionMap("UI");
                break;

            case GamePhase.RenovateTime:
                playerInput.SwitchCurrentActionMap("UI");
                break;

            case GamePhase.StockingStore:
                playerInput.SwitchCurrentActionMap("UI");
                break;

            case GamePhase.InVendor:
                playerInput.SwitchCurrentActionMap("Confirmation");
                break;

            case GamePhase.EndTurn:
               playerInput.SwitchCurrentActionMap("Combat");
               break;

            case GamePhase.LevelUp:
                //LevelUp(currentPlayer);
                playerInput.SwitchCurrentActionMap("UI");
                break;
            case GamePhase.BlessingTree:
                //LevelUp(currentPlayer);
                playerInput.SwitchCurrentActionMap("UI");
                break;
            // Confirmation Phase
            case GamePhase.ConfirmContinue:
                playerInput.SwitchCurrentActionMap("Confirmation");
                break;

            case GamePhase.CombatSelector:
                playerInput.SwitchCurrentActionMap("UI");
                break;

            case GamePhase.CombatTime:
                playerInput.SwitchCurrentActionMap("Combat");
                break;

            case GamePhase.GameOver:
                playerInput.SwitchCurrentActionMap("Confirmation");
                break;
        }

        playerInput.currentActionMap.Enable();
        currActionMap = playerInput.currentActionMap;
        Debug.Log($"Player [{playerInput.playerIndex}] | {playerInput.currentActionMap}");
        Debug.Log($"currActionMap | {currActionMap}");
    }
    
    public void SwitchActionMapRewrite(GamePhase phase)
    {
        //Debug.Log($"{playerInput.currentActionMap.name}");
        var desiredActionMapName = phase switch
        {
            // Pick choices
            GamePhase.None => "Inactive",
            GamePhase.InitialTurnMenu => "Initial Turn Menu",
            GamePhase.RaycastTargetSelection => ("Freeview"),
            GamePhase.Freeview => ("Freeview"),
            GamePhase.Inventory => ("UI"),
            GamePhase.DiscardItem => ("UI"),
            // Roll Phase 
            GamePhase.RollDice => ("Confirmation"),
            // Pick Direction to Go Phase
            GamePhase.PickDirection => ("Moving"),
            GamePhase.BuildingStore => ("UI"),
            GamePhase.InStore => ("UI"),
            GamePhase.RenovateTime => ("UI"),
            GamePhase.StockingStore => ("UI"),
            GamePhase.InVendor => ("Confirmation"),
            GamePhase.EndTurn => ("Combat"),
            GamePhase.LevelUp =>
                //LevelUp(currentPlayer);
                ("UI"),
            GamePhase.BlessingTree =>
                //LevelUp(currentPlayer);
                ("UI"),
            // Confirmation Phase
            GamePhase.ConfirmContinue => ("Confirmation"),
            GamePhase.CombatSelector => ("UI"),
            GamePhase.CombatTime => ("Combat"),
            GamePhase.GameOver => ("Confirmation"),
            GamePhase.IncidentHappening => ("Standby"),
            _ => String.Empty
        };
        
        //if (!playerInput.inputIsActive || playerInput.currentActionMap.name is "Inactive") return;

        if (desiredActionMapName == String.Empty)
        {
            return;
        }
        
        if (desiredActionMapName == playerInput.currentActionMap.name)
        {
            return;
        }
        
        playerInput.currentActionMap.Disable();
        playerInput.SwitchCurrentActionMap(desiredActionMapName);
        playerInput.currentActionMap.Enable();
        currActionMap = playerInput.currentActionMap;
        
        Debug.Log($"Player [{playerInput.playerIndex}] | {playerInput.currentActionMap}");
        //_inputActionString = $"Player [{playerInput.playerIndex}] - {playerInput.currentActionMap}";
        //Debug.Log($"currActionMap | {currActionMap}");
    }
    public void SwitchActionMapCombat(FighterPhase phase)
    {
        //Debug.Log($"{playerInput.currentActionMap.name}");
        var desiredActionMapName = phase switch
        {
            FighterPhase.None => "Inactive",

            FighterPhase.ActionSelect => "Combat",
            FighterPhase.ActionSelected => "Standby",

            FighterPhase.DieRolling => "Combat Roll",
            FighterPhase.DieRolled => "Standby",
            FighterPhase.Dead => "Standby",

            _ => String.Empty
        };

        if (!playerInput.inputIsActive) return;

        if (desiredActionMapName == String.Empty)
        {
            return;
        }

        if (desiredActionMapName == playerInput.currentActionMap.name)
        {
            return;
        }

        playerInput.currentActionMap.Disable();
        playerInput.SwitchCurrentActionMap(desiredActionMapName);
        playerInput.currentActionMap.Enable();
        currActionMap = playerInput.currentActionMap;

        Debug.Log($"Player [{playerInput.playerIndex}] | {playerInput.currentActionMap}");
        //_inputActionString = $"Player [{playerInput.playerIndex}] - {playerInput.currentActionMap}";
        //Debug.Log($"currActionMap | {currActionMap}");
    }

    // change this function later
    /*
    public void SetCurrentPlayer(int id)
    {
        var e = GetComponentInChildren<EventSystemEnabler>();
        //Debug.Log($"SetCurrentPlayer | e: {e} ");
        //if (assignedPlayer != p.id)
        if (_playerState.Id != id)
        {
            // Change this to like a Standby/Inactive action map or something
            //playerInput.DeactivateInput();
            //Debug.Log($"SetCurrentPlayer | Player ID: {playerInput.playerIndex} deactivated input.");
            playerInput.SwitchCurrentActionMap("Inactive");
            if (e != null) e.DisablePlayerCanvases();
        }
        else
        {

            //Debug.Log($"SetCurrentPlayer | Player ID: {playerInput.playerIndex} activated input!");
            playerInput.ActivateInput();
            playerInput.SwitchCurrentActionMap("UI"); // FUCK YOU
            playerInput.currentActionMap.Disable();
            playerInput.SwitchCurrentActionMap("Initial Turn Menu");
            playerInput.currentActionMap.Enable();

            TryRumbling(0.25f, .5f, .25f);

            if (e != null) e.EnablePlayerCanvases();
        }
    }
    */
    private void TryRumbling(float lowFreq, float highFreq, float delay)
    {
        if (playerInput.currentControlScheme == "Gamepad")
        {
            var gamepad = playerInput.GetDevice<Gamepad>();

            if (gamepad == null) return; //somehow if there isn't one leave
            gamepad.SetMotorSpeeds(lowFreq, highFreq);

            StartCoroutine(StopRumbling(delay, gamepad));
        }
    }

    IEnumerator StopRumbling(float delay, Gamepad gamepad)
    {
        yield return new WaitForSeconds(delay);
        gamepad.SetMotorSpeeds(0, 0);
    }

    #region Store-based Functions
    private void OnConfirmBuildStore(EntityPiece ps)
    {
        if (ps != assignedPlayer) return;

        //playerInput.DeactivateInput(); //temp could change this to a skip actionmap
        //Debug.Log($"OnConfirmBuildStore |");
        SwitchActionMapRewrite(GamePhase.IncidentHappening); // temp
    }

    private void OnCancelBuildStore()
    {
        if (!playerInput.inputIsActive) return;

        SwitchActionMap(previousGamePhase);
    }

    private void OnAskRestockStore(EntityPiece ps)
    {
        if (!playerInput.inputIsActive) return;

        //playerInput.uiInputModule = FindObjectOfType<InputSystemUIInputModule>();
        //playerInput.uiInputModule.actionsAsset = playerInput.actions;

        if (previousGamePhase == GamePhase.RenovateTime) previousGamePhase = GamePhase.EncounterTime;
        else previousGamePhase = Instance.phase;

        Debug.Log("prev phase = " + previousGamePhase);
        SwitchActionMap(GamePhase.RenovateTime);
    }

    private void OnTryRelocateStore(MapNode storeNode1)
    {
        previousGamePhase = GamePhase.RenovateTime;
        //m_EnableFreeview.RaiseEvent();
    }

    //private void OnFinishStockingStore(EntityPiece ps)
    //{
    //    // PUT THIS LOGIC INTO GAMEPLAYTEST / CORE GAME LOGIC
    //    if (!playerInput.inputIsActive) return;

    //    if (previousGamePhase == GamePhase.EncounterTime ||
    //        previousGamePhase == GamePhase.PreStockStore)
    //    {
    //        Debug.Log("What the fc");
    //        GameplayTest.instance.phase = GamePhase.EndTurn;
    //        previousGamePhase = GamePhase.EndTurn;
    //        //SwitchActionMap(GamePhase.StockStore);
    //        return;
    //    }

    //    Debug.Log("finish stocking, go back to ITM plz");
    //    previousGamePhase = GamePhase.InitialTurnMenu;
    //    SwitchActionMap(GamePhase.InitialTurnMenu);
    //    //SwitchActionMap(previousGamePhase);
    //}

    private void OnLandOnStorefront(MapNode node)
    {
        if (!playerInput.inputIsActive) return;

        //playerInput.uiInputModule.GetComponent<MultiplayerEventSystem>().playerRoot = 
        //playerInput.uiInputModule = FindObjectOfType<InputSystemUIInputModule>();
        //playerInput.uiInputModule.actionsAsset = playerInput.actions;
        SwitchActionMap(GamePhase.InStore);
    }

    private void OnItemBought(ItemStats item)
    {
        if (!playerInput.inputIsActive) return;
        SwitchActionMap(GamePhase.ConfirmContinue);
    }


    private void OnExitStorefront()
    {

    }
    #endregion Store-based Functions
    private void OnWarpStarted(EntityPiece p)
    {
        if (assignedPlayer == p)
        {
            playerInput.DeactivateInput();
            Debug.Log($"OnWarpStarted | Player ID: {playerInput.playerIndex} deactivated input.");
        }
    }

    private void OnWarpOver(EntityPiece p)
    {
        if (assignedPlayer == p
            && GameplayTest.Instance.phase != GamePhase.EndTurn)
        {
            playerInput.ActivateInput();
            Debug.Log($"OnWarpOver | Player ID: {playerInput.playerIndex} activated input.");
        }
    }

    private void OnLandOnVendor(MapNode node)
    {
        if (!playerInput.inputIsActive) return;

        SwitchActionMap(GamePhase.InVendor);
    }

    private void OnLandOnCoconutTree(MapNode node)
    {
        if (assignedPlayer == GameplayTest.Instance.currentPlayer)
        {
            playerInput.DeactivateInput();
            Debug.Log($"OnLandOnCoconutTree | Player ID: {playerInput.playerIndex} deactivated input.");
        }
    }

    private void OnLandOnMultipleEntities(List<EntityPiece> entities)
    {
        if (!playerInput.inputIsActive) return;

        //playerInput.uiInputModule = FindObjectOfType<InputSystemUIInputModule>();
        //playerInput.uiInputModule.actionsAsset = playerInput.actions;
        SwitchActionMap(GamePhase.CombatSelector);
    }

    private void OnEnteredCombatScene()
    {
        if (!playerInput.inputIsActive) return;

        SwitchActionMap(GamePhase.CombatTime);
    }

    private void OnEnterLevelUp(EntityPiece entity)
    {
        if (!playerInput.inputIsActive) return;

        previousGamePhase = GamePhase.RollDice;

        //playerInput.uiInputModule = FindObjectOfType<InputSystemUIInputModule>();
        //playerInput.uiInputModule.actionsAsset = playerInput.actions;
        SwitchActionMap(GamePhase.LevelUp);

        // May want to put this somewhere else
        assignedPlayer.levelUpRays.gameObject.SetActive(true);
        assignedPlayer.levelUpRays.Play();
    }

    private void OnExitLevelUp()
    {
        if (!playerInput.inputIsActive) return;

        SwitchActionMap(previousGamePhase);

        // May want to put this somewhere else
        assignedPlayer.levelUpRays.gameObject.SetActive(false);
        assignedPlayer.levelUpRays.Stop();
    }

    private void OnExitInventory()
    {
        if (!playerInput.inputIsActive) return;

        SwitchActionMap(previousGamePhase);
    }

    private void OnFullInventory(EntityPiece entity)
    {
        //Debug.Log("PlayerINputController | before inputIsActive");
        //if (!playerInput.inputIsActive) return;
        if (entity != assignedPlayer) return;

        playerInput.ActivateInput();
        Debug.Log("PlayerINputController | fullinventory");

        //playerInput.uiInputModule = FindObjectOfType<InputSystemUIInputModule>();
        //playerInput.uiInputModule.actionsAsset = playerInput.actions;

        previousGamePhase = GamePhase.EndTurn;
        //m_OpenInventory.RaiseEvent(currentPlayer);
        SwitchActionMap(GamePhase.DiscardItem);
    }

    private void OnPlayerWon(EntityPiece winner)
    {
        if (winner != assignedPlayer) playerInput.DeactivateInput();

        playerInput.ActivateInput();
        SwitchActionMap(GamePhase.GameOver);
    }

    private void OnInitiateCombatOnPassBy(EntityPiece entity)
    {
        // Enable this player's input controls
        if (entity == assignedPlayer)
        {
            playerInput.ActivateInput();
            SwitchActionMap(GamePhase.CombatTime);
        }
    }
    /*
    private void OnAssignPlayerToController(EntityPiece entity)
    {
        //assign entitypiece to the controller w/ the same ID
        if (entity.id == playerInput.playerIndex)
        {
            assignedPlayer = entity; // This should never change after this

            // the following should be in its own function in case we need to change the player input mid-game
            var playerConfig = PlayerConfigurationManager.instance.GetPlayerConfig(playerInput.playerIndex);

            assignedPlayer.entityName = playerConfig.PlayerName;
            assignedPlayer.playerColor = playerConfig.PlayerColor;

            // Set main color of Baggie body in the palette
            //assignedPlayer.gameObject.GetComponent<PlayerPaletteLoader>().SetInspectorPaletteColor(0, playerConfig.PlayerColor);

            var playerCosmeticManager = PlayerConfigurationManager.instance.GetPlayerCosmeticManager(playerInput.playerIndex);
            var colorPal = new List<Color>(playerCosmeticManager.baggieColorPalette);
            var boatPal = new List<Color>(playerCosmeticManager.boatColorPalette);

            assignedPlayer.gameObject.GetComponent<PlayerPaletteLoader>().SetInspectorPalette(colorPal);
            assignedPlayer.dustCloud.GetComponent<PlayerPaletteLoader>().SetInspectorPalette(colorPal);

            // Boat Colors
            assignedPlayer.pBoatLoader.SetInspectorPalette(boatPal);
        }
    }
    */
    //
    private void OnControlsChanged()
    {
        Debug.Log($"Player[{playerInput.playerIndex}] Control Scheme is: {playerInput.currentControlScheme}");
        // Figure out what kind of Gamepad this Player has
        if (playerInput.currentControlScheme == "Gamepad")
        {
            var gamepad = playerInput.GetDevice<Gamepad>();
            //Debug.Log($"Player[{playerInput.playerIndex}] Gamepad: {gamepad}");
            //Debug.Log($"Player [{playerInput.playerIndex}] Device: " + playerInput.GetDevice<Gamepad>());
            if (gamepad is DualShockGamepad)
            {
                Debug.Log($"Player[{playerInput.playerIndex}] is using PS");
                device = CurrentDevice.PS;
            }
            else if (gamepad is XInputController)
            {
                Debug.Log($"Player[{playerInput.playerIndex}] is using XBOX");
                device = CurrentDevice.Xbox;
            }
            else if (gamepad is SwitchProControllerHID)
            {
                Debug.Log($"Player[{playerInput.playerIndex}] is using Switch Pro");
                device = CurrentDevice.Switch;
            }
            else
            {
                Debug.Log($"Heck bro, Player[{playerInput.playerIndex}] is none of the above");
                device = CurrentDevice.Xbox; // just set it to XBOX as default
            }
        }
        else
        {
            // It's a Keyboard
            Debug.Log($"Player[{playerInput.playerIndex}] is not using gamepad.");
            device = CurrentDevice.Keyboard;
        }
    }

    private bool IsTheCurrentPlayer()
    {
        // I am the current player. (or not)
        return GameplayTest.Instance.currentPlayer == assignedPlayer;
    }

    private void OnReturnToMainMenu()
    {
        Destroy(this);
    }
}
