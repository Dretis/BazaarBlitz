using Core.Events;
using FishNet.CodeGenerating;
using FishNet.Serializing;
using System.Collections.Generic;
using UnityEngine;

namespace Core
{
    [UseGlobalCustomSerializer]
    public static class GameStateSerializer
    {
        public static void WriteGameState(this Writer writer, GameState state)
        {
            writer.WriteGameplayRules(state.GameRuleset);

            // Turn Phase Metadata
            writer.WriteUInt16((ushort)state.Round);
            writer.WriteSingle(state.AveragePlayerLevel);
            writer.WriteUInt8Unpacked((byte)state.GamePhase);
            writer.WriteUInt8Unpacked((byte)state.LastGamePhase);
            writer.WriteUInt8Unpacked((byte)state.ExpectedPhase);

            writer.WriteUInt8Unpacked((byte)state.MoveDieRoll);
            writer.WriteUInt8Unpacked((byte)state.MovementLeft);
            writer.WriteUInt8Unpacked((byte)state.CurrPlayerId);
            writer.WriteInt32(state.WantedNodeId);
            writer.WriteInt32(state.SelectedBoardNodeId);

            // Pack Booleans & Flags
            bool hasUsedItem = (state.UsedItem is not null);
            bool inCombat = state.GamePhase == GameplayTest.GamePhase.CombatTime; // Adjust if you have multiple combat phases

            byte flags = 0;
            if (state.CurrentPlayerHasUsedItem) flags |= 1 << 0;
            if (state.UsingSpeedDieToMove) flags |= 1 << 1;
            if (hasUsedItem) flags |= 1 << 2;
            if (inCombat) flags |= 1 << 3;
            writer.WriteUInt8Unpacked(flags);

            // Optional Item ID 
            if (hasUsedItem)
                writer.WriteInt32(state.UsedItem.Id);

            // Traveled Nodes
            byte traveledCount = (byte)(state.TraveledNodeIds?.Count ?? 0);
            writer.WriteUInt8Unpacked(traveledCount);
            for (int i = 0; i < traveledCount; i++)
                writer.WriteInt32(state.TraveledNodeIds[i]);

            // Entities
            byte playerCount = (byte)(state.Players?.Length ?? 0);
            writer.WriteUInt8Unpacked(playerCount);
            for (int i = 0; i < playerCount; i++)
                writer.WritePlayerState(state.Players[i]);

            byte enemyCount = (byte)(state.Enemies?.Length ?? 0);
            writer.WriteUInt8Unpacked(enemyCount);
            for (int i = 0; i < enemyCount; i++)
                writer.WritePlayerState(state.Enemies[i]);

            // Board Node
            ushort nodeCount = (ushort)(state.BoardNodes?.Length ?? 0);
            writer.WriteUInt16(nodeCount);
            for (int i = 0; i < nodeCount; i++)
                writer.WriteBoardNodeData(state.BoardNodes[i]);

            // Conditional Combat Instance
            if (inCombat)
                writer.WriteCombatInstance(state.CurrentCombatInstance);
        }

