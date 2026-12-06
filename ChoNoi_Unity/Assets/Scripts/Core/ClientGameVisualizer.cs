using Core;
using Core.Events;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClientGameVisualizer : MonoBehaviour
{
    public static ClientGameVisualizer Instance;

    [SerializeField] private GameStateEventChannelSO _gameStateEvent;

    [Header("Visual Managers")]
    [SerializeField] private List<EntityPiece> _entityPieces;
    [SerializeField] private BoardNodeManager _boardNodeManager; // maybe should be a seperate visual manager instead
    [SerializeField] private CameraObserver _cameraObserver;

    private bool _hasInitializedClientVisuals; // useless?

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        _gameStateEvent.OnEventRaised += UpdateByFrameGameState;
    }

    private void OnDisable()
    {
        _gameStateEvent.OnEventRaised -= UpdateByFrameGameState;
    }

    private void UpdateByFrameGameState(FrameGameState state)
    {
        GameState current = state.NewState;

        if (current.Players == null || current.Players.Length == 0 || current.BoardNodes == null || current.BoardNodes.Length == 0)
        {
            return;
        }

        if (!_hasInitializedClientVisuals)
        {
            InitializeClientVisuals(current);
            _hasInitializedClientVisuals = true;
        }
    }

    public void InitializeClientVisuals(GameState state)
    {
        // Initialize like every manager here

        // Entity Piss
        for (int i = 0; i < _entityPieces.Count; i++)
        {
            if(i < state.Players.Length)
            {
                _entityPieces[i].gameObject.SetActive(true);
                _entityPieces[i].Initialize(state.Players[i]);
            }
            else
            {
                _entityPieces[i].gameObject.SetActive(false);
                _entityPieces[i].enabled = false;
            }
        }

        //for (int i = 0; i < state.Players.Length; i++)
        //{
        //    _entityPieces[i].Initialize(state.Players[i]);
        //}

        //for (int i = state.Players.Length - 1; i > 0; i--)
        //{
        //    _entityPieces[i].gameObject.SetActive(false);
        //    _entityPieces[i].enabled = false;
        //}

        //throw new NotImplementedException();
        _boardNodeManager.RefreshVisuals(state);
        _cameraObserver.Initialize(_entityPieces, state);

        _hasInitializedClientVisuals = true;

    }
}
