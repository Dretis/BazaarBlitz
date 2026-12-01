using Core;
using Core.Events;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Transporting;
using System;
using System.Collections.Generic;
using UnityEngine;

public partial class GameplayTest : NetworkBehaviour
{
    [Header("Current Match Info")]
    [SerializeField] private int _expectedClientCount = 1; // 1 = Local, 2+ = Online
    [SerializeField] private List<int> _loadedClients = new(); // should be HashSet
    [SerializeField] private bool _isMatchRunning;
    [SerializeField] private bool _controlAllLocalPlayers = true;

    #region HOST Only
    public override void OnStartServer()
    {
        // This is run when the server initializes the object.
        base.OnStartServer();
        Debug.Log(" GameplayTest | OnStartServer");

        _loadedClients.Clear();
        _isMatchRunning = false;

        //SetupGame();

        //foreach (var inputController in _inputControllers)
        //{
        //    inputController.SetCurrentPlayer(_currentGameState.CurrPlayerId);
        //}

        // Fires on Server whenever a client (including Host) finishes loading the scene
        //SceneManager.OnClientLoadedStartScenes += HandleClientLoadedScene;
        ServerManager.OnRemoteConnectionState += HandleRemoteClientState;
    }

    public override void OnStopServer()
    {
        base.OnStopServer();

        //SceneManager.OnClientLoadedStartScenes -= HandleClientLoadedScene;
        ServerManager.OnRemoteConnectionState -= HandleRemoteClientState;
    }

    private void HandleClientLoadedScene(NetworkConnection connection, bool asServer)
    {
        if (!asServer) return;

        _loadedClients.Add(connection.ClientId);

        // If match is already running (late joiner / reconnect), send state directly to them
        if (_isMatchRunning)
        {
            SyncGameStateTargetRpc(connection, _currentGameState);
            return;
        }

        // Otherwise, once ALL connected clients have loaded the scene, start match
        if (_loadedClients.Count >= ServerManager.Clients.Count)
        {
            InitializeMatch();
        }
    }

    private void HandleRemoteClientState(NetworkConnection connection, RemoteConnectionStateArgs args)
    {
        // Someone disconnects while loading
        if (args.ConnectionState is RemoteConnectionState.Stopped)
        {
            _loadedClients.Remove(connection.ClientId);
        }
    }
    #endregion

    public override void OnStartClient()
    {
        base.OnStartClient();

        Debug.Log("OnStartClient | !IsServerInitialized");
        NotifyClientSceneLoadedServerRpc();
        //if (!IsServerInitialized)
        //{
        //    _uiScoreManager.Initialize(_currentGameState.Players, this);
        //}
    }

    [ServerRpc(RequireOwnership = false)]
    private void NotifyClientSceneLoadedServerRpc(NetworkConnection sender = null)
    {
        if (sender is null) return;

        _loadedClients.Add(sender.ClientId);
        Debug.Log($"[Server] Client {sender.ClientId} is in! | ({_loadedClients.Count}/{_expectedClientCount})");

        if (_isMatchRunning)
        {
            SyncGameStateTargetRpc(sender, _currentGameState);
            return;
        }
        else
        {
            int requiredClients = Mathf.Max(_expectedClientCount, ServerManager.Clients.Count);
            if (_loadedClients.Count >= requiredClients)
            {
                InitializeMatch();
            }
        }
    }

    [TargetRpc]
    private void SyncGameStateTargetRpc(NetworkConnection connection, GameState gameState)
    {
        FrameGameState frameGameState = new FrameGameState()
        {
            NewState = gameState,
            PrevState = gameState
        };
        _gameStateUpdatedEventChannel?.RaiseEvent(frameGameState);
    }

    [Server]
    public void BroadcastStateToClients(FrameGameState frameGameState)
    {
        SyncGameStateObserversRpc(frameGameState);
    }

    [ObserversRpc]
    private void SyncGameStateObserversRpc(FrameGameState frameGameState)
    {

        _gameStateUpdatedEventChannel?.RaiseEvent(frameGameState);
    }

    [Server]
    private void InitializeMatch()
    {
        if (_isMatchRunning) return;
        Debug.Log("StartMatch");

        SetupGame();

        _isMatchRunning = true;
        Debug.Log($"[Server] GameState initialized with " +
            $"{_currentGameState.BoardNodes?.Length ?? 0} nodes and {_currentGameState.Players?.Length ?? 0} players.");
        FrameGameState frameGameState = new FrameGameState()
        {
            NewState = _currentGameState,
            PrevState = _currentGameState.DeepCopy()
        };

        BroadcastStateToClients(frameGameState);
    }

    [Server]
    private void InitializePlayerInputControllers()
    {
        var numOfPlayers = _currentGameState.GameRuleset.NumberOfPlayers;
        _currentGameState.Players = new PlayerState[_currentGameState.GameRuleset.NumberOfPlayers];

        if (_controlAllLocalPlayers) // DEBUG ONLY
        {
            for (int slot = 0; slot < numOfPlayers; slot++)
            {
                var player = new PlayerState(LocalConnection.ClientId, slot, debugCosmeticManagers[slot]);
                player.EntityData.OccupiedNodeId = _respawnNodeId;
                player.EntityData.InitialNodeId = _respawnNodeId;
                _currentGameState.Players[slot] = player;
            }

            // Spawn ONE shared NetworkPlayerInput for your keyboard/controller
            var sharedInput = Instantiate(_playerDevicePrefab);
            sharedInput.GetComponent<PlayerInputController>().SourcePlayerId.Value = -1; // -1 signals "Follow CurrentState.CurrPlayerId"
            sharedInput.GetComponent<PlayerInputController>().Initialize(_currentGameState.Players[0], this);
            ServerManager.Spawn(sharedInput, LocalConnection);

            sharedInput.name = $"Player Device [{-1}] (Debug / Shared Input)";
        }
        else // ONLINE
        {
            List<NetworkConnection> connectedClients = new List<NetworkConnection>(ServerManager.Clients.Values);
            for (int slot = 0; slot < numOfPlayers; slot++)
            {
                if (slot < connectedClients.Count)
                {
                    NetworkConnection connection = connectedClients[slot];
                    var pcm = PlayerConfigurationManager.instance.GetPlayerCosmeticManager(slot);

                    var player = new PlayerState(connection.ClientId, slot, pcm);
                    player.EntityData.OccupiedNodeId = _respawnNodeId;
                    player.EntityData.InitialNodeId = _respawnNodeId;
                    _currentGameState.Players[slot] = player;

                    var netInput = Instantiate(_playerDevicePrefab);
                    netInput.GetComponent<PlayerInputController>().SourcePlayerId.Value = slot;
                    netInput.GetComponent<PlayerInputController>().Initialize(player, this);
                    ServerManager.Spawn(netInput, connection);

                    netInput.name = $"Player Device [{slot}]";
                }
                else
                {
                    // CPU - unimplemented
                    var pcm = PlayerConfigurationManager.instance.GetPlayerCosmeticManager(slot);
                    var cpu = new PlayerState(-1, slot, pcm);
                    cpu.EntityData.OccupiedNodeId = _respawnNodeId;
                    cpu.EntityData.InitialNodeId = _respawnNodeId;
                    cpu.EntityData.EntityType = EntityType.CPU;
                    _currentGameState.Players[slot] = cpu;
                }
            }
        }
        /*
        for (int i = 0; i < _currentGameState.GameRuleset.NumberOfPlayers; i++)
        {
            if(i < clients.Count)
            {
                if (_isPlayerConfigurationManagerMissing)
                {
                    var player = new PlayerState(clients[i].ClientId, i, debugCosmeticManagers[i]);
                    player.EntityData.OccupiedNodeId = _respawnNodeId;
                    player.EntityData.InitialNodeId = _respawnNodeId;
                    _currentGameState.Players[i] = player;

                }
                else
                {
                    // Grab the Player Cosmetic Manager's shit for this
                    //_currentGameState.Players[i] = new PlayerState(i);
                    var pcm = PlayerConfigurationManager.instance.GetPlayerCosmeticManager(i);

                    var player = new PlayerState(clients[i].ClientId, i, pcm);
                    player.EntityData.OccupiedNodeId = _respawnNodeId;
                    player.EntityData.InitialNodeId = _respawnNodeId;
                    _currentGameState.Players[i] = player;
                }
            }
            else
            {
                Debug.Log("?? no more Clients to fill the slots!"); // CPU here I guess
                // set to Host for now
                if (_isPlayerConfigurationManagerMissing)
                {
                    var player = new PlayerState(0, i, debugCosmeticManagers[i]);
                    player.EntityData.OccupiedNodeId = _respawnNodeId;
                    player.EntityData.InitialNodeId = _respawnNodeId;
                    _currentGameState.Players[i] = player;

                }
                else
                {
                    // Grab the Player Cosmetic Manager's shit for this
                    //_currentGameState.Players[i] = new PlayerState(i);
                    var pcm = PlayerConfigurationManager.instance.GetPlayerCosmeticManager(i);

                    var player = new PlayerState(0, i, pcm);
                    player.EntityData.OccupiedNodeId = _respawnNodeId;
                    player.EntityData.InitialNodeId = _respawnNodeId;
                    _currentGameState.Players[i] = player;
                }
            }

            playerUnits[i].Initialize(_currentGameState.Players[i], this); // EntityPiece
            //_currentGameState.NextPlayers.Add(_currentGameState.Players[i]);

            //NetworkObject nob = Instantiate(_playerDevicePrefab);

            //nob.name = $"Player Device [{i}]";
            //if (nob.gameObject.TryGetComponent<PlayerDevice>(out PlayerDevice pd))
            //{
            //    pd.playerInputController.SourcePlayerId.Value = i;
            //    pd.Initialize(_currentGameState.Players[i], this);
            //    //pic.AssignPlayerToController(player, this);
            //    _inputControllers[i] = pd.playerInputController;
            //    //TEMP
            //    //DontDestroyOnLoad(playerObject);
            //}

            if (ServerManager.Clients.TryGetValue(i, out NetworkConnection connection))
            {
                Debug.Log($"ServerManager.Clients.TryGetValue | {i} | {connection.ClientId}");

                var nob = Instantiate(_playerDevicePrefab);
                nob.name = $"Player Device [{i}]";

                if (nob.gameObject.TryGetComponent<PlayerDevice>(out PlayerDevice pd))
                {
                    pd.playerInputController.SourcePlayerId.Value = i;
                    pd.Initialize(_currentGameState.Players[i], this);
                    //pic.AssignPlayerToController(player, this);
                    _inputControllers[i] = pd.playerInputController;
                    ServerManager.Spawn(nob, connection);
                    //TEMP
                    //DontDestroyOnLoad(playerObject);
                }
            }
        }
        */
    }
}