        public static GameState ReadGameState(this Reader reader)
        {
            GameState state = new GameState();

            state.GameRuleset = reader.ReadGameplayRules();
            // Turn Phase Metadata
            state.Round = reader.ReadUInt16();
            state.AveragePlayerLevel = reader.ReadSingle();
            state.GamePhase = (GameplayTest.GamePhase)reader.ReadUInt8Unpacked();
            state.LastGamePhase = (GameplayTest.GamePhase)reader.ReadUInt8Unpacked();
            state.ExpectedPhase = (GameplayTest.GamePhase)reader.ReadUInt8Unpacked();

            state.MoveDieRoll = reader.ReadUInt8Unpacked();
            state.MovementLeft = reader.ReadUInt8Unpacked();
            state.CurrPlayerId = reader.ReadUInt8Unpacked();
            state.WantedNodeId = reader.ReadInt32();
            state.SelectedBoardNodeId = reader.ReadInt32();

            // Unpack Flags
            byte flags = reader.ReadUInt8Unpacked();
            state.CurrentPlayerHasUsedItem = (flags & (1 << 0)) != 0;
            state.UsingSpeedDieToMove = (flags & (1 << 1)) != 0;
            bool hasUsedItem = (flags & (1 << 2)) != 0;
            bool inCombat = (flags & (1 << 3)) != 0;

            // Lookup item
            if (hasUsedItem)
            {
                int itemId = reader.ReadInt32();
                state.UsedItem = ItemStatsDatabase.GetItem(itemId);
            }

            // Traveled Nodes
            byte traveledCount = reader.ReadUInt8Unpacked();
            state.TraveledNodeIds = new List<int>(traveledCount);
            for (int i = 0; i < traveledCount; i++)
                state.TraveledNodeIds.Add(reader.ReadInt32());

            // Entities
            byte playerCount = reader.ReadUInt8Unpacked();
            state.Players = new PlayerState[playerCount];
            for (int i = 0; i < playerCount; i++)
                state.Players[i] = reader.ReadPlayerState();

            byte enemyCount = reader.ReadUInt8Unpacked();
            state.Enemies = new PlayerState[enemyCount];
            for (int i = 0; i < enemyCount; i++)
                state.Enemies[i] = reader.ReadPlayerState();

            // Board Nodes
            ushort nodeCount = reader.ReadUInt16();
            state.BoardNodes = new BoardNodeData[nodeCount];
            for (int i = 0; i < nodeCount; i++)
                state.BoardNodes[i] = reader.ReadBoardNodeData();

            // Conditional Combat Instance
            if (inCombat)
                state.CurrentCombatInstance = reader.ReadCombatInstance();

            return state;
        }
        #region PlayerState
        public static void WritePlayerState(this Writer writer, PlayerState value)
        {
            writer.WriteString(value.PlayerName);
            writer.WriteInt32(value.Id);
            writer.WriteEntityData(value.EntityData);

            bool isPlayer = value.EntityData.EntityType == EntityType.Player || value.EntityData.EntityType == EntityType.CPU;
            writer.WriteBoolean(isPlayer);

            if (isPlayer)
                writer.WriteCosmeticData(value.CosmeticData);
            else
                writer.WriteEnemyData(value.EnemyData);
        }

        public static PlayerState ReadPlayerState(this Reader reader)
        {
            PlayerState ps = new PlayerState
            {
                PlayerName = reader.ReadStringAllocated(),
                Id = reader.ReadInt32(),
                EntityData = reader.ReadEntityData()
            };

            bool isPlayer = reader.ReadBoolean();
            if (isPlayer)
                ps.CosmeticData = reader.ReadCosmeticData();
            else
                ps.EnemyData = reader.ReadEnemyData();

            return ps;
        }
        #endregion

        #region EntityData
        public static void WriteEntityData(this Writer writer, EntityData value)
        {
            writer.WriteString(value.EntityName);
            writer.WriteUInt8Unpacked((byte)value.EntityType);
            writer.WriteBoolean(value.IsEnemy);
            writer.WriteColor(value.MainColor);

            // Score & Health
            writer.WriteInt32(value.Money);
            writer.WriteInt32(value.Health);
            writer.WriteInt32(value.BaseMaxHealth);
            writer.WriteInt32(value.MaxHealth);

            // Stamps (Fixed length 4)
            byte stampCount = (byte)(value.Stamps?.Length ?? 0);
            writer.WriteUInt8Unpacked(stampCount);
            for (int i = 0; i < stampCount; i++)
                writer.WriteUInt8Unpacked((byte)value.Stamps[i]);

            // Inventory
            byte invCount = (byte)(value.Inventory?.Count ?? 0);
            writer.WriteUInt8Unpacked(invCount);
            for (int i = 0; i < invCount; i++)
                writer.WriteInt32(value.Inventory[i] != null ? value.Inventory[i].Id : -1);

            // Overworld & Stores
            writer.WriteInt32(value.OccupiedNodeId);
            writer.WriteInt32(value.InitialNodeId);
            writer.WriteInt32(value.PreviousNodeId);
            writer.WriteUInt8Unpacked((byte)value.InventoryLimit);
            writer.WriteUInt8Unpacked((byte)value.StoreCount);
            writer.WriteInt32(value.StorestockTotal);

            byte storeCount = (byte)(value.OwnedStrorefrontIds?.Length ?? 0);
            writer.WriteUInt8Unpacked(storeCount);
            for (int i = 0; i < storeCount; i++)
                writer.WriteInt32(value.OwnedStrorefrontIds[i]);

            // Leveling & Stats
            writer.WriteUInt8Unpacked((byte)value.Level);
            writer.WriteInt32(value.Experience);
            writer.WriteInt32(value.ExpThreshold);
            writer.WriteInt32(value.UnspentSP);

            writer.WriteEntityBaseStats(value.EntityStats);
            writer.WriteEntityStatsModifiers(value.CurrentStatsModifier);

            // Active Effects -> Write Item ID + TurnsRemaining
            byte effectCount = (byte)(value.ActiveEffects?.Count ?? 0);
            writer.WriteUInt8Unpacked(effectCount);
            for (int i = 0; i < effectCount; i++)
            {
                var eff = value.ActiveEffects[i];
                writer.WriteInt32(eff.OriginalItem != null ? eff.OriginalItem.Id : -1);
                writer.WriteInt16((short)eff.TurnsRemaining);
                writer.WriteBoolean(eff.IsPermanent);
                writer.WriteBoolean(eff.ClearAfterCombat);
            }

            // Statuses
            byte statusCount = (byte)(value.Statuses?.Count ?? 0);
            writer.WriteUInt8Unpacked(statusCount);
            for (int i = 0; i < statusCount; i++)
                writer.WriteUInt8Unpacked((byte)value.Statuses[i]);
        }

