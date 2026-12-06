using Core;
using FishNet.Object;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// BOARD NODE LOGIC - ONLY
public partial class GameplayTest : NetworkBehaviour
{
    private void HandlePickDirection(GameState prevState, ref GameState newState, Vector2 direction)
    {
        //var p = currentPlayer;
        ref var ped = ref newState.Players[newState.CurrPlayerId].EntityData;

        var x = direction.x;
        var y = direction.y;

        float angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;

        if (direction == Vector2.zero) return;

        NearbyNodeData wantedNode;

        if (angle <= 135 && angle >= 45)
        {
            //Debug.Log("MOVE UP/NORTH");
            //wantedNode = p.OccupiedNode.north;
            wantedNode = newState.BoardNodes[ped.OccupiedNodeId].NorthNode;

            if (!wantedNode.IsOneWay)
                newState.WantedNodeId = newState.BoardNodes[ped.OccupiedNodeId].NorthNode.Id;
        }
        else if (angle < 45 && angle > -45 && x != 0)
        {
            //Debug.Log("MOVE RIGHT/EAST");
            //wantedNode = p.OccupiedNode.east;
            wantedNode = newState.BoardNodes[ped.OccupiedNodeId].EastNode;

            if (!wantedNode.IsOneWay)
                newState.WantedNodeId = newState.BoardNodes[ped.OccupiedNodeId].EastNode.Id;

            //newState.CurrentPlayer()Obj.playerSprite.flipX = true; // put this in the new EntityVisual
        }
        else if (angle <= -45 && angle >= -135)
        {
            //Debug.Log("MOVE DOWN/SOUTH");
            //wantedNode = p.OccupiedNode.south;
            wantedNode = newState.BoardNodes[ped.OccupiedNodeId].SouthNode;

            if (!wantedNode.IsOneWay)
                newState.WantedNodeId = newState.BoardNodes[ped.OccupiedNodeId].SouthNode.Id;
        }
        else if (angle < -135 || angle > 135)
        {
            //Debug.Log("MOVE LEFT/WEST");
            //wantedNode = p.OccupiedNode.west;
            wantedNode = newState.BoardNodes[ped.OccupiedNodeId].WestNode;

            if(!wantedNode.IsOneWay)
                newState.WantedNodeId = newState.BoardNodes[ped.OccupiedNodeId].WestNode.Id;

            //newState.CurrentPlayer()Obj.playerSprite.flipX = false; // put this in the new EntityVisual
        }

        //Debug.Log($"MOVING | {direction} | Angle: {angle}\' | Going from ({p.OccupiedNodeId}) to ({newState.WantedNodeId})");
        // Angles | 0 = Right, 90 = Up, 180 = Left, -90 = Down
        //newState.WantedNodeId != p.PreviousNodeId
        if(newState.WantedNodeId == -1 || newState.WantedNodeId == ped.PreviousNodeId && newState.TraveledNodeIds.Count == 1)
        {
            //Debug.Log("No");
            newState.WantedNodeId = -1;
        }
        else
        {
            //Debug.Log($"Yea | newState.WantedNodeId: {newState.WantedNodeId} != ped.PreviousNodeId: {ped.PreviousNodeId}");
            newState.GamePhase = GamePhase.MoveAround;
        }

        //if (newState.WantedNodeId != -1 ||
        //    (newState.WantedNodeId != ped.PreviousNodeId && newState.TraveledNodeIds.Count == 1))
        //{
        //    //phase = GamePhase.MoveAround;
        //    Debug.Log($"Yea | newState.WantedNodeId: {newState.WantedNodeId} != ped.PreviousNodeId: {ped.PreviousNodeId}");
        //    newState.GamePhase = GamePhase.MoveAround;
        //}
        //else
        //{
        //    Debug.Log("No");
        //    newState.WantedNodeId = -1;
        //}
    }

