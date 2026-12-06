using UnityEngine;
using Cinemachine;
using System.Collections.Generic;
using Core;
using Core.Events;

public class CameraObserver : MonoBehaviour
{
    //[SerializeField] private CinemachineComposer composer;
    [SerializeField] private List<EntityPiece> _entityPieces;


    [SerializeField] private float minOrthDistance = 1.04f;
    [SerializeField] private float maxOrthDistance = 5.04f;
    [SerializeField] private Vector3 defaultFollowOffset = new Vector3(0, 0.5f, 0);
    [SerializeField] private GameObject freeviewReticle;
    [SerializeField] private float freeviewSpeed = 6;

    private Vector3 selectedNodeOffset = new Vector3(0, 0.25f, 0);
    private Rigidbody2D freeviewRb;

    private CinemachineVirtualCamera vcam;

    [Header("Extra Cameras")]
    [SerializeField] private CinemachineVirtualCamera freeviewCam;
    [SerializeField] private CinemachineVirtualCamera zoomedInCam;
    [SerializeField] private CinemachineVirtualCamera magnifyFocusCam;
    [SerializeField] private CinemachineVirtualCamera combatZoomCam;
    [SerializeField] private CinemachineVirtualCamera focusZoomCam;
    [SerializeField] private CinemachineVirtualCamera discardZoomCam;

    [Header("Listen on Event Channels")]
    //public PlayerEventChannelSO m_NextPlayerTurn;
    //public VoidEventChannelSO m_EnableFreeview;
    //public VoidEventChannelSO m_DisableFreeview;

    public NodeEventChannelSO m_EnterRaycastedTile;
    public VoidEventChannelSO m_ExitRaycastedTile;

    public Vector2EventChannelSO m_FreeviewReticleMove;

    public IntEventChannelSO m_RollForMovement;
    public PlayerEventChannelSO m_DiceRollPrep;
    public PlayerEventChannelSO m_DiceRollUndo;

    public PlayerEventChannelSO m_EnterLevelUp;
    public VoidEventChannelSO m_ExitLevelUp;

    public PlayerEventChannelSO m_EnterStatAllocation;
    public VoidEventChannelSO m_ExitStatAllocation;

    public PlayerEventChannelSO m_FullInventory;

    public VoidEventChannelSO m_EnteredCombatScene;

    public NodeEventChannelSO m_FocusOnNode;
    public NodeEventChannelSO m_LandedOnVendor;

    public PlayerEventChannelSO m_WarpStarted;
    public PlayerEventChannelSO m_WarpOver;

    public PlayerListEventChannelSO m_LandedOnMultipleEntities;

    public VoidEventChannelSO m_IncidentStarted;

    public PlayerEventChannelSO m_ConfirmBuildStore;
    //public NodeEventChannelSO m_RestockStore;
    public PlayerEventChannelSO m_PlayerWon;

    public void Initialize(List<EntityPiece> players, GameState gameState)
    {
        _entityPieces = players;
        SwitchTargetFocus(_entityPieces[gameState.CurrPlayerId].transform);
    }