        public static EntityData ReadEntityData(this Reader reader)
        {
            EntityData ed = new EntityData();
            ed.EntityName = reader.ReadStringAllocated();
            ed.EntityType = (EntityType)reader.ReadUInt8Unpacked();
            ed.IsEnemy = reader.ReadBoolean();
            ed.MainColor = reader.ReadColor();

            ed.Money = reader.ReadInt32();
            ed.Health = reader.ReadInt32();
            ed.BaseMaxHealth = reader.ReadInt32();
            ed.MaxHealth = reader.ReadInt32();

            byte stampCount = reader.ReadUInt8Unpacked();
            ed.Stamps = new StampType[stampCount];
            for (int i = 0; i < stampCount; i++)
                ed.Stamps[i] = (StampType)reader.ReadUInt8Unpacked();

            // Reconstruct Inventory from local ItemDatabase
            byte invCount = reader.ReadUInt8Unpacked();
            ed.Inventory = new List<ItemStats>(invCount);
            for (int i = 0; i < invCount; i++)
            {
                int itemId = reader.ReadInt32();
                if (itemId != -1)
                    ed.Inventory.Add(ItemStatsDatabase.GetItem(itemId));
            }

            ed.OccupiedNodeId = reader.ReadInt32();
            ed.InitialNodeId = reader.ReadInt32();
            ed.PreviousNodeId = reader.ReadInt32();
            ed.InventoryLimit = reader.ReadUInt8Unpacked();
            ed.StoreCount = reader.ReadUInt8Unpacked();
            ed.StorestockTotal = reader.ReadInt32();

            byte storeCount = reader.ReadUInt8Unpacked();
            ed.OwnedStrorefrontIds = new int[storeCount];
            for (int i = 0; i < storeCount; i++)
                ed.OwnedStrorefrontIds[i] = reader.ReadInt32();

            ed.Level = reader.ReadUInt8Unpacked();
            ed.Experience = reader.ReadInt32();
            ed.ExpThreshold = reader.ReadInt32();
            ed.UnspentSP = reader.ReadInt32();

            ed.EntityStats = reader.ReadEntityBaseStats();
            ed.CurrentStatsModifier = reader.ReadEntityStatsModifiers();


            // Reconstruct ActiveEffects
            byte effectCount = reader.ReadUInt8Unpacked();
            ed.ActiveEffects = new List<ActiveEffect>(effectCount);
            for (int i = 0; i < effectCount; i++)
            {
                int itemId = reader.ReadInt32();
                ed.ActiveEffects.Add(new ActiveEffect
                {
                    OriginalItem = itemId != -1 ? ItemStatsDatabase.GetItem(itemId) : null,
                    TurnsRemaining = reader.ReadInt16(),
                    IsPermanent = reader.ReadBoolean(),
                    ClearAfterCombat = reader.ReadBoolean()
                });
            }

            byte statusCount = reader.ReadUInt8Unpacked();
            ed.Statuses = new List<Status>(statusCount);
            for (int i = 0; i < statusCount; i++)
                ed.Statuses.Add((Status)reader.ReadUInt8Unpacked());

            return ed;
        }
        #endregion

        #region CosmeticData
        public static void WriteCosmeticData(this Writer writer, CosmeticData value)
        {
            writer.WriteInt32(value.CombatAnimatorControllerId);

            // Actions
            byte atkCount = (byte)(value.AttackActions?.Count ?? 0);
            writer.WriteUInt8Unpacked(atkCount);
            for (int i = 0; i < atkCount; i++)
                writer.WriteInt32(value.AttackActions[i] != null ? value.AttackActions[i].Id : -1);

            byte defCount = (byte)(value.DefendActions?.Count ?? 0);
            writer.WriteUInt8Unpacked(defCount);
            for (int i = 0; i < defCount; i++)
                writer.WriteInt32(value.DefendActions[i] != null ? value.DefendActions[i].Id : -1);

            // Palettes
            byte entColorCount = (byte)(value.EntityPalette?.Count ?? 0);
            writer.WriteUInt8Unpacked(entColorCount);
            for (int i = 0; i < entColorCount; i++)
                writer.WriteColor32(value.EntityPalette[i]);

            byte boatColorCount = (byte)(value.BoatPalette?.Count ?? 0);
            writer.WriteUInt8Unpacked(boatColorCount);
            for (int i = 0; i < boatColorCount; i++)
                writer.WriteColor32(value.BoatPalette[i]);
        }

