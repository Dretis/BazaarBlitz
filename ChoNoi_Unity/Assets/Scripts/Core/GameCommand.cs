using FishNet.Connection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Core
{


    /// <summary>
    /// Will need to be serializable over network (so no unity objects that are not network objects)
    /// </summary>
    public class GameCommand
    {
        public CommandType Type;
        public int SourcePlayerId;

        // Arbys-trary data
        public int IntParam1;
        public int IntParam2;
        public Vector2 Vector2Param;
        public byte ByteParam1;

        // Optional dictionary (null on standard commands)
        public Dictionary<int, ItemStats> ItemDict;

        // ITM
        public static GameCommand ITM_Move() => new() { Type = CommandType.ITM_Move };
        public static GameCommand ITM_Inv() => new() { Type = CommandType.ITM_Inv };
        public static GameCommand ITM_Build() => new() { Type = CommandType.ITM_Build };
        public static GameCommand ITM_View() => new() { Type = CommandType.ITM_View };

        // Moving
        public static GameCommand Moving_Move(Vector2 direction) => new()
        {
            Type = CommandType.Moving_Move,
            Vector2Param = direction
        };

        // UI
        public static GameCommand UseItem(int inventoryPosition, int itemId) => new()
        {
            Type = CommandType.UI_Inventory_UseItem,
            IntParam1 = inventoryPosition,
            IntParam2 = itemId
        };

        public static GameCommand UI_Cancel() => new()
        {
            Type = CommandType.UI_Cancel
        };
        public static GameCommand UI_BuildStore(int storeId) => new()
        {
            Type = CommandType.UI_BuildStore,
            IntParam1 = storeId
        };
        
        public static GameCommand UI_LevelUpStore(int storeId) => new()
        {
            Type = CommandType.UI_LevelUpStore,
            IntParam1 = storeId
        };

        public static GameCommand UI_RestockStore(int storeId) => new()
        {
            Type = CommandType.UI_RestockStore,
            IntParam1 = storeId
        };
        
        public static GameCommand UI_ConfirmRenovate() => new()
        {
            Type = CommandType.UI_ConfirmRenovate
        };
        
        public static GameCommand UI_StockItems(Dictionary<int, ItemStats> stockItems) => new()
        {
            Type = CommandType.UI_StockItems,
            ItemDict = stockItems
        };
        
        public static GameCommand UI_DiscardItems(Dictionary<int, ItemStats> discardItems) => new()
        {
            Type = CommandType.UI_DiscardItems,
            ItemDict = discardItems
        };

        //Freeview
        public static GameCommand Freeview_Examine() => new()
        {
            Type = CommandType.Freeview_Examine
        };
        
        public static GameCommand Freeview_Exit() => new()
        {
            Type = CommandType.Freeview_Exit
        };

        // Confirmations
        public static GameCommand Confirmation_Yes() => new()
        {
            Type = CommandType.Confirmation_Yes
        };
        
        public static GameCommand Confirmation_No() => new()
        {
            Type = CommandType.Confirmation_No
        };
        
        public static GameCommand Confirmation_Change() => new()
        {
            Type = CommandType.Confirmation_Change
        };
        
        // Combat
        public static GameCommand CombatAction(int actionId) => new()
        {
            Type = CommandType.Combat_Action,
            ByteParam1 = (byte) actionId // index of the Action list
        };
        
        public static GameCommand CombatRoll() => new()
        {
            Type = CommandType.Combat_Roll // glorified confirmation
        };
    }

    public enum CommandType
    {
        NoCommand,

        ITM_Move, // change to InitialTurnMenuMove
        ITM_Inv,
        ITM_Build,
        ITM_View,

        Moving_Move,

        Confirmation_Yes,
        Confirmation_No,
        Confirmation_Change,

        UI_Cancel,
        UI_Inventory_UseItem,
        UI_BuildStore,
        UI_LevelUpStore,
        UI_RestockStore,
        UI_ConfirmRenovate,

        UI_StockItems, // needs dic
        UI_DiscardItems, // needs dic too
        UI_AllocateStatDie, //unimple
        UI_BlessingSelected, //unimple

        Freeview_Exit,
        Freeview_Examine,

        Combat_Action,
        Combat_Roll
    }
    /*
    public interface ICommand
    {
        int PlayerSlotId { get; }
        //public CommandType CommandType { get; }
    }

    public struct ITMCommand : ICommand
    {
        public int PlayerSlotId { get; set; }

        public enum ITMAction
        {
            Roll,
            View,
            Inv,
            Build
        }

        public ITMAction Action;

        public ITMCommand(int id, ITMAction action)
        {
            PlayerSlotId = id;
            Action = action;
        }
    }

    public struct MovingCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public Vector2 Direction;

        public MovingCommand(int id, Vector2 direction)
        {
            PlayerSlotId = id;
            Direction = direction;
        }
    }
    #region 'UI' Commands
    public struct UICancelCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // Basically pressing Back in a UI
        public UICancelCommand(int id)
        {
            PlayerSlotId = id;
        }
    }
    public struct UIInventoryUseItemCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public int Index; // Position in Inventory
        public ItemStats Item;

        public UIInventoryUseItemCommand(int id, int index, ItemStats item)
        {
            PlayerSlotId = id;
            Index = index;
            Item = item;
        }
    }

    public struct UIBuildStoreCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public int ItemCount; // useless?

        public UIBuildStoreCommand(int id, int itemCount)
        {
            PlayerSlotId = id;
            ItemCount = itemCount;
        }
    }
    public struct UILevelUpStoreCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public int StoreId; 

        public UILevelUpStoreCommand(int id, int storeId)
        {
            PlayerSlotId = id;
            StoreId = storeId;
        }
    }

    public struct UIRestockStoreCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public int StoreId; // not useless

        public UIRestockStoreCommand(int id, int storeId)
        {
            PlayerSlotId = id;
            StoreId = storeId;
        }
    }

    public struct UIStockItemsCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public Dictionary<int, ItemStats> ItemsToStock; // not useless

        public UIStockItemsCommand(int id, Dictionary<int, ItemStats> itemsToStock)
        {
            PlayerSlotId = id;
            ItemsToStock = itemsToStock;
        }
    }
    public struct UIDiscardItemsCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public Dictionary<int, ItemStats> ItemsToDiscard; // not useless

        public UIDiscardItemsCommand(int id, Dictionary<int, ItemStats> itemsToDiscard)
        {
            PlayerSlotId = id;
            ItemsToDiscard = itemsToDiscard;
        }
    }

    public struct UIConfirmRenovateCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // prob blessing selected thingy here
    }

    // Level Up
    public struct UIAllocateStatDieCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public Action.WeaponType DieType;
        public int FaceIndex; 
        public int DieNumber; 

        public UIAllocateStatDieCommand(int id, Action.WeaponType dieType, int faceIndex, int dieNumber)
        {
            PlayerSlotId = id;
            DieType = dieType;
            FaceIndex = faceIndex;
            DieNumber = dieNumber;
        }
    }
    public struct UIBlessingSelectedCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // prob blessing selected thingy here
    }
    #endregion

    public struct FreeviewExitCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // goo goo
    }

    public struct FreeviewExamineCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // gaga
    }

    public struct ConfirmationYesCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // ehn-na
    }

    public struct ConfirmationNoCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // uhn-na
    }

    public struct ConfirmationChangeCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        // for speed die atm
    }

    public struct CombatActionCommand : ICommand
    {
        public int PlayerSlotId { get; set; }
        public int ActionId;
        public int EntityId;

        public CombatActionCommand(int id, int actionId, int entityId)
        {
            PlayerSlotId = id;
            ActionId = actionId;
            EntityId = entityId;
        }
    }

    public struct CombatRollCommand : ICommand
    {
        // Does this need anything specific?
        public int PlayerSlotId { get; set; }

        public CombatRollCommand(int entityId)
        {
            PlayerSlotId = entityId;
        }
    }
    */
}