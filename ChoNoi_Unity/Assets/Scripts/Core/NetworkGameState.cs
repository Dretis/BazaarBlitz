using System.Collections.Generic;
using FishNet.CodeGenerating;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace Core
{
    //[UseGlobalCustomSerializer]
    public class NetworkGameState : NetworkBehaviour
    {
        // Turn/Phase shit (Only sent when modified)
        public readonly SyncVar<int> Round = new();
        public readonly SyncVar<float> AveragePlayerLevel = new();
        public readonly SyncVar<GameplayTest.GamePhase> GamePhase = new();
        public readonly SyncVar<GameplayTest.GamePhase> LastGamePhase = new();
        public readonly SyncVar<GameplayTest.GamePhase> ExpectedPhase = new();

        [Header("Current Turn Logic Variables")]
        public readonly SyncVar<int> MoveDieRoll = new();
        public readonly SyncVar<int> MovementLeft = new();
        public readonly SyncVar<int> CurrPlayerId = new();

        public readonly SyncVar<int> WantedNodeId = new(-1);
        public readonly SyncVar<int> SelectedBoardNodeId = new(-1);

        [Header("Temp Tracking Variables")]
        public readonly SyncVar<bool> CurrentPlayerHasUsedItem = new();
        public readonly SyncVar<bool> UsingSpeedDieToMove = new();
        public readonly SyncVar<int> UsedItemId = new(-1); // Store ID instead of ItemStats

        // Only sends the modified index/element over the network)
        public readonly SyncList<PlayerState> Players = new();
        public readonly SyncList<PlayerState> Enemies = new();
        public readonly SyncList<BoardNodeData> BoardNodes = new();
        public readonly SyncList<int> TraveledNodeIds = new();

        // Conditional Combat State (Only updated during combat)
        public readonly SyncVar<CombatInstance> CurrentCombatInstance = new();

        // Server-only undo stack
        private readonly List<EntityData> _serverUndoSnapshots = new();

        public override void OnStartClient()
        {
            base.OnStartClient();

            // Hook up UI/Visual callbacks to specific changes
            GamePhase.OnChange += OnGamePhaseChanged;
            Players.OnChange += OnPlayersChanged;
            MovementLeft.OnChange += OnMovementLeftChanged;
        }

        private void OnGamePhaseChanged(GameplayTest.GamePhase prev, GameplayTest.GamePhase next, bool isServer)
        {
            if (isServer) return;
            // Trigger client phase transition UI
        }

        private void OnPlayersChanged(SyncListOperation op, int index, PlayerState oldItem, PlayerState newItem, bool isServer)
        {
            if (isServer) return;
            // Update UI/Visuals ONLY for Players[index]
        }

        private void OnMovementLeftChanged(int prev, int next, bool isServer)
        {
            if (isServer) return;
            // Update movement counter UI
        }
    }
}