        public static CosmeticData ReadCosmeticData(this Reader reader)
        {
            CosmeticData cd = new CosmeticData();
            cd.CombatAnimatorControllerId = reader.ReadInt32();

            byte atkCount = reader.ReadUInt8Unpacked();
            cd.AttackActions = new List<Action>(atkCount);
            for (int i = 0; i < atkCount; i++)
            {
                int actionId = reader.ReadInt32();
                if (actionId != -1)
                    cd.AttackActions.Add(CombatActionDatabase.GetAttackAction(actionId));
            }

            byte defCount = reader.ReadUInt8Unpacked();
            cd.DefendActions = new List<Action>(defCount);
            for (int i = 0; i < defCount; i++)
            {
                int actionId = reader.ReadInt32();
                if (actionId != -1)
                    cd.DefendActions.Add(CombatActionDatabase.GetDefendAction(actionId));
            }

            byte entColorCount = reader.ReadUInt8Unpacked();
            cd.EntityPalette = new List<Color>(entColorCount);
            for (int i = 0; i < entColorCount; i++)
                cd.EntityPalette.Add(reader.ReadColor32());

            byte boatColorCount = reader.ReadUInt8Unpacked();
            cd.BoatPalette = new List<Color>(boatColorCount);
            for (int i = 0; i < boatColorCount; i++)
                cd.BoatPalette.Add(reader.ReadColor32());

            return cd;
        }
        #endregion

        #region EnemyData

        public static void WriteEnemyData(this Writer writer, EnemyData value)
        {
            writer.WriteInt32(value.SpawnWeight);
            writer.WriteUInt8Unpacked((byte)value.BehaviorStyle);

            // ActionWeights (Usually length 3: Melee, Gun, Magic)
            byte weightCount = (byte)(value.ActionWeights?.Length ?? 0);
            writer.WriteUInt8Unpacked(weightCount);
            for (int i = 0; i < weightCount; i++)
                writer.WriteInt32(value.ActionWeights[i]);

            writer.WriteInt32(value.BaseMoneyGain);
            writer.WriteInt32(value.BaseExpGain);

            // LootPool -> Serialized by ItemStats ID + Weight
            byte lootCount = (byte)(value.LootPool?.Count ?? 0);
            writer.WriteUInt8Unpacked(lootCount);
            for (int i = 0; i < lootCount; i++)
            {
                var drop = value.LootPool[i];
                writer.WriteInt32(drop.Item != null ? drop.Item.Id : -1);
                writer.WriteInt32(drop.Weight);
            }
        }

        public static EnemyData ReadEnemyData(this Reader reader)
        {
            EnemyData ed = new EnemyData();
            ed.SpawnWeight = reader.ReadInt32();
            ed.BehaviorStyle = (EnemyData.CombatBehavior)reader.ReadUInt8Unpacked();

            byte weightCount = reader.ReadUInt8Unpacked();
            ed.ActionWeights = new int[weightCount];
            for (int i = 0; i < weightCount; i++)
                ed.ActionWeights[i] = reader.ReadInt32();

            ed.BaseMoneyGain = reader.ReadInt32();
            ed.BaseExpGain = reader.ReadInt32();

            byte lootCount = reader.ReadUInt8Unpacked();
            ed.LootPool = new List<ItemDrop>(lootCount);
            for (int i = 0; i < lootCount; i++)
            {
                int itemId = reader.ReadInt32();
                int weight = reader.ReadInt32();

                var lootItem = new ItemDrop
                {
                    Item = itemId != -1 ? ItemStatsDatabase.GetItem(itemId) : null,
                    Weight = weight
                };

                ed.LootPool.Add(lootItem);
            }

            return ed;
        }
        #endregion

        #region CombatInstance Serializers

        public static void WriteCombatInstance(this Writer writer, CombatInstance value)
        {
            writer.WriteInt32(value.NodeId);
            writer.WriteUInt8Unpacked((byte)value.CombatPhase);
            writer.WriteUInt8Unpacked((byte)value.ExpectedPhase);

            writer.WriteUInt8Unpacked((byte)value.NumberOfPlayers);
            writer.WriteUInt8Unpacked((byte)value.NumberOfPlayersActed);
            writer.WriteUInt8Unpacked((byte)value.NumberOfEnemies);
            writer.WriteUInt8Unpacked((byte)value.PhaseSwapCount);

            // Teams (Always 2: Left/Right)
            byte teamCount = (byte)(value.Teams?.Length ?? 0);
            writer.WriteUInt8Unpacked(teamCount);
            for (int i = 0; i < teamCount; i++)
                writer.WriteTeamSide(value.Teams[i]);

            // CombatSequenceDatas
            byte seqCount = (byte)(value.CombatSequenceDatas?.Count ?? 0);
            writer.WriteUInt8Unpacked(seqCount);
            for (int i = 0; i < seqCount; i++)
                writer.WriteCombatSequenceData(value.CombatSequenceDatas[i]);
        }

        public static CombatInstance ReadCombatInstance(this Reader reader)
        {
            CombatInstance ci = new CombatInstance();
            ci.NodeId = reader.ReadInt32();
            ci.CombatPhase = (GameplayTest.CombatPhase)reader.ReadUInt8Unpacked();
            ci.ExpectedPhase = (GameplayTest.CombatPhase)reader.ReadUInt8Unpacked();

            ci.NumberOfPlayers = reader.ReadUInt8Unpacked();
            ci.NumberOfPlayersActed = reader.ReadUInt8Unpacked();
            ci.NumberOfEnemies = reader.ReadUInt8Unpacked();
            ci.PhaseSwapCount = reader.ReadUInt8Unpacked();

            byte teamCount = reader.ReadUInt8Unpacked();
            ci.Teams = new CombatInstance.TeamSide[teamCount];
            for (int i = 0; i < teamCount; i++)
                ci.Teams[i] = reader.ReadTeamSide();

            byte seqCount = reader.ReadUInt8Unpacked();
            ci.CombatSequenceDatas = new List<CombatInstance.CombatSequenceData>(seqCount);
            for (int i = 0; i < seqCount; i++)
                ci.CombatSequenceDatas.Add(reader.ReadCombatSequenceData());

            return ci;
        }

        public static void WriteTeamSide(this Writer writer, CombatInstance.TeamSide value)
        {
            writer.WriteUInt8Unpacked((byte)value.FighterSide);
            writer.WriteUInt8Unpacked((byte)value.ActionPhase);

            byte fighterCount = (byte)(value.Fighters?.Length ?? 0);
            writer.WriteUInt8Unpacked(fighterCount);
            for (int i = 0; i < fighterCount; i++)
                writer.WriteFighterState(value.Fighters[i]);
        }

        public static CombatInstance.TeamSide ReadTeamSide(this Reader reader)
        {
            CombatInstance.TeamSide ts = new CombatInstance.TeamSide();
            ts.FighterSide = (GameplayTest.FighterSide)reader.ReadUInt8Unpacked();
            ts.ActionPhase = (Action.ActionPhase)reader.ReadUInt8Unpacked();

            byte fighterCount = reader.ReadUInt8Unpacked();
            ts.Fighters = new FighterState[fighterCount];
            for (int i = 0; i < fighterCount; i++)
                ts.Fighters[i] = reader.ReadFighterState();

            return ts;
        }