    private void OnEnable()
    {
        freeviewReticle.SetActive(false);
        //m_NextPlayerTurn.OnEventRaised += SwitchTargetFocus;
        //m_EnableFreeview.OnEventRaised += SwitchFocusToReticle;
        //m_DisableFreeview.OnEventRaised += ReturnTargetFocusToCurrentPlayer;
        m_FreeviewReticleMove.OnEventRaised += OnFreeviewReticleMove;

        m_RollForMovement.OnEventRaised += OnRollForMovement;
        m_DiceRollUndo.OnEventRaised += OnDiceRollUndo;

        m_EnterLevelUp.OnEventRaised += OnEnterLevelUp;
        m_ExitLevelUp.OnEventRaised += OnExitLevelUp;

        m_EnterStatAllocation.OnEventRaised += OnEnterStatAllocation;
        m_ExitStatAllocation.OnEventRaised += OnExitStatAllocation;

        m_EnterRaycastedTile.OnEventRaised += OnEnterRaycastedTile;
        m_ExitRaycastedTile.OnEventRaised += OnExitRaycastedTile;

        //m_FullInventory.OnEventRaised += OnFullInventory;

        //m_EnteredCombatScene.OnEventRaised += OnEnteredCombatScene;

        m_FocusOnNode.OnEventRaised += OnFocusOnNode;
        m_LandedOnVendor.OnEventRaised += OnLandedOnVendor;

        m_WarpStarted.OnEventRaised += OnWarpStarted;
        m_WarpOver.OnEventRaised += OnWarpOver;

        m_LandedOnMultipleEntities.OnEventRaised += OnLandedOnMultipleEntities;

        m_IncidentStarted.OnEventRaised += OnIncidentStarted;

        m_ConfirmBuildStore.OnEventRaised += OnConfirmBuildStore;
        //m_RestockStore.OnEventRaised += OnRestockStore;

        m_PlayerWon.OnEventRaised += OnPlayerWon;
        
        _gameStateEventChannel.OnEventRaised += UpdateCameraObserver;
    }

    private void OnDisable()
    {
        //m_NextPlayerTurn.OnEventRaised -= SwitchTargetFocus;
        //m_EnableFreeview.OnEventRaised -= SwitchFocusToReticle;
        //m_DisableFreeview.OnEventRaised -= ReturnTargetFocusToCurrentPlayer;
        m_FreeviewReticleMove.OnEventRaised -= OnFreeviewReticleMove;

        m_RollForMovement.OnEventRaised -= OnRollForMovement;
        m_DiceRollUndo.OnEventRaised -= OnDiceRollUndo;

        m_EnterLevelUp.OnEventRaised -= OnEnterLevelUp;
        m_ExitLevelUp.OnEventRaised -= OnExitLevelUp;

        m_EnterStatAllocation.OnEventRaised -= OnEnterStatAllocation;
        m_ExitStatAllocation.OnEventRaised -= OnExitStatAllocation;

        m_EnterRaycastedTile.OnEventRaised -= OnEnterRaycastedTile;
        m_ExitRaycastedTile.OnEventRaised -= OnExitRaycastedTile;

        //m_FullInventory.OnEventRaised -= OnFullInventory;

        //m_EnteredCombatScene.OnEventRaised -= OnEnteredCombatScene;

        m_FocusOnNode.OnEventRaised -= OnFocusOnNode;
        m_LandedOnVendor.OnEventRaised -= OnLandedOnVendor;

        m_WarpStarted.OnEventRaised -= OnWarpStarted;
        m_WarpOver.OnEventRaised -= OnWarpOver;

        m_LandedOnMultipleEntities.OnEventRaised -= OnLandedOnMultipleEntities;

        m_IncidentStarted.OnEventRaised -= OnIncidentStarted;

        m_ConfirmBuildStore.OnEventRaised -= OnConfirmBuildStore;
        //m_RestockStore.OnEventRaised -= OnRestockStore;

        m_PlayerWon.OnEventRaised -= OnPlayerWon;
        
        _gameStateEventChannel.OnEventRaised -= UpdateCameraObserver;
    }

    // Start is called before the first frame update
    void Awake()
    {
        freeviewRb = freeviewReticle.GetComponent<Rigidbody2D>();
        vcam = GetComponentInChildren<CinemachineVirtualCamera>();
        //composer = vcam.GetCinemachineComponent<CinemachineComposer>();
    }

    void SwitchTargetFocus(Transform t)
    {
        freeviewCam.enabled = false;
        zoomedInCam.enabled = false;
        combatZoomCam.enabled = false;
        focusZoomCam.enabled = false;
        discardZoomCam.enabled = false;

        //currentPlayer = entity;
        vcam.Follow = t;

        freeviewReticle.SetActive(false);
        Debug.Log($"Entity {t.name} | Following {vcam.Follow}");
        //var composer = vcam.GetCinemachineComponent<CinemachineComposer>();
        //composer.m_TrackedObjectOffset = new Vector3(0, 0.5f, 0);
        //composer.m_TrackedObjectOffset = defaultFollowOffset;

    }

