using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static GameplayTest;

namespace Core
{
    /// <summary>
    /// Ideally will be serializable over network (so no unity objects that are not network objects)
    /// For things like players you can just keep the index and do a lookup locally
    /// Or make players networkobjects idk either could work
    /// </summary>
    [System.Serializable]
    public struct GameState
    {
        public GameplayRules GameRuleset;

        public int Round;
        public float AveragePlayerLevel;
        public GameplayTest.GamePhase GamePhase;
        [Space]
        public GameplayTest.GamePhase LastGamePhase;
        public GameplayTest.GamePhase ExpectedPhase; // goes to this phase after a cutscene
        [Space]
        public int MoveDieRoll; // originally diceRoll | aka MovementTotal
        public int MovementLeft; // originally in EntityPiece
        [Space]
        public PlayerState[] Players; // Num of players should never change
        public PlayerState[] Enemies; // Dynamically changes based off avg lvl
        public BoardNodeData[] BoardNodes; // all nodes on the current board
        //public List<PlayerState> NextPlayers; // Tracks remaining players that havent gotten a turn

        //public EntityPiece CurrentPlayerObj; // will have to remove this later
        //public PlayerState CurrentPlayer;
        [Header("Current Turn Logic Variables")]
        public int CurrPlayerId;
        public List<int> TraveledNodeIds; // Tracks the node ids the current player has gone to
        [Space]
        public bool CurrentPlayerHasUsedItem;
        public bool UsingSpeedDieToMove;

        [Header("Temp Tracking Variables")]
        public Stack<EntityData> CurrentPlayerDataStates; // for Undo'ing a move 
        //public EntityData[] CurrentPlayerDataStates; // for Undo'ing a move 
        public int WantedNodeId; // node ids the current player wants to go to

        public ItemStats UsedItem;
        public int SelectedBoardNodeId;

        public CombatInstance CurrentCombatInstance;

        public ref PlayerState CurrentPlayer()
        {
            return ref (Players[CurrPlayerId]);
        }
        /*
        public GameState Copy()
        {
            GameState copy = this;

            //copy.BoardNodes = new BoardNodeData[BoardNodes.Length];
            //for (int i = 0; i < BoardNodes.Length; i++)
            //{
            //    copy.BoardNodes[i] = this.BoardNodes[i];
            //}

            copy.Players = new PlayerState[Players.Length];
            copy.Enemies = new PlayerState[Enemies.Length];

            for(int i = 0; i < Players.Length; i++)
            {
                copy.Players[i] = new PlayerState(this.Players[i]);
            }
            
            for(int i = 0; i < Enemies.Length; i++)
            {
                copy.Enemies[i] = new PlayerState(this.Enemies[i]);
            }

            return copy;
        }
        */
        /// <summary>
        /// Adds the current player's EntityData into an array.
        /// Used when undo'ing a Move action to revert the player's data to the previous state.  
        /// </summary>
        public void SnapshotCurrentPlayerData()
        {
            //Debug.Log("SNAP!");
            //Array.Resize(ref CurrentPlayerDataStates, CurrentPlayerDataStates.Length + 1);
            //CurrentPlayerDataStates[^1] = CurrentPlayer().EntityData;
            CurrentPlayerDataStates.Push(DeepCopyEntityData(CurrentPlayer().EntityData));
            //CurrentPlayerDataStates.Add(DeepCopyEntityData(CurrentPlayer().EntityData));
            //CurrentPlayerDataStates.Add(DeepCopyEntityData(Players[CurrPlayerId].EntityData));
            Debug.Log($"SnapshotCurrentPlayerData | CurrentPlayerDataStates Count = {CurrentPlayerDataStates.Count}");
        }

        public EntityData RevertCurrentPlayerData()
        {
            //Debug.Log("REVERT!");
            //Array.Resize(ref CurrentPlayerDataStates, CurrentPlayerDataStates.Length - 1);
            //CurrentPlayer().EntityData = CurrentPlayerDataStates[^1];
            //CurrentPlayerDataStates.RemoveAt(CurrentPlayerDataStates.Count - 1);
            //var a = CurrentPlayerDataStates[^1];

            //return a;
            CurrentPlayerDataStates.Pop();
            return CurrentPlayerDataStates.Peek();
        }

        public void UpdateAveragePlayerLevel()
        {
            float levelSum = 0.0f;
            for(int i = 0; i < Players.Length; i++)
            {
                levelSum += Players[i].EntityData.Level;
            }
            AveragePlayerLevel = levelSum / Players.Length;
        }

        public List<int> GetAllEntitiesOccupyingNode(int nodeId)
        {
            var occupiedEntities = new List<int>();
            //Debug.Log($"GetAllEntitiesOccupyingNode | Node ID: {nodeId}");
            //var players = Array.FindAll(Players, p => p.EntityData.OccupiedNodeId == nodeId);
            //var enemies = Array.FindAll(Enemies, e => e.EntityData.OccupiedNodeId == nodeId);

            foreach (var player in Players)
            {
                if(player.EntityData.OccupiedNodeId == nodeId && player.Id != CurrPlayerId)
                {
                    //Debug.Log($"{player.PlayerName} is on Node ID: {nodeId}");
                    occupiedEntities.Add(player.Id);

                }
            }

            foreach (var enemy in Enemies)
            {
                if (enemy.EntityData.OccupiedNodeId == nodeId)
                {
                    //Debug.Log($"{enemy.PlayerName} is on Node ID: {nodeId}");
                    occupiedEntities.Add(enemy.Id);
                }
            }

            return occupiedEntities;
        }