        public static void WriteFighterState(this Writer writer, FighterState value)
        {
            writer.WriteString(value._name);
            writer.WriteInt32(value.EntityId);
            writer.WriteUInt8Unpacked((byte)value.FighterPhase);

            writer.WriteUInt8Unpacked((byte)value.SelectedActionId);
            writer.WriteUInt8Unpacked((byte)value.WeaponActionId);
            writer.WriteUInt8Unpacked((byte)value.DieType);

            byte rollCount = (byte)(value.CombatDieRolls?.Length ?? 0);
            writer.WriteUInt8Unpacked(rollCount);
            for (int i = 0; i < rollCount; i++)
            {
                var roll = value.CombatDieRolls[i];
                writer.WriteUInt8Unpacked((byte)roll.DieFaceNumber);
                writer.WriteInt16((short)roll.BaseDieRoll);
                writer.WriteInt16((short)roll.FinalDieRoll);
            }
        }
        public static FighterState ReadFighterState(this Reader reader)
        {
            FighterState fs = new FighterState();
            fs._name = reader.ReadStringAllocated();
            fs.EntityId = reader.ReadInt32();
            fs.FighterPhase = (GameplayTest.FighterPhase)reader.ReadUInt8Unpacked();

            fs.SelectedActionId = reader.ReadUInt8Unpacked();
            fs.WeaponActionId = reader.ReadUInt8Unpacked();
            fs.DieType = (Action.WeaponType)reader.ReadUInt8Unpacked();

            byte rollCount = reader.ReadUInt8Unpacked();
            fs.CombatDieRolls = new FighterState.CombatDieRoll[rollCount];
            for (int i = 0; i < rollCount; i++)
            {
                fs.CombatDieRolls[i] = new FighterState.CombatDieRoll
                {
                    DieFaceNumber = reader.ReadUInt8Unpacked(),
                    BaseDieRoll = reader.ReadInt16(),
                    FinalDieRoll = reader.ReadInt16()
                };
            }
            return fs;
        }
        public static void WriteCombatSequenceData(this Writer writer, CombatInstance.CombatSequenceData value)
        {
            writer.WriteInt32(value.AttackerId);
            writer.WriteInt32(value.DefenderId);

            writer.WriteUInt8Unpacked((byte)value.TypeAdvantage);
            writer.WriteSingle(value.DmgTypeMultiplier);
            writer.WriteInt32(value.TrueDamageValue);
            writer.WriteInt32(value.FinalDamageDealt);
            writer.WriteInt32(value.HealingRecieved);
            writer.WriteBoolean(value.IsDamageLethal);

            writer.WriteInt32(value.MoneyGain);
            writer.WriteInt32(value.ExpGain);

            byte dropCount = (byte)(value.ItemDrops?.Length ?? 0);
            writer.WriteUInt8Unpacked(dropCount);
            for (int i = 0; i < dropCount; i++)
                writer.WriteInt32(value.ItemDrops[i] != null ? value.ItemDrops[i].Id : -1);
        }
        public static CombatInstance.CombatSequenceData ReadCombatSequenceData(this Reader reader)
        {
            CombatInstance.CombatSequenceData csd = new CombatInstance.CombatSequenceData();
            csd.AttackerId = reader.ReadInt32();
            csd.DefenderId = reader.ReadInt32();

            csd.TypeAdvantage = (CombatInstance.TypeAdvantage)reader.ReadUInt8Unpacked();
            csd.DmgTypeMultiplier = reader.ReadSingle();
            csd.TrueDamageValue = reader.ReadInt32();
            csd.FinalDamageDealt = reader.ReadInt32();
            csd.HealingRecieved = reader.ReadInt32();
            csd.IsDamageLethal = reader.ReadBoolean();

            csd.MoneyGain = reader.ReadInt32();
            csd.ExpGain = reader.ReadInt32();

            byte dropCount = reader.ReadUInt8Unpacked();
            csd.ItemDrops = new ItemStats[dropCount];
            for (int i = 0; i < dropCount; i++)
            {
                int itemId = reader.ReadInt32();
                csd.ItemDrops[i] = itemId != -1 ? ItemStatsDatabase.GetItem(itemId) : null;
            }
            return csd;
        }
        #endregion

        #region Entity Stat Serializers

        public static void WriteEntityBaseStats(this Writer writer, EntityBaseStats value)
        {
            const int dieCount = (int)EntityBaseStats.DieTypes.Count;

            for (int i = 0; i < dieCount; i++)
            {
                DieConfig die = value?.dieConfigs != null && i < value.dieConfigs.Length
                    ? value.dieConfigs[i]
                    : null;

                writer.WriteDieConfig(die);
            }
        }

        public static EntityBaseStats ReadEntityBaseStats(this Reader reader)
        {
            // Constructor automatically initializes the 4 DieConfig instances
            EntityBaseStats stats = new EntityBaseStats();
            const int dieCount = (int)EntityBaseStats.DieTypes.Count;

            for (int i = 0; i < dieCount; i++)
            {
                stats.dieConfigs[i] = reader.ReadDieConfig();
            }

            return stats;
        }

        public static void WriteDieConfig(this Writer writer, DieConfig value)
        {
            for (int f = 0; f < 6; f++)
            {
                short faceVal = (short)(value != null ? value.GetFaceValue(f) : f + 1);
                writer.WriteInt16(faceVal);
            }
        }

        public static DieConfig ReadDieConfig(this Reader reader)
        {
            DieConfig die = new DieConfig();
            for (int f = 0; f < 6; f++)
            {
                die.SetFace(f, reader.ReadInt16());
            }
            return die;
        }