    #region Node-based Functions
    GamePhase HandleMoveAround(GameState prevState, ref GameState newState)
    {
        //var p = currentPlayer;
        ref var ped = ref newState.Players[newState.CurrPlayerId].EntityData;
        //ref var p = ref newState.CurrentPlayer()Data();

        //var lastEle = p.TraveledNodes.Count;
        //var lastNode = p.TraveledNodes[^1];
        var lastEle = newState.TraveledNodeIds.Count;
        var lastNodeId = newState.TraveledNodeIds[^1];

        if (lastEle > 1)
            lastNodeId = newState.TraveledNodeIds[^2];

        if (newState.WantedNodeId == lastNodeId) // The direction you picked was the node you just came from (UNDO)
        {
            newState.TraveledNodeIds.RemoveAt(lastEle - 1);
            //ped.OccupiedNodeId = lastNodeId;

            newState.MovementLeft++;
            newState.WantedNodeId = -1;

            //ped = new EntityData(newState.CurrentPlayerDataStates.Pop());
            //ped = newState.CurrentPlayerDataStates.Pop();
            ped = newState.RevertCurrentPlayerData();
            Debug.Log($"Undo | CurrentPlayerDataStates Count = {newState.CurrentPlayerDataStates.Count}");
            //newState.CurrentPlayerDataStates.Pop();

            return GamePhase.PickDirection;
        }
        else if (newState.WantedNodeId != -1) // Go to that new node and occupy it
        {
            ref var desiredBoardNode = ref newState.BoardNodes[newState.WantedNodeId];

            if (desiredBoardNode.Deployable is Deployable.Rafflesia)
            {
                desiredBoardNode.Deployable = Deployable.None;

                TryCalculateTempoBuff(prevState, ref newState);
                //p.movementLeft = 0;
                newState.MovementLeft = 0;

                //rollTypewriter.ShowText("");

                //p.PreviousNode = p.TraveledNodes[p.TraveledNodes.Count - 1];

                //wantedNode.flowerTrapVisual.color = Color.white;
                //wantedNode.flowerTrapVisual.enabled = false;

                newState.WantedNodeId = -1;

                //p.TraveledNodes.Clear();
                //p.TraveledNodes.Add(p.OccupiedNode);

                ped.OccupiedNodeId = desiredBoardNode.Id;

                newState.TraveledNodeIds.Clear();
                newState.TraveledNodeIds.Add(ped.OccupiedNodeId);
                return GamePhase.EncounterTime;
            }

            //p.TraveledNodes.Add(p.OccupiedNode);
            //p.OccupiedNode = wantedNode;

            ped.OccupiedNodeId = desiredBoardNode.Id;
            newState.TraveledNodeIds.Add(ped.OccupiedNodeId);

            newState.MovementLeft--;
            newState.WantedNodeId = -1;

            return GamePhase.PassBy;
        }

        newState.SnapshotCurrentPlayerData();
        return GamePhase.PickDirection;
    }

    GamePhase HandlePassBy(GameState prevState, ref GameState newState)
    {
        ref var ped = ref newState.CurrentPlayer().EntityData;
        var n = newState.BoardNodes[ped.OccupiedNodeId];

        // Whole ass logic here
        PassByNode(prevState, ref newState);

        // Conditional Things here
        var otherEntities = newState.GetAllEntitiesOccupyingNode(ped.OccupiedNodeId);

        // There's other players on the space you pass
        if (CanFightPlayers(otherEntities))
        {
            //EntityPiece otherPlayer = m.playerOccupied;
            Debug.Log("hello");
            // Check if can steal item from player.
            if (ped.CurrentStatsModifier.canStealOnPassBy)
            {
                foreach (int otherPlayerId in otherEntities)
                {
                    //m_StealOnPassBy.RaiseEvent(otherPlayer);
                    if(otherPlayerId >= 0)
                    {
                        Debug.Log("Should be a yoink Steal on a Player");
                        int stolenItemPos = 0;
                        var op = newState.FindEntityById(otherPlayerId);
                        var itemStolen = op.EntityData.Inventory[stolenItemPos];
                    }
                }

                // Deactivate all active effects of items that end on stealing.
                ped.RemoveItemEffectOnUse(ItemLists.StealOnPassByItemNames); // ?? change this it shouldn't go away
            }

        }
        //else if (m.CompareTag("Store") && (m.modifier == MapNode.Modifier.Marigold && m.modifierOwner is p)) 
        //else if (m.CompareTag("Store") && (m.modifier == MapNode.Modifier.Marigold && m.modifierOwnerId == newState.CurrPlayerId))
        else if (n.Type is NodeType.Storefront && (n.Deployable is Deployable.HoaMai && n.DeployableOwnerId == newState.CurrPlayerId))
        {
            //m.flowerTrapVisual.color = Color.white; // put this in BoardNode Visual
            //m.flowerTrapVisual.enabled = false;

            //p.PreviousNode = p.TraveledNodes[p.TraveledNodes.Count - 1];
            ped.PreviousNodeId = newState.TraveledNodeIds[^1];

            newState.MovementLeft = 0;

            //m.modifier = MapNode.Modifier.None;
            n.Deployable = Deployable.None;
        }

        // Change phase.

        //if (p.movementLeft <= 0)
        if (newState.MovementLeft <= 0)
        {
            //p.PreviousNode = p.TraveledNodes[p.TraveledNodes.Count - 1];
            //p.TraveledNodes.Clear();
            //p.TraveledNodes.Add(p.OccupiedNode);

            ped.PreviousNodeId = newState.TraveledNodeIds[^2];
            newState.TraveledNodeIds.Clear();
            //newState.TraveledNodeIds.Add(p.OccupiedNodeId);

            if (turnOffMonsterEncounters)
                return GamePhase.EndTurn;
            else
                return GamePhase.EncounterTime; // next phase
        }
        else
        {
            newState.SnapshotCurrentPlayerData();
            return GamePhase.PickDirection;
        }
    }