        public ref PlayerState FindEntityById(int entityId)
        {
            //ref PlayerState ps = ref Players[0];
            if (entityId >= 0)
            {
                return ref Players[entityId];
            }
            else
            {
                var index = 0;
                for (int i = 0; i < Enemies.Length; i++)
                {
                    if (Enemies[i].Id == entityId)
                    {
                        index = i;
                        break;
                    }
                }
                return ref Enemies[index];
            }
            //return ref ps;
            //ref PlayerState ps = ref Players[0];
            //if (entityId >= 0)
            //{
            //    ps = Array.Find(Players, p => p.Id == entityId);
            //}
            //else // is an Enemy
            //{
            //    ps = Array.Find(Enemies, e => e.Id == entityId);
            //}
        }
        #region Copy
        public GameState DeepCopy()
        {
            // Shallow-copy all value types (int, float, bool, enums, ScriptableObject references)
            GameState copy = this;

            // TraveledNodeIds
            copy.TraveledNodeIds = this.TraveledNodeIds != null
                ? new List<int>(this.TraveledNodeIds)
                : new List<int>();

            // Entities
            if (this.Players != null)
            {
                copy.Players = new PlayerState[this.Players.Length];
                for (int i = 0; i < this.Players.Length; i++)
                    copy.Players[i] = this.DeepCopyPlayerState(this.Players[i]);
            }

            if (this.Enemies != null)
            {
                copy.Enemies = new PlayerState[this.Enemies.Length];
                for (int i = 0; i < this.Enemies.Length; i++)
                    copy.Enemies[i] = (this.DeepCopyPlayerState(this.Enemies[i]));
            }

            // Board Node
            if (this.BoardNodes != null)
            {
                copy.BoardNodes = new BoardNodeData[this.BoardNodes.Length];
                for (int i = 0; i < this.BoardNodes.Length; i++)
                    copy.BoardNodes[i] = this.DeepCopyBoardNodeData(this.BoardNodes[i]);
            }

            // 6. CurrentCombatInstance
            copy.CurrentCombatInstance = this.DeepCopyCombatInstance(this.CurrentCombatInstance);

            return copy;
        }

        private PlayerState DeepCopyPlayerState(PlayerState ps)
        {
            PlayerState copy = ps;
            copy.EntityData = DeepCopyEntityData(ps.EntityData);

            // CosmeticData lists
            if (ps.CosmeticData.AttackActions is not null)
                copy.CosmeticData.AttackActions = new List<Action>(ps.CosmeticData.AttackActions);
            if (ps.CosmeticData.DefendActions is not null)
                copy.CosmeticData.DefendActions = new List<Action>(ps.CosmeticData.DefendActions);
            if (ps.CosmeticData.EntityPalette is not null)
                copy.CosmeticData.EntityPalette = new List<Color>(ps.CosmeticData.EntityPalette);
            if (ps.CosmeticData.BoatPalette is not null)
                copy.CosmeticData.BoatPalette = new List<Color>(ps.CosmeticData.BoatPalette);

            // EnemyData collections
            if (ps.EnemyData.ActionWeights is not null)
                copy.EnemyData.ActionWeights = (int[])ps.EnemyData.ActionWeights.Clone();
            if (ps.EnemyData.LootPool is not null)
                copy.EnemyData.LootPool = new List<ItemDrop>(ps.EnemyData.LootPool);

            return copy;
        }

        private EntityData DeepCopyEntityData(EntityData ed)
        {
            EntityData copy = new(ed);

            copy.Stamps = ed.Stamps != null ? (StampType[])ed.Stamps.Clone() : null;
            copy.OwnedStrorefrontIds = ed.OwnedStrorefrontIds != null ? (int[])ed.OwnedStrorefrontIds.Clone() : null;

            copy.Inventory = ed.Inventory != null ? new List<ItemStats>(ed.Inventory) : new List<ItemStats>();
            copy.ActiveEffects = ed.ActiveEffects != null ? new List<ActiveEffect>(ed.ActiveEffects) : new List<ActiveEffect>();
            copy.Statuses = ed.Statuses != null ? new List<Status>(ed.Statuses) : new List<Status>();

            // Deep-copy class-type EntityBaseStats
            if (ed.EntityStats != null)
            {
                copy.EntityStats = new EntityBaseStats();
                for (int i = 0; i < (int)EntityBaseStats.DieTypes.Count; i++)
                {
                    if (ed.EntityStats.dieConfigs != null && i < ed.EntityStats.dieConfigs.Length && ed.EntityStats.dieConfigs[i] != null)
                    {
                        for (int f = 0; f < 6; f++)
                            copy.EntityStats.dieConfigs[i].SetFace(f, ed.EntityStats.dieConfigs[i].GetFaceValue(f));
                    }
                }
            }

            // Deep-copy class-type EntityStatsModifiers
            if (ed.CurrentStatsModifier != null)
            {
                copy.CurrentStatsModifier = DeepCopyStatsModifiers(ed.CurrentStatsModifier);
            }

            return copy;
        }