        // poop2
        public static void WriteEntityStatsModifiers(this Writer writer, EntityStatsModifiers value)
        {
            // Fallback to defaults if null so serialization never throws
            EntityStatsModifiers mod = value ?? new EntityStatsModifiers();

            const int dieCount = (int)EntityBaseStats.DieTypes.Count;
            for (int i = 0; i < dieCount; i++)
            {
                DieModifier dm = mod.dieModifiers != null && i < mod.dieModifiers.Length
                    ? mod.dieModifiers[i]
                    : null;
                writer.WriteDieModifier(dm);
            }

            // Pack all 8 booleans into a single byte (saves 7 bytes)
            byte boolFlags = 0;
            if (mod.canUseRelocate) boolFlags |= 1 << 0;
            if (mod.canRenovateOnPass) boolFlags |= 1 << 1;
            if (mod.canUseSpeedDie) boolFlags |= 1 << 2;
            if (mod.redirectOnSpeedDie) boolFlags |= 1 << 3;
            if (mod.canGreedOnKill) boolFlags |= 1 << 4;
            if (mod.canStealOnPassBy) boolFlags |= 1 << 5;
            if (mod.canInitiateCombatOnPassBy) boolFlags |= 1 << 6;
            if (mod.canStopOnStoreOnPassBy) boolFlags |= 1 << 7;
            writer.WriteUInt8Unpacked(boolFlags);

            // General Mods
            writer.WriteSingle(mod.deathLossRatio);
            writer.WriteInt32(mod.rollModifier);

            // Store / Money Mods
            writer.WriteSingle(mod.interestRate);
            writer.WriteSingle(mod.storeLevelMultModifier);

            // Movement Mods
            writer.WriteInt32(mod.movementFlatModifier);
            writer.WriteInt32(mod.movementMultModifier);
            writer.WriteInt32(mod.movementTempoScale);

            // Combat Mods
            writer.WriteSingle(mod.strongMultModifier);
            writer.WriteSingle(mod.neutralMultModifier);
            writer.WriteSingle(mod.resistMultModifier);
            writer.WriteInt32(mod.strongDefRollShred);
            writer.WriteInt32(mod.neutralDefRollShred);
            writer.WriteInt32(mod.resistDefRollShred);

            // Survival Mods
            writer.WriteSingle(mod.defenseModifier);
            writer.WriteSingle(mod.lifestealMult);
            writer.WriteInt32(mod.healthRegen);
            writer.WriteInt32(mod.maxHealthFlatModifier);
            writer.WriteInt32(mod.maxHealthMultModifier);

            // Target Select Mods
            writer.WriteInt32(mod.warpDestinationId);
            writer.WriteUInt8Unpacked((byte)mod.warpMode);
        }

        public static EntityStatsModifiers ReadEntityStatsModifiers(this Reader reader)
        {
            // Constructor initializes the 4 DieModifier elements
            EntityStatsModifiers mod = new EntityStatsModifiers();

            const int dieCount = (int)EntityBaseStats.DieTypes.Count;
            for (int i = 0; i < dieCount; i++)
            {
                mod.dieModifiers[i] = reader.ReadDieModifier();
            }

            // Unpack 8 booleans from single byte
            byte boolFlags = reader.ReadUInt8Unpacked();
            mod.canUseRelocate = (boolFlags & (1 << 0)) != 0;
            mod.canRenovateOnPass = (boolFlags & (1 << 1)) != 0;
            mod.canUseSpeedDie = (boolFlags & (1 << 2)) != 0;
            mod.redirectOnSpeedDie = (boolFlags & (1 << 3)) != 0;
            mod.canGreedOnKill = (boolFlags & (1 << 4)) != 0;
            mod.canStealOnPassBy = (boolFlags & (1 << 5)) != 0;
            mod.canInitiateCombatOnPassBy = (boolFlags & (1 << 6)) != 0;
            mod.canStopOnStoreOnPassBy = (boolFlags & (1 << 7)) != 0;

            // General Mods
            mod.deathLossRatio = reader.ReadSingle();
            mod.rollModifier = reader.ReadInt32();

            // Store / Money Mods
            mod.interestRate = reader.ReadSingle();
            mod.storeLevelMultModifier = reader.ReadSingle();

            // Movement Mods
            mod.movementFlatModifier = reader.ReadInt32();
            mod.movementMultModifier = reader.ReadInt32();
            mod.movementTempoScale = reader.ReadInt32();

            // Combat Mods
            mod.strongMultModifier = reader.ReadSingle();
            mod.neutralMultModifier = reader.ReadSingle();
            mod.resistMultModifier = reader.ReadSingle();
            mod.strongDefRollShred = reader.ReadInt32();
            mod.neutralDefRollShred = reader.ReadInt32();
            mod.resistDefRollShred = reader.ReadInt32();

            // Survival Mods
            mod.defenseModifier = reader.ReadSingle();
            mod.lifestealMult = reader.ReadSingle();
            mod.healthRegen = reader.ReadInt32();
            mod.maxHealthFlatModifier = reader.ReadInt32();
            mod.maxHealthMultModifier = reader.ReadInt32();

            // Target Select Mods
            mod.warpDestinationId = reader.ReadInt32();
            mod.warpMode = (EntityStatsModifiers.WarpMode)reader.ReadUInt8Unpacked();

            return mod;
        }