    private void HandleEncounterTime(GameState prevState, ref GameState newState)
    {
        ref var ped = ref newState.Players[newState.CurrPlayerId].EntityData;
        //var m = newState.Players[newState.CurrPlayerId].EntityData.OccupiedNode; // DELETE
        ref var n = ref newState.BoardNodes[ped.OccupiedNodeId];

        // In-Combat Already
        if (ThisPlayerMustFight(ped))
        {
            HandleInitiateCombat(prevState, ref newState);
        }
        else
        {
            TryCalculateTempoBuff(prevState, ref newState);
            HandleLandOnNode(prevState, ref newState);
        }
    }

    private void HandleLandOnNode(GameState prevState, ref GameState newState)
    {
        ref var ped = ref newState.Players[newState.CurrPlayerId].EntityData;
        ref var n = ref newState.BoardNodes[ped.OccupiedNodeId];

        //var otherPlayers = n.occupiedEntities;
        var otherEntities = newState.GetAllEntitiesOccupyingNode(ped.OccupiedNodeId);

        switch (n.Type)
        {
            case NodeType.OpenSpace:
                if (CanFightPlayers(otherEntities))
                {
                    HandleInitiateCombat(prevState, ref newState);
                }
                else
                {
                    Debug.Log("enemy Fight");
                    //StartCoroutine(InitiateCombatOnEnemy(.05f, p)); // CHANGE THIS
                    HandleLandOnOpenSpace(prevState, ref newState);
                    //newState.GamePhase = GamePhase.RockPaperScissors; // empty phase
                }
                break;
            case NodeType.Storefront:
                //StorefrontComponent.HandleLanding(ref newState);
                ref var store = ref n.StorefrontData;
                if (CanFightPlayers(otherEntities))
                {
                    HandleInitiateCombat(prevState, ref newState);
                }
                else if(store.OwnerId == newState.CurrPlayerId)
                {
                    // Renovate Time
                    newState.GamePhase = GamePhase.RenovateTime;
                }
                else if(store.IsEmpty())
                {
                    // Buying Time
                    newState.GamePhase = GamePhase.EndTurn;
                }
                else
                {
                    newState.GamePhase = GamePhase.InStore;
                }
                break;
            case NodeType.Exchange:
                // Reset direction - PrevNode
                ped.PreviousNodeId = -1;
                newState.GamePhase = GamePhase.EndTurn;
                break;
            case NodeType.Stamp:
                // Reset direction - PrevNode
                // Renovate
                ped.PreviousNodeId = -1;
                newState.GamePhase = GamePhase.RenovateTime;
                break;
            case NodeType.Wildcard:
                // Reset direction - PrevNode
                // Renovate
                ped.PreviousNodeId = -1;
                newState.GamePhase = GamePhase.RenovateTime;
                break;
            case NodeType.MoveAgain:
                //p.TraveledNodes.Clear();
                //p.TraveledNodes.Add(p.OccupiedNode);

                newState.TraveledNodeIds.Clear();
                newState.TraveledNodeIds.Add(ped.OccupiedNodeId);

                //newState.CurrentPlayer()DataStates = new EntityData[0];
                newState.CurrentPlayerDataStates.Clear();
                newState.SnapshotCurrentPlayerData();

                if (ped.CurrentStatsModifier.canUseSpeedDie && ped.Health <= 25)
                {
                    // swap to the other die not being shown
                    // temp
                    if (newState.UsingSpeedDieToMove)
                    {
                        newState.UsingSpeedDieToMove = false;
                        m_ChangeToMoveDie.RaiseEvent(0);
                    }
                }

                newState.GamePhase = GamePhase.RollDice;
                break;
            case NodeType.Warp:
                // Wawrp to destination node id
                break;
            case NodeType.Vendor:
                // update this
                List<int> exposedPlayersOnVendor = new List<int>();

                foreach (var playerOnVendor in otherEntities)
                {
                    var exposedEntity = newState.FindEntityById(playerOnVendor);

                    if (!exposedEntity.EntityData.Statuses.Contains(Status.InsideVendor))
                    {
                        exposedPlayersOnVendor.Add(playerOnVendor);
                    }
                }

                if (CanFightPlayers(exposedPlayersOnVendor))
                {
                    Debug.Log("person here");

                    Debug.Log("fight person on vendor here");
                    HandleInitiateCombat(prevState, ref newState);
                }
                else
                {
                    newState.GamePhase = GamePhase.InVendor;
                }
                break;
            case NodeType.LuckyDice:
                // NOT IMPLEMENTED
                break;
            case NodeType.CoconutTree:
                //m_LandOnCoconutTree.RaiseEvent(m);
                newState.GamePhase = GamePhase.IncidentHappening;
                break;
            default:
                Debug.Log("Invalid Node type!");
                newState.GamePhase = GamePhase.EndTurn;
                break;
        }
    }
    public void PassByNode(GameState prevState, ref GameState newState)
    {
        ref var ped = ref newState.Players[newState.CurrPlayerId].EntityData;
        ref var n = ref newState.BoardNodes[ped.OccupiedNodeId];

        //var otherPlayers = n.occupiedEntities;
        var otherEntities = newState.GetAllEntitiesOccupyingNode(ped.OccupiedNodeId);
        var stampIndex = -1;

        switch (n.Type)
        {
            case NodeType.OpenSpace:
                // Nothing
                break;
            case NodeType.Storefront:
                //StorefrontComponent.HandlePassing(ref newState);
                break;
            case NodeType.Exchange:
                // Turn in stamps for money and EXP
                var stampCount = ped.GetStampCount();
                var expGained = (int)(75 * Mathf.Pow(1.5f, stampCount - 1));
                var moneyGained = (int)(250 * Mathf.Pow(2, stampCount - 1)); // was 150

                if (stampCount != 0)
                {
                    ped.Experience += expGained;
                    ped.Money += moneyGained;
                    ped.Stamps = new StampType[ped.Stamps.Length];
                }

                // Heal player by 33%
                ped.Health += ped.MaxHealth / 3;
                if (ped.Health > ped.MaxHealth)
                {
                    ped.Health = ped.MaxHealth;
                }

                if (ped.Money >= newState.GameRuleset.PointGoal)
                {
                    Debug.Log("BRO HE WON");
                    //winner = p; // Finish game if player w/ enough points passes by Pawn Shop
                    newState.GamePhase = GamePhase.EndGame;
                }
                break;
            case NodeType.Stamp:
                // Grab color stamp if unowned
                //if (!p.Stamps.Contains(n.StampData.CurrentStampType))
                stampIndex = (int) (n.StampData.CurrentStampType - 1);
                if (ped.Stamps[stampIndex] is StampType.None)
                {
                    Debug.Log($"{ped.EntityName} doesn't have {n.StampData.CurrentStampType}, grabbing it on pass!");
                    //p.Stamps.Add(n.StampData.CurrentStampType);
                    //p.Add(ref p.Stamps, (n.StampData.CurrentStampType));
                    ped.AddStamp(n.StampData.CurrentStampType);

                    
                    //p.Stamps[stampIndex] = n.StampData.CurrentStampType;
                }
                break;
            case NodeType.Wildcard:
                // Grab color stamp if unowned
                // Change color stamp to the next one
                //if (!p.Stamps.Contains(n.StampData.CurrentStampType))
                stampIndex = (int)(n.StampData.CurrentStampType - 1);
                if (ped.Stamps[stampIndex] is StampType.None)
                {
                    Debug.Log($"{ped.EntityName} doesn't have {n.StampData.CurrentStampType}, grabbing it on pass!");
                    //p.Stamps.Add(n.StampData.CurrentStampType);
                    //p.Add(ref p.Stamps, (n.StampData.CurrentStampType));
                    ped.AddStamp(n.StampData.CurrentStampType);


                }

                n.StampData.CurrentStampType = n.StampData.GetNextStampType();
                break;
            case NodeType.MoveAgain:
                // Nothing
                break;
            case NodeType.Warp:
                // Nothing
                break;
            case NodeType.Vendor:
                // Nothing
                break;
            case NodeType.LuckyDice:
                // Nothing
                break;
            case NodeType.CoconutTree:
                // Nothing
                break;
            default:
                Debug.Log("Invalid Node type!");
                break;
        }
    }
    public void UndoPassByNode(GameState prevState, ref GameState newState)
    {
        ref var ped = ref newState.Players[newState.CurrPlayerId].EntityData;
        ref var n = ref newState.BoardNodes[ped.OccupiedNodeId];

        //var otherPlayers = n.occupiedEntities;
        //var otherEntities = newState.GetAllEntitiesOccupyingNode(p.OccupiedNodeId);
        switch (n.Type)
        {
            case NodeType.OpenSpace:
                // Nothing
                break;
            case NodeType.Storefront:
                // Do nothing
                break;
            case NodeType.Exchange:
                // Revert stamps, money, and HP
                break;
            case NodeType.Stamp:
                // Give back stamp if didnt have it
                break;
            case NodeType.Wildcard:
                // Give back stamp if didnt have it
                n.StampData.CurrentStampType = n.StampData.GetPrevStampType();
                break;
            case NodeType.MoveAgain:
                // Do nothing
                break;
            case NodeType.Warp:
                // Do nothing
                break;
            case NodeType.Vendor:
                // Do nothing
                break;
            case NodeType.LuckyDice:
                // Do nothing
                break;
            case NodeType.CoconutTree:
                // Do nothing
                break;
            default:
                Debug.Log("Invalid Node type!");
                break;
        }
    }
    #endregion