        private EntityStatsModifiers DeepCopyStatsModifiers(EntityStatsModifiers esm)
        {
            EntityStatsModifiers copy = new EntityStatsModifiers
            {
                canUseRelocate = esm.canUseRelocate,
                canRenovateOnPass = esm.canRenovateOnPass,
                canUseSpeedDie = esm.canUseSpeedDie,
                redirectOnSpeedDie = esm.redirectOnSpeedDie,
                canGreedOnKill = esm.canGreedOnKill,
                canStealOnPassBy = esm.canStealOnPassBy,
                canInitiateCombatOnPassBy = esm.canInitiateCombatOnPassBy,
                canStopOnStoreOnPassBy = esm.canStopOnStoreOnPassBy,

                deathLossRatio = esm.deathLossRatio,
                rollModifier = esm.rollModifier,
                interestRate = esm.interestRate,
                storeLevelMultModifier = esm.storeLevelMultModifier,

                movementFlatModifier = esm.movementFlatModifier,
                movementMultModifier = esm.movementMultModifier,
                movementTempoScale = esm.movementTempoScale,

                strongMultModifier = esm.strongMultModifier,
                neutralMultModifier = esm.neutralMultModifier,
                resistMultModifier = esm.resistMultModifier,
                strongDefRollShred = esm.strongDefRollShred,
                neutralDefRollShred = esm.neutralDefRollShred,
                resistDefRollShred = esm.resistDefRollShred,

                defenseModifier = esm.defenseModifier,
                lifestealMult = esm.lifestealMult,
                healthRegen = esm.healthRegen,
                maxHealthFlatModifier = esm.maxHealthFlatModifier,
                maxHealthMultModifier = esm.maxHealthMultModifier,

                warpDestinationId = esm.warpDestinationId,
                warpMode = esm.warpMode
            };

            if (esm.dieModifiers != null)
            {
                for (int i = 0; i < copy.dieModifiers.Length && i < esm.dieModifiers.Length; i++)
                {
                    if (esm.dieModifiers[i] != null)
                    {
                        copy.dieModifiers[i] = new DieModifier
                        {
                            finalResultAtkFlatModifier = esm.dieModifiers[i].finalResultAtkFlatModifier,
                            finalResultDefFlatModifier = esm.dieModifiers[i].finalResultDefFlatModifier,
                            finalResultAtkMultModifier = esm.dieModifiers[i].finalResultAtkMultModifier
                        };
                    }
                }
            }

            return copy;
        }

        private BoardNodeData DeepCopyBoardNodeData(BoardNodeData bnd)
        {
            BoardNodeData copy = bnd;
            if (bnd.StorefrontData.Storestock != null)
                copy.StorefrontData.Storestock = (ItemStats[])bnd.StorefrontData.Storestock.Clone();
            return copy;
        }

        private CombatInstance DeepCopyCombatInstance(CombatInstance ci)
        {
            CombatInstance copy = ci;

            copy.CombatSequenceDatas = ci.CombatSequenceDatas != null
                ? new List<CombatInstance.CombatSequenceData>(ci.CombatSequenceDatas)
                : new List<CombatInstance.CombatSequenceData>();

            if (ci.Teams != null)
            {
                copy.Teams = new CombatInstance.TeamSide[ci.Teams.Length];
                for (int i = 0; i < ci.Teams.Length; i++)
                {
                    copy.Teams[i] = ci.Teams[i];
                    if (ci.Teams[i].Fighters != null)
                    {
                        copy.Teams[i].Fighters = new FighterState[ci.Teams[i].Fighters.Length];
                        for (int f = 0; f < ci.Teams[i].Fighters.Length; f++)
                        {
                            FighterState fs = ci.Teams[i].Fighters[f];
                            if (fs.CombatDieRolls != null)
                                fs.CombatDieRolls = (FighterState.CombatDieRoll[])fs.CombatDieRolls.Clone();
                            copy.Teams[i].Fighters[f] = fs;
                        }
                    }
                }
            }

            return copy;
        }
        #endregion
    }

    #region Combat
    /// <summary>
    /// State of an ongoing combat instance
    /// </summary>
    [System.Serializable]
    public struct CombatInstance
    {
        // asdfasdf
        //public string CombatInstanceName;
        public int NodeId; // id of the node this combat takes place in
        public GameplayTest.CombatPhase CombatPhase;
        public GameplayTest.CombatPhase ExpectedPhase;
        //public FighterState[] Fighters;
        public TeamSide[] Teams;
        //public TeamSide LeftSide;
        //public TeamSide RightSide;
        public List<CombatSequenceData> CombatSequenceDatas;

        public int NumberOfPlayers;
        public int NumberOfPlayersActed;
        public int NumberOfEnemies;
        public int PhaseSwapCount;
        //public int WinnerId;
        //public int LoserId;
        
        public CombatInstance(int nodeId, List<PlayerState> leftEntities, List<PlayerState> rightEntities)
        {
            NodeId = nodeId;
            CombatPhase = CombatPhase.EnterCombat;
            ExpectedPhase = CombatPhase.None;

            NumberOfPlayers = 0;
            NumberOfPlayersActed = 0;
            NumberOfEnemies = 0;
            PhaseSwapCount = 0;

            Teams = new TeamSide[2]; // should always be 2 (Left/Right)

            CombatSequenceDatas = new List<CombatSequenceData>();

            SetupTeamFighters(FighterSide.Left, leftEntities);
            SetupTeamFighters(FighterSide.Right, rightEntities);
        }
        