    void SwitchFocusToReticle(GameState newState)
    {
        Debug.Log("focus on reticle");
        freeviewReticle.SetActive(true);
        //freeviewReticle.transform.position = newState.CurrentPlayerObj.transform.position + new Vector3(0, 0.25f, 0);
        //freeviewReticle.transform.position = GameplayTest.instance.currentPlayer.transform.position + new Vector3(0, 0.25f, 0);

        freeviewCam.enabled = true;
        freeviewCam.Follow = freeviewReticle.transform;
        //vcam.Follow = freeviewReticle.transform;
        //var composer = vcam.GetCinemachineComponent<CinemachineComposer>();
        //composer.m_TrackedObjectOffset = Vector3.zero;
    }

    void OnEnterRaycastedTile(MapNode node)
    {
        //freeviewReticle.transform.position = node.transform.position + selectedNodeOffset;
    }

    void OnExitRaycastedTile()
    {
        // follow the freeview reticle again after de-selecting tile
        //vcam.Follow = freeviewReticle.transform;
    }

    void ReturnTargetFocusToCurrentPlayer(GameState newState)
    {
        //Debug.Log("Back to player focus");
        freeviewCam.enabled = false;
        freeviewReticle.SetActive(false);
        //vcam.Follow = newState.CurrentPlayerObj.transform;
    }

    void OnFreeviewReticleMove(Vector2 moveInput)
    {
        freeviewRb.velocity = moveInput * freeviewSpeed; // Moving reticle during Freeview
    }


    private void OnRollForMovement(int roll)
    {
        zoomedInCam.enabled = false;
    }

    private void OnDiceRollUndo(EntityPiece player)
    {
        zoomedInCam.enabled = false;
    }

    private void OnEnterLevelUp(EntityPiece player)
    {
        // Activate zoomed offset level up camera

        zoomedInCam.Follow = player.transform;

        zoomedInCam.enabled = true;
    }

    private void OnExitLevelUp()
    {
        // Deactivate zoomed offset level up camera, go back to normal
        //zoomedInCam.enabled = false;
        magnifyFocusCam.enabled = false;
    }
    private void OnEnterStatAllocation(EntityPiece player)
    {
        // Activate zoomed offset level up camera

        magnifyFocusCam.Follow = player.transform;

        magnifyFocusCam.enabled = true;
    }

    private void OnExitStatAllocation()
    {
        // Deactivate zoomed offset level up camera, go back to normal
        magnifyFocusCam.enabled = false;
    }

    private void OnFullInventory(GameState gameState)
    {
        combatZoomCam.enabled = false;

        //discardZoomCam.Follow = currentPlayer.transform;
        discardZoomCam.Follow = _entityPieces[gameState.CurrPlayerId].transform;
        discardZoomCam.enabled = true;
    }

    private void OnEnteredCombatScene(GameState gameState)
    {
        //combatZoomCam.Follow = currentPlayer.transform;
        combatZoomCam.Follow = _entityPieces[gameState.CurrPlayerId].transform;
        combatZoomCam.enabled = true;
    }

    private void OnFocusOnNode(MapNode node)
    {
        vcam.Follow = node.transform;
    }

    private void OnLandedOnVendor(MapNode node)
    {
        var vendorPos = node.focusPoint;
        if (vendorPos != null)
        {
            focusZoomCam.Follow = vendorPos.transform;
            focusZoomCam.enabled = true;
        }
    }