    private void HandleLandOnOpenSpace(GameState prevState, ref GameState newState)
    {
        //var ped = newState.Players[newState.CurrPlayerId].EntityData;
        //var n = newState.BoardNodes[ped.OccupiedNodeId];
        // RNG chance to encounter an NPC instead of an Enemy
        // if rolled 5% then decide what NPC it is

        // Decide what Enemy to fight from available Enemies
        var selectedEnemyId = HandleEnemyToEncounter(prevState, ref newState);

        if(selectedEnemyId != -99)
        {
            HandleCombatEncounterSetup(prevState, ref newState, selectedEnemyId);
            newState.GamePhase = GamePhase.CombatTime;
        }
        else
        {
            Debug.Log("[!] No Enemies available to fight, ending turn.");
            newState.GamePhase = GamePhase.EndTurn;
        }
    }

    private void HandleCombatEncounterSetup(GameState prevState, ref GameState newState, int opponentId)
    {
        ref var p1 = ref newState.Players[newState.CurrPlayerId];
        ref var e1 = ref newState.FindEntityById(opponentId);

        var leftEntities = new List<PlayerState>();
        var rightEntities = new List<PlayerState>();

        leftEntities.Add(newState.Players[newState.CurrPlayerId]);
        rightEntities.Add(newState.FindEntityById(opponentId));

        newState.CurrentCombatInstance = new CombatInstance(p1.EntityData.OccupiedNodeId, leftEntities, rightEntities);

        //if()
        p1.EntityData.TryAddStatus(Status.Fighting);
        e1.EntityData.TryAddStatus(Status.Fighting);
        //newState.CurrentCombatInstance.CombatPhase = CombatPhase.EnterCombat;
    }