        private void SetupTeamFighters(GameplayTest.FighterSide side, List<PlayerState> entities)
        {
            var s = (int)side;
            Teams[s].FighterSide = side;
            Teams[s].ActionPhase = (Action.ActionPhase) s;

            Teams[s].Fighters = new FighterState[entities.Count];
            for (int i = 0; i < entities.Count; i++)
            {
                Teams[s].Fighters[i] = new FighterState(entities[i]);
                if (entities[i].Id >= 0) NumberOfPlayers++;
                else NumberOfEnemies++;
            }
        }

        public void ResetCombatInstance()
        {
            CombatPhase = GameplayTest.CombatPhase.None;
            //Fighters = new FighterState[0];

            NumberOfPlayers = 0;
            NumberOfEnemies = 0;
            PhaseSwapCount = 0;
        }

        //public FighterState[] FindAllFightersByPhase(Action.ActionPhase phase)
        //{
        //    return Array.FindAll(Fighters, f => f.ActionPhase == phase);
        //}
        public TeamSide FindTeamByPhase(Action.ActionPhase phase)
        {
            return Array.Find(Teams, f => f.ActionPhase == phase);
        }

        [System.Serializable]
        public struct TeamSide
        {
            public GameplayTest.FighterSide FighterSide; // shouldnt change in a CombatInstance
            public Action.ActionPhase ActionPhase;
            public FighterState[] Fighters;

            public void SwapActionPhase()
            {
                if (ActionPhase is Action.ActionPhase.Attack)
                    ActionPhase = Action.ActionPhase.Defend;
                else if (ActionPhase is Action.ActionPhase.Defend)
                    ActionPhase = Action.ActionPhase.Attack;
            }
        }

        /// <summary>
        /// Container that holds data meant for value changes (DMG and Heals) and Combat Cutscenes/Sequences 
        /// </summary>
        [System.Serializable]
        public struct CombatSequenceData
        {
            public int AttackerId;
            public int DefenderId; // may change to multiple
            [Space]
            public TypeAdvantage TypeAdvantage;
            public float DmgTypeMultiplier;
            //public int BaseAttackRoll;
            //public int BaseDefendRoll;
            public int TrueDamageValue;
            public int FinalDamageDealt;
            public int HealingRecieved;
            public bool IsDamageLethal; // the atk kills the defender

            [Header("Reward Info")]
            public int MoneyGain;
            public int ExpGain;
            public ItemStats[] ItemDrops;

            public void CalculateDamage(FighterState attacker, FighterState defender)
            {
                float totalAttackRoll = 0;
                float totalDefendRoll = 0;

                for (int i = 0; i < attacker.CombatDieRolls.Length; i++)
                {
                    totalAttackRoll += attacker.CombatDieRolls[i].FinalDieRoll;
                }

                for (int i = 0; i < defender.CombatDieRolls.Length; i++)
                {
                    totalDefendRoll += defender.CombatDieRolls[i].FinalDieRoll;
                }

                var dmgCalculation = (int)(((totalAttackRoll * 10.0f) * (1.0f - (0.1f * totalDefendRoll))) * DmgTypeMultiplier) + TrueDamageValue;
                if(dmgCalculation < 0 && totalDefendRoll < 10) dmgCalculation = 0; //only heal on Def if roll is super duper high

                Debug.Log($"<color=white>Final DMG = {dmgCalculation}</color>" +
                    $" | <color=orange>[Base DMG: {totalAttackRoll} x 10]</color> x" +
                    $" <color=cyan>[DEF Value: {(1 - (0.1f * totalDefendRoll)) * 100}%]</color> " +
                    //$" (1 - (0.1f x <color=cyan>[DEF Roll: {totalDefendRoll}]</color>)) " +
                    $" x <color=yellow>[Type Mult: {DmgTypeMultiplier}]</color> + [True DMG Value: {TrueDamageValue}]");
                FinalDamageDealt = dmgCalculation;
            }

            public void DetermineTrueDmgValue(EntityData attackerData, EntityData defenderData)
            {
                var trueDmg = (int) (0 - defenderData.CurrentStatsModifier.defenseModifier);
                TrueDamageValue = trueDmg;
            }

            public void DetermineTypeAdvantage(Action.WeaponType attack, Action.WeaponType defend)
            {
                if (attack == defend)
                {
                    TypeAdvantage = TypeAdvantage.Neutral;
                }
                else if ((attack == Action.WeaponType.Melee && defend == Action.WeaponType.Gun)
                       || (attack == Action.WeaponType.Gun && defend == Action.WeaponType.Magic)
                       || (attack == Action.WeaponType.Magic && defend == Action.WeaponType.Melee))
                {
                    TypeAdvantage = TypeAdvantage.Resist;
                }
                else
                {
                    TypeAdvantage = TypeAdvantage.Strong;
                }
            }

            public void DetermineTypeAdvantageMultiplier(EntityData attackerData, EntityData defenderData)
            {
                DmgTypeMultiplier = 1f; // Attacker deals this much times more damage
                switch (TypeAdvantage)
                {
                    case TypeAdvantage.Strong:
                        DmgTypeMultiplier = 2f;
                        DmgTypeMultiplier += attackerData.CurrentStatsModifier.strongMultModifier
                                     - defenderData.CurrentStatsModifier.resistMultModifier;
                        break;
                    case TypeAdvantage.Resist:
                        DmgTypeMultiplier = 1f;
                        DmgTypeMultiplier += attackerData.CurrentStatsModifier.resistMultModifier
                                     - defenderData.CurrentStatsModifier.strongMultModifier;
                        break;
                    default: // Neutral
                        DmgTypeMultiplier = 1.5f;
                        DmgTypeMultiplier += attackerData.CurrentStatsModifier.neutralMultModifier
                                     - defenderData.CurrentStatsModifier.neutralMultModifier;
                        break;
                }
            }
        }