    private void OnWarpStarted(EntityPiece p)
    {
        focusZoomCam.Follow = p.transform;
        focusZoomCam.enabled = true;
        /*
        var warpPos = node.focusPoint;
        if (warpPos != null)
        {
            focusZoomCam.Follow = warpPos.transform;
            focusZoomCam.enabled = true;
        }
        */
    }
    private void OnWarpOver(EntityPiece p)
    {
        //focusZoomCam.Follow = p.transform;
        focusZoomCam.enabled = false;
        /*
        var warpPos = node.focusPoint;
        if (warpPos != null)
        {
            focusZoomCam.Follow = warpPos.transform;
            focusZoomCam.enabled = true;
        }
        */
    }

    private void OnLandedOnMultipleEntities(List<EntityPiece> entities)
    {
        //zoomedInCam.Follow = currentPlayer.transform;

        zoomedInCam.enabled = true;
    }

    private void OnIncidentStarted()
    {
        zoomedInCam.enabled = false;
        combatZoomCam.enabled = false;
        focusZoomCam.enabled = false;
        discardZoomCam.enabled = false;
    }

    private void OnConfirmBuildStore(EntityPiece entity)
    {
        //focusZoomCam.Follow = entity.transform;
        //focusZoomCam.enabled = true;
    }

    private void OnPlayerWon(EntityPiece winner)
    {
        combatZoomCam.enabled = false;
        focusZoomCam.enabled = false;

        zoomedInCam.Follow = winner.transform;
        zoomedInCam.enabled = true;
    }
    
    #region REWRITE
    
    public GameStateEventChannelSO _gameStateEventChannel;
    
    /// <summary>
    /// Partial rewrite that only covers the logic when in dice roll
    /// </summary>
    /// <param name="gameState"></param>
    public void UpdateCameraObserver(FrameGameState gameState)
    {
        if (gameState.DidChangePhases())
        {
            
            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.StartTurn)
            {
                SwitchTargetFocus(_entityPieces[gameState.NewState.CurrPlayerId].transform);
            }

            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.InitialTurnMenu)
            {
                zoomedInCam.enabled = false;
                ReturnTargetFocusToCurrentPlayer(gameState.NewState);
            }

            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.RollDice)
            {
                //zoomedInCam.Follow = gameState.NewState.CurrentPlayerObj.transform;
                zoomedInCam.enabled = true;
                zoomedInCam.Follow = _entityPieces[gameState.NewState.CurrPlayerId].transform;
            }

            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.PickDirection)
            {
                if(gameState.PrevState.GamePhase is GameplayTest.GamePhase.RollDice)
                    zoomedInCam.enabled = false;
                else
                    ReturnTargetFocusToCurrentPlayer(gameState.NewState);
            }

            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.Freeview ||
                gameState.NewState.GamePhase is GameplayTest.GamePhase.RaycastTargetSelection)
            {
                SwitchFocusToReticle(gameState.NewState);
            }

            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.StockingStore)
            {
                focusZoomCam.enabled = false;
            }

            if (gameState.PrevState.GamePhase is GameplayTest.GamePhase.CombatTime)
            {
                // Exit 
                combatZoomCam.enabled = false;
            }
            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.CombatTime)
            {
                OnEnteredCombatScene(gameState.NewState);
            }
            // Player Cutscenes
            /*
            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.IncidentHappening)
            {
                zoomedInCam.enabled = false;
                combatZoomCam.enabled = false;
                focusZoomCam.enabled = false;
                discardZoomCam.enabled = false;

                //UseItem Cutscene
                if (gameState.UseItemCutsceneStarted())
                {
                    zoomedInCam.Follow = gameState.NewState.CurrentPlayerObj.transform;
                    zoomedInCam.enabled = true;
                }

                //BuildStore Cutscene
                if (gameState.PrevState.GamePhase is GameplayTest.GamePhase.BuildingStore)
                {
                    focusZoomCam.Follow = gameState.NewState.CurrentPlayerObj.transform;
                    focusZoomCam.enabled = true;
                }
            }
            */
        }
    }
    
    #endregion
}