    private int HandleEnemyToEncounter(GameState prevState, ref GameState newState)
    {
        //var selectedEnemyId = -99;
        var weightTotal = 0;
        foreach (var enemy in newState.Enemies)
        {
            if(!enemy.EntityData.Statuses.Contains(Status.Fighting))
                weightTotal += enemy.EnemyData.SpawnWeight;
        }

        var rng = _rng.Next(0, weightTotal);
        Debug.Log($"RNG Number = {rng} | WeightTotal = {weightTotal}");

        //int selectedEnemyId = -1;
        for (int i = 0; i < newState.Enemies.Length; i++)
        {
            if (newState.Enemies[i].EntityData.Statuses.Contains(Status.Fighting))
            {
                Debug.Log($"Ignoring {newState.Enemies[i].PlayerName} as it is already Fighting.");
            }
            else
            {
                if (rng <= newState.Enemies[i].EnemyData.SpawnWeight)
                {
                    //<color=#{newState.Enemies[i].EntityData.MainColor.ToHexString()}>{newState.Enemies[i].PlayerName}</color>
                    Debug.Log($"Enemy Selected: {newState.Enemies[i].PlayerName} | ID = {newState.Enemies[i].Id}");
                    ref var ed = ref newState.Enemies[i].EntityData;
                    ed.OccupiedNodeId = newState.CurrentPlayer().EntityData.OccupiedNodeId; // have Enemy occupy this node

                    return newState.Enemies[i].Id;
                }
                else
                    rng -= newState.Enemies[i].EnemyData.SpawnWeight;
            }
        }

        return -99;
    }
}