        public enum TypeAdvantage
        {
            Resist,
            Neutral,
            Strong
        }

        //public float DetermineTypeAdvantageMultiplier(TypeAdvantage dmgTypeAdv, EntityData attacker, EntityData defender)
        //{
        //    float dmgTypeMult = 1f; // Attacker deals this much times more damage
        //    switch (dmgTypeAdv)
        //    {
        //        case TypeAdvantage.Strong:
        //            dmgTypeMult = 2f;
        //            dmgTypeMult += attacker.CurrentStatsModifier.strongMultModifier 
        //                         - defender.CurrentStatsModifier.resistMultModifier;
        //            break;
        //        case TypeAdvantage.Resist:
        //            dmgTypeMult = 1f;
        //            dmgTypeMult += attacker.CurrentStatsModifier.resistMultModifier
        //                         - defender.CurrentStatsModifier.strongMultModifier;
        //            break;
        //        default: // Neutral
        //            dmgTypeMult = 1.5f;
        //            dmgTypeMult += attacker.CurrentStatsModifier.neutralMultModifier 
        //                         - defender.CurrentStatsModifier.neutralMultModifier;
        //            break;
        //    }

        //    return dmgTypeMult;
        //}
    }

    [System.Serializable]
    public struct FighterState
    {
        [SerializeField] public string _name;
        public int EntityId;
        //public GameplayTest.FighterSide FighterSide; // shouldnt change in a CombatInstance
        public GameplayTest.FighterPhase FighterPhase;
        //public Action.ActionPhase ActionPhase;

        [Header("Selected Action Info")]
        public int SelectedActionId; // 1 = Left, 2 = Up, 3 = Right
        public int WeaponActionId; // for the animator to know what to play
        //public EntityBaseStats.DieTypes ActionType;
        public Action.WeaponType DieType;
        [Space]
        //[Range(0, 5)] public int[] DieFaceNumber; // [0] to [5]
        //public int[] BaseDieRoll; // Base number of that die face
        //public int[] FinalDieRoll; // Final die number value after all modifiers are applied
        public CombatDieRoll[] CombatDieRolls;

        public FighterState(int id)
        {
            _name = $"ID: {id}";
            EntityId = id;
            //FighterSide = side;
            FighterPhase = FighterPhase.ActionSelect;
            //ActionPhase = actionPhase;

            SelectedActionId = -1;
            WeaponActionId = -1;
            DieType = Action.WeaponType.None;
            //DieFaceNumber = new int[1];
            //BaseDieRoll = new int[1];
            //FinalDieRoll = new int[1];

            CombatDieRolls = new CombatDieRoll[1];
        }
        
        public FighterState(PlayerState ps)
        {
            _name = $"{ps.PlayerName}";
            EntityId = ps.Id;
            FighterPhase = FighterPhase.ActionSelect;

            SelectedActionId = -1;
            WeaponActionId = -1;
            DieType = Action.WeaponType.None;

            CombatDieRolls = new CombatDieRoll[1];
        }

        public void ResetSelectedAction()
        {
            SelectedActionId = -1;
            WeaponActionId = -1;
            DieType = Action.WeaponType.None;

            //DieFaceNumber = new int[1];
            //BaseDieRoll = new int[1];
            //FinalDieRoll = new int[1];

            CombatDieRolls = new CombatDieRoll[1];
        }

        [System.Serializable]
        public struct CombatDieRoll
        {
            [Range(0, 5)] public int DieFaceNumber; // [0] to [5]
            public int BaseDieRoll; // Base number of that die face
            public int FinalDieRoll; // Final die number value after all modifiers are applied
        }
    }
    #endregion Combat

    [System.Serializable]
    public struct PlayerState // : IEntityState
    {
        public string PlayerName;
        public int OwnerClientId; // -1 for non-players
        public int Id;
        public EntityData EntityData; // { get; set; }
        public CosmeticData CosmeticData; // { get; set; }
        public EnemyData EnemyData; // { get; set; 
        public PlayerState(PlayerState ps) // Enemy
        {
            OwnerClientId = ps.OwnerClientId;
            Id = ps.Id;
            PlayerName = ps.PlayerName;
            EntityData = new EntityData(ps.EntityData);
            CosmeticData = new CosmeticData(ps.CosmeticData);

            if(ps.EntityData.EntityType is EntityType.Player)
            {
                EnemyData = new EnemyData(ps.EnemyData);
            }
            else
                EnemyData = new EnemyData(ps.EnemyData);
        }
        /*
        public PlayerState(int id, PlayerColorPalettePreset palettePreset)
        {
            Id = id;
            PlayerName = palettePreset.presetName;
            EntityData = new EntityData(id, palettePreset);
            EnemyData = new();
        }
        */
        public PlayerState(int clientId, int id, PlayerCosmeticManager pcm)
        {
            OwnerClientId = clientId;
            Id = id;
            PlayerName = pcm.playerName;
            EntityData = new EntityData(id, pcm);
            CosmeticData = new CosmeticData(pcm);

            EnemyData = new();
            EnemyData.ActionWeights = new int[3];
            EnemyData.LootPool = new();
        }
    }