        public static void WriteDieModifier(this Writer writer, DieModifier value)
        {
            DieModifier dm = value ?? new DieModifier();
            writer.WriteSingle(dm.finalResultAtkFlatModifier);
            writer.WriteSingle(dm.finalResultDefFlatModifier);
            writer.WriteSingle(dm.finalResultAtkMultModifier);
        }

        public static DieModifier ReadDieModifier(this Reader reader)
        {
            return new DieModifier
            {
                finalResultAtkFlatModifier = reader.ReadSingle(),
                finalResultDefFlatModifier = reader.ReadSingle(),
                finalResultAtkMultModifier = reader.ReadSingle()
            };
        }
        #endregion

    }

    [UseGlobalCustomSerializer]
    public static class FrameGameStateSerializer
    {
        public static void WriteFrameGameState(this Writer writer, FrameGameState frameState)
        {
            writer.WriteGameState(frameState.PrevState);
            writer.WriteGameState(frameState.NewState);
        }

        public static FrameGameState ReadFrameGameState(this Reader reader)
        {
            return new FrameGameState
            {
                PrevState = reader.ReadGameState(),
                NewState = reader.ReadGameState()
            };
        }
    }

    [UseGlobalCustomSerializer]
    public static class GameplayRulesSerializer
    {
        public static void WriteGameplayRules(this Writer writer, GameplayRules rules)
        {
            writer.WriteUInt8Unpacked((byte)rules.Board);

            writer.WriteInt32(rules.PointGoal);
            writer.WriteUInt8Unpacked((byte)rules.StoreLimit);
            writer.WriteUInt8Unpacked((byte)rules.NumberOfPlayers);

            byte enemyPoolCount = (byte)(rules.EnemyPools?.Count ?? 0);
            writer.WriteUInt8Unpacked(enemyPoolCount);
            for (int i = 0; i < enemyPoolCount; i++)
                writer.WriteEnemyPool(rules.EnemyPools[i]);
        }

        public static GameplayRules ReadGameplayRules(this Reader reader)
        {
            GameplayRules rules = new GameplayRules();

            rules.Board = (GameplayTest.GameBoard) reader.ReadUInt8Unpacked();

            rules.PointGoal = reader.ReadInt32();
            rules.StoreLimit = reader.ReadUInt8Unpacked();
            rules.NumberOfPlayers = reader.ReadUInt8Unpacked();

            byte enemyPoolCount = reader.ReadUInt8Unpacked();
            rules.EnemyPools = new List<EnemyPool>();
            for (int i = 0; i < enemyPoolCount; i++)
                rules.EnemyPools.Add(reader.ReadEnemyPool());

            return rules;
        }

        public static void WriteEnemyPool(this Writer writer, EnemyPool enemyPool)
        {
            writer.WriteSingle(enemyPool.AverageLevelReq);

            byte enemyEncounterInfoCount = (byte)(enemyPool.EnemyEncounterInfos?.Length ?? 0);
            writer.WriteUInt8Unpacked(enemyEncounterInfoCount);
            for (int i = 0; i < enemyEncounterInfoCount; i++)
                writer.WriteEnemyEncounterInfo(enemyPool.EnemyEncounterInfos[i]);
        }

        public static EnemyPool ReadEnemyPool(this Reader reader)
        {
            EnemyPool enemyPool = new EnemyPool();

            enemyPool.AverageLevelReq = reader.ReadSingle();

            byte enemyEncounterInfoCount = reader.ReadUInt8Unpacked();
            enemyPool.EnemyEncounterInfos = new EnemyEncounterInfo[enemyEncounterInfoCount];
            for (int i = 0; i < enemyEncounterInfoCount; i++)
                enemyPool.EnemyEncounterInfos[i] = reader.ReadEnemyEncounterInfo();

            return enemyPool;
        }

        public static void WriteEnemyEncounterInfo(this Writer writer, EnemyEncounterInfo eei)
        {
            writer.WriteUInt8Unpacked((byte) eei.EnemyId);
            writer.WriteUInt8Unpacked((byte) eei.EncounterWeight);
        }

        public static EnemyEncounterInfo ReadEnemyEncounterInfo(this Reader reader)
        {
            EnemyEncounterInfo eei = new EnemyEncounterInfo
            {
                EnemyId = reader.ReadUInt8Unpacked(),
                EncounterWeight = reader.ReadUInt8Unpacked(),
            };

            return eei;
        }
    }
}