    [System.Serializable]
    public struct CosmeticData
    {
        //public RuntimeAnimatorController CombatAnimatorController; // turn to int
        public int CombatAnimatorControllerId; // turn to int
        public List<Action> AttackActions;
        public List<Action> DefendActions;

        public List<Color> EntityPalette;
        public List<Color> BoatPalette;

        public CosmeticData(CosmeticData cd)
        {
            CombatAnimatorControllerId = cd.CombatAnimatorControllerId;
            AttackActions = new List<Action>(cd.AttackActions);
            DefendActions = new List<Action>(cd.DefendActions);

            EntityPalette = new List<Color>(cd.EntityPalette);
            BoatPalette = new List<Color>(cd.BoatPalette);
        }

        public CosmeticData(PlayerCosmeticManager pcm)
        {
            CombatAnimatorControllerId = pcm.CombatAnimatorControllerId;
            AttackActions = new List<Action>(pcm.AttackActions);
            DefendActions = new List<Action>(pcm.DefendActions);

            EntityPalette = new List<Color>(pcm.baggieColorPalette);
            BoatPalette = new List<Color>(pcm.boatColorPalette);
        }
    }

    /// <summary>
    /// Holds information on Enemy Entities specifically. Should be unused for Players.
    /// </summary>
    [System.Serializable]
    public struct EnemyData
    {
        public int SpawnWeight; // how much more likely this Enemy will appear compared to the rest 

        public CombatBehavior BehaviorStyle;
        public int[] ActionWeights; // Index 0 = Melee, 1 = Gun, 2 = Magic
        [Header("Rewards")]
        public int BaseMoneyGain; // should ususally be 0 unless Rarified TM
        public int BaseExpGain;
        public List<ItemDrop> LootPool;

        public EnemyData(EnemyData wd)
        {
            SpawnWeight = wd.SpawnWeight;

            BehaviorStyle = wd.BehaviorStyle;
            ActionWeights = new int[3];
            wd.ActionWeights.CopyTo(ActionWeights, 0);

            BaseMoneyGain = wd.BaseMoneyGain;
            BaseExpGain = wd.BaseExpGain;
            //ActionWeights = new List<int>(wd.ActionWeights);
            LootPool = new List<ItemDrop>(wd.LootPool);
        }

        public enum CombatBehavior
        {
            Simple,
            Learner,
            Smart,
            Reactive,
            Cheat
        }

        public int DecideActionByBehavior(System.Random rng)//FighterState fs)
        {
            // fs is the opponent it is against
            var actionId = 0;
            switch (BehaviorStyle)
            {
                case CombatBehavior.Simple:
                    actionId = SimpleBehavior(rng);
                    break;
                case CombatBehavior.Learner:

                    break;
                case CombatBehavior.Smart:

                    break;
                case CombatBehavior.Reactive:

                    break;
                case CombatBehavior.Cheat:

                    break;
            }

            return actionId;
        }

        private int SimpleBehavior(System.Random rng)
        {
            var weightTotal = 0;
            foreach (var value in ActionWeights)
            {
                weightTotal += value;
            }

            var rngNumber = rng.Next(0, weightTotal);
            Debug.Log($"SimpleBehavior - {(Action.ActionPhase)rngNumber} | RNG Number = {rngNumber} | WeightTotal = {weightTotal}");

            //int selectedEnemyId = -1;
            for (int i = 0; i < ActionWeights.Length; i++)
            {
                if (rngNumber <= ActionWeights[i])
                {
                    return i;
                }
                else
                    rngNumber -= ActionWeights[i];
            }

            return 0; // 
        }
    }
    [System.Serializable]
    public struct ItemDrop
    {
        public ItemStats Item;
        public int Weight;
    }

    // Change into a class instead of struct?
    [System.Serializable]
    public struct EntityData
    {
        public string EntityName; // may be unneeded
        //public int Id;
        public EntityType EntityType;
        public bool IsEnemy; // remove this later

        public Color MainColor; // idk man

        [Header("Score Stats")]
        public int Money; // originally 'heldPoints'
        public int Health;
        public int BaseMaxHealth;
        public int MaxHealth;
        public StampType[] Stamps;
        public List<ItemStats> Inventory;

        [Header("Overworld Info")] // NEW
        public int OccupiedNodeId;     // Node player is currently on
        public int InitialNodeId; // Node player's initial node at the start of the turn
        public int PreviousNodeId;     // Node player just walked on last turn. They can't go back this way.
        //public List<int> TraveledNodeIds; // Tracks the nodes the player has gone to

        [Header("Storefront Info")]
        [Range(1, 10)] public int InventoryLimit; // Default = 8
        [Range(0, 6)] public int StoreCount; // Defaults - 2P = 8, 3P = 6, 4P = 4,
        public int StorestockTotal;
        //public List<StoreManager> OwnedStores;
        public int[] OwnedStrorefrontIds;

        [Header("Augment/Die Info")]
        [Range(1, 99)] public int Level; // Default = 1
        public int Experience; // Default = 0
        public int ExpThreshold;// Default = 100, originally 'levelThreshold'
        public int UnspentSP; // originally 'unspentLevelUpPoints'

        public EntityBaseStats EntityStats;
        public EntityStatsModifiers CurrentStatsModifier;
        public List<ActiveEffect> ActiveEffects; // Item Buffs/Debuffs
        public List<Status> Statuses; // originally 'currentStates'

        //[Header("Combat Actions")]
        //public List<Action> attackActions;
        //public List<Action> defendActions;

        //[Header("Cosmetic")]
        //public List<Color> EntityPalette;
        //public List<Color> BoatPalette;

        public DieConfig StrDie => EntityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Strength];
        public DieConfig DexDie => EntityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Dex];
        public DieConfig IntDie => EntityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Int];
        public DieConfig SpdDie => EntityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Speed];

        public EntityData(EntityData ed)
        {
            EntityName = ed.EntityName;

            MainColor = ed.MainColor;
            //EntityPalette = ed.EntityPalette;
            //BoatPalette = ed.BoatPalette;

            //

            Statuses = new List<Status>(ed.Statuses.ToList());
            ActiveEffects = new List<ActiveEffect>(ed.ActiveEffects.ToList());
            EntityType = ed.EntityType;
            IsEnemy = ed.IsEnemy;

            Money = ed.Money;
            Health = ed.Health;
            MaxHealth = ed.MaxHealth;
            BaseMaxHealth = MaxHealth;

            Stamps = ed.Stamps;
            Inventory = new List<ItemStats>(ed.Inventory.ToList());

            OccupiedNodeId = ed.OccupiedNodeId;
            InitialNodeId = ed.InitialNodeId;
            PreviousNodeId = ed.PreviousNodeId;

            InventoryLimit = ed.InventoryLimit;
            StoreCount = ed.StoreCount;
            StorestockTotal = ed.StorestockTotal;
            //OwnedStores = ed.OwnedStores;
            OwnedStrorefrontIds = ed.OwnedStrorefrontIds;

            Level = ed.Level;
            Experience = ed.Experience;
            ExpThreshold = ed.ExpThreshold;
            UnspentSP = ed.UnspentSP;

            EntityStats = ed.EntityStats;
            CurrentStatsModifier = ed.CurrentStatsModifier;
        }
        /*
        public EntityData(int id, PlayerColorPalettePreset palettePreset)
        {
            //Id = id;
            EntityName = palettePreset.presetName;

            MainColor = palettePreset.mainColor;
            EntityPalette = palettePreset.baggieColorPalette;
            BoatPalette = palettePreset.boatColorPalette;
            
            //

            Statuses = new();
            ActiveEffects = new();
            EntityType = EntityType.Player;
            IsEnemy = false;

            Money = 1000;
            Health = 75;
            MaxHealth = 75;
            BaseMaxHealth = MaxHealth;

            Stamps = new StampType[4];
            Inventory = new();

            OccupiedNodeId = -1;
            InitialNodeId = -1;
            PreviousNodeId = -1;

            InventoryLimit = 8;
            StoreCount = 0;
            StorestockTotal = 0;
            //OwnedStores = new();
            OwnedStrorefrontIds = new int[0];

            Level = 1;
            Experience = 0;
            ExpThreshold = 100;
            UnspentSP = 0;

            EntityStats = new();
            CurrentStatsModifier = new();
            //SetDefaultData();
        }
        */
        public EntityData(int id, PlayerCosmeticManager pcm)
        {
            //Id = id;
            EntityName = pcm.playerName;

            MainColor = pcm.playerColor;
            //EntityPalette = pcm.baggieColorPalette;
            //BoatPalette = pcm.boatColorPalette;

            //

            Statuses = new();
            ActiveEffects = new();
            EntityType = EntityType.Player;
            IsEnemy = false;

            Money = 1000;
            Health = 75;
            MaxHealth = 75;
            BaseMaxHealth = MaxHealth;

            Stamps = new StampType[4];
            Inventory = new();

            OccupiedNodeId = -1;
            InitialNodeId = -1;
            PreviousNodeId = -1;

            InventoryLimit = 8;
            StoreCount = 0;
            StorestockTotal = 0;
            //OwnedStores = new();
            OwnedStrorefrontIds = new int[0];

            Level = 1;
            Experience = 0;
            ExpThreshold = 100;
            UnspentSP = 0;

            EntityStats = new();
            CurrentStatsModifier = new();
            //SetDefaultData();
        }

        public void TryAddStatus(Status s)
        {
            if (!Statuses.Contains(s))
            {
                Statuses.Add(s);
            }
        }

        public DieConfig GetDie(Action.WeaponType type)
        {
            switch (type)
            {
                case Action.WeaponType.Melee:
                    return StrDie;
                case Action.WeaponType.Gun:
                    return DexDie;
                case Action.WeaponType.Magic:
                    return IntDie;
                case Action.WeaponType.Speed:
                    return SpdDie;
                default:
                    Debug.Log($"Cannot find Die Type {type}, defaulting to StrDie");
                    return StrDie;
            }
        }
        public void AddStamp(StampType newStamp)
        {
            //var index = Array.FindIndex(Stamps, s => s == StampType.None);
            //StampType[] newStamps = (StampType[])Stamps.Clone();

            var newStamps = new StampType[Stamps.Length];
            //Array.Copy(Stamps, newStamps, Stamps.Length);
            for (int i = 0; i < Stamps.Length; i++)
            {
                newStamps[i] = Stamps[i];
            }

            var index = (int) newStamp - 1;
            newStamps[index] = newStamp;

            Stamps = newStamps;
        }

        public int GetStampCount()
        {
            var count = 0;

            for (int i = 0; i < Stamps.Length; i++)
            {
                if(Stamps[i] is not StampType.None) count++;
            }

            return count;
        }

        public bool CanLevelUp()
        {
            ExpThreshold = LevelUpFormula();
            
            if (Experience >= ExpThreshold)
            {
                Debug.Log("Passed threshold of " + ExpThreshold);
                //levelThreshold = (RenownLevel * 100) * (Mathf.Pow(1.15f, RenownLevel - 1)); // update the new threshold again
                return true; // Allows the level up screen when ready on the player's turn.
            }
            else
            {
                return false;
            }
        }

        public int LevelUpFormula()
        {
            // 100, 230, 396, 608, 874... Every level costs around 30% more (should be tuned in testing).
            return (int)((Level * 100) * (Mathf.Pow(1.15f, Level - 1)));
        }
        #region 'Stat Mod' Function
        /// <summary>
        /// Tick down active effects by one turn and recalculate this player's stat modifiers
        /// </summary>
        public void UpdateStatModifiers()
        {
            TickDownActiveEffects();
            RefreshStatModifiers();
        }

        public void UpdateStatModifier(ActiveEffect effect)
        {
            TickDownActiveEffect(effect);
            RefreshStatModifiers();
        }

        public void RefreshStatModifiers()
        {
            CurrentStatsModifier = new EntityStatsModifiers();

            foreach (var item in ActiveEffects)
            {
                CurrentStatsModifier = item.OriginalItem.ApplyStatModChanges(CurrentStatsModifier, item.OriginalItem.Duration - item.TurnsRemaining);
            }

            //m_RefreshedActiveEffects.RaiseEvent(this);
        }
        public void TickDownActiveEffects()
        {
            for (int i = 0; i < ActiveEffects.Count; i++)
            {
                ActiveEffects[i].TurnsRemaining--;

                if ((ActiveEffects[i].TurnsRemaining < 1) && !ActiveEffects[i].IsPermanent)
                {
                    ActiveEffects.RemoveAt(i);
                    i--;
                }
            }
        }
        public void TickDownActiveEffect(ActiveEffect effect)
        {
            var effectIndex = ActiveEffects.FindIndex(activeEffect => activeEffect.OriginalItem == effect.OriginalItem);
            if (effectIndex != -1)
            {
                ActiveEffects[effectIndex].TurnsRemaining--;

                if (ActiveEffects[effectIndex].TurnsRemaining < 1 && !ActiveEffects[effectIndex].IsPermanent)
                {
                    ActiveEffects.RemoveAt(effectIndex);
                }
            }
            else
            {
                Debug.Log("Effect not found!");
            }
        }
        public void ApplyItemEffectsOnTurnStart()
        {
            // Regenerate health from active effects.
            MaxHealth = BaseMaxHealth * CurrentStatsModifier.maxHealthMultModifier + CurrentStatsModifier.maxHealthFlatModifier;
            Health = Mathf.Min(MaxHealth, Health + CurrentStatsModifier.healthRegen);

            if (Health < 1)
            {
                Health = 1;
            }

            //m_UpdatePlayerScore.RaiseEvent(p.id);

            // Warp player to specified destination.
            if (CurrentStatsModifier.warpDestinationId != -1)
            {
                //WarpToMapNode(p, p.currentStatsModifier.warpDestination);
                //expectedPhase = GamePhase.InitialTurnMenu;
                //m_WarpByItem.RaiseEvent(p.CurrentStatsModifier.warpDestination);
            }
        }

        public void RemoveItemEffectOnUse(HashSet<string> itemNames)
        {
            List<ActiveEffect> effectsToRemove = new List<ActiveEffect>();

            foreach (var effect in ActiveEffects)
            {
                if (itemNames.Contains(effect.OriginalItem.itemName))
                {
                    Debug.Log(effect.OriginalItem.name + "'s effect is removed!");
                    effectsToRemove.Add(effect);
                }
            }

            ActiveEffects.RemoveAll(effect => effectsToRemove.Contains(effect));
            RefreshStatModifiers();
        }

        /// <summary>
        /// Add a specified item to this player's list of active stat modifier effects
        /// </summary>
        /// <param name="duration"></param>
        /// <param name="item"></param>
        public void AddItemToActiveEffects(int duration, ItemStats item)
        {

            var sameEffect = ActiveEffects.Find(activeEffect => activeEffect.OriginalItem == item);

            // Refresh effect if same item has been used before. Otherwise, add new effect.
            if (sameEffect != null && !item.CanStack)
            {
                sameEffect.TurnsRemaining = duration;
            }
            else
            {
                ActiveEffects.Add(new ActiveEffect
                {
                    OriginalItem = item,
                    TurnsRemaining = duration,
                    IsPermanent = item.IsPermanent,
                    ClearAfterCombat = item.ClearAfterCombat,
                });
            }
        }

    }

    [System.Serializable]
    public class ActiveEffect
    {
        public ItemStats OriginalItem;
        public int TurnsRemaining;
        public bool IsPermanent;
        public bool ClearAfterCombat;
    }
    #endregion 'Stat Mod' Region

    // Player statuses
    public enum Status
    {
        Alive,
        Dead,
        Fighting,
        FightingParty,
        InsideVendor,
        Invulernable,
        DeathsRow,
    }

    public enum EntityType
    {
        Player,
        CPU,
        Enemy
    }

    //
}