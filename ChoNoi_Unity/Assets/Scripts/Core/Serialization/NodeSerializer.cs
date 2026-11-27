using FishNet.CodeGenerating;
using FishNet.Serializing;
using UnityEditor.Experimental.GraphView;

namespace Core
{
    [UseGlobalCustomSerializer]
    public static class NodeSerializer
    {
        public static void WriteBoardNodeData(this Writer writer, BoardNodeData value)
        {
            writer.WriteInt32(value.Id);
            writer.WriteUInt8Unpacked((byte)value.Type);

            // Deployable state (Only send owner ID if a deployable actually exists)
            writer.WriteUInt8Unpacked((byte)value.Deployable);
            if (value.Deployable != Deployable.None)
            {
                writer.WriteInt32(value.DeployableOwnerId);
            }

            // Neighbors (North, East, South, West)
            writer.WriteNearbyNodeData(value.NorthNode);
            writer.WriteNearbyNodeData(value.EastNode);
            writer.WriteNearbyNodeData(value.SouthNode);
            writer.WriteNearbyNodeData(value.WestNode);

            // Conditional Type-Specific Data (Saves ~30+ bytes on non-store/non-stamp tiles)
            if (value.Type is NodeType.Storefront)
            {
                writer.WriteStorefrontData(value.StorefrontData);
            }
            else if (value.Type is NodeType.Stamp || value.Type is NodeType.Wildcard)
            {
                writer.WriteUInt8Unpacked((byte)value.StampData.CurrentStampType);
            }
            else if (value.Type is NodeType.Warp)
            {
                writer.WriteUInt8Unpacked((byte)value.WarpData.DestinationNodeId);
            }
            else if (value.Type is NodeType.Vendor)
            {
                writer.WriteUInt8Unpacked((byte)value.VendorData.SoldItemId);
            }
        }

        public static BoardNodeData ReadBoardNodeData(this Reader reader)
        {
            BoardNodeData node = new BoardNodeData();
            node.Id = reader.ReadInt32();
            node.Type = (NodeType)reader.ReadUInt8Unpacked();

            node.Deployable = (Deployable)reader.ReadUInt8Unpacked();
            if (node.Deployable != Deployable.None)
            {
                node.DeployableOwnerId = reader.ReadInt32();
            }
            else
            {
                node.DeployableOwnerId = -1;
            }

            node.NorthNode = reader.ReadNearbyNodeData();
            node.EastNode = reader.ReadNearbyNodeData();
            node.SouthNode = reader.ReadNearbyNodeData();
            node.WestNode = reader.ReadNearbyNodeData();

            if (node.Type is NodeType.Storefront)
            {
                node.StorefrontData = reader.ReadStorefrontData();
            }
            else if (node.Type is NodeType.Stamp || node.Type is NodeType.Wildcard)
            {
                node.StampData = new StampData
                {
                    CurrentStampType = (StampType)reader.ReadUInt8Unpacked()
                };
            }
            else if (node.Type is NodeType.Warp)
            {
                node.WarpData.DestinationNodeId = reader.ReadUInt8Unpacked();
            }
            else if (node.Type is NodeType.Vendor)
            {
                node.VendorData.SoldItemId = reader.ReadUInt8Unpacked();
            }

            return node;
        }

        public static void WriteNearbyNodeData(this Writer writer, NearbyNodeData value)
        {
            writer.WriteInt32(value.Id);
            writer.WriteBoolean(value.IsOneWay);
        }

        public static NearbyNodeData ReadNearbyNodeData(this Reader reader)
        {
            return new NearbyNodeData
            {
                Id = reader.ReadInt32(),
                IsOneWay = reader.ReadBoolean()
            };
        }

        public static void WriteStorefrontData(this Writer writer, StorefrontData value)
        {
            writer.WriteInt32(value.OwnerId);
            writer.WriteUInt8Unpacked((byte)value.StoreLevel);
            writer.WriteSingle(value.StorePriceMultiplier);
            writer.WriteSingle(value.StoreBaseMult);
            writer.WriteInt32(value.StoreHeldCoins);

            // length STORESTOCK_CAP = 3
            for (int i = 0; i < StorefrontData.STORESTOCK_CAP; i++)
            {
                ItemStats item = (value.Storestock != null && i < value.Storestock.Length)
                    ? value.Storestock[i]
                    : null;

                writer.WriteInt32(item != null ? item.Id : 0);
            }
        }

        public static StorefrontData ReadStorefrontData(this Reader reader)
        {
            StorefrontData sd = new StorefrontData();
            sd.OwnerId = reader.ReadInt32();
            sd.StoreLevel = reader.ReadUInt8Unpacked();
            sd.StorePriceMultiplier = reader.ReadSingle();
            sd.StoreBaseMult = reader.ReadSingle();
            sd.StoreHeldCoins = reader.ReadInt32();

            sd.Storestock = new ItemStats[StorefrontData.STORESTOCK_CAP];
            for (int i = 0; i < StorefrontData.STORESTOCK_CAP; i++)
            {
                int itemId = reader.ReadInt32();
                sd.Storestock[i] = itemId != -1 ? ItemStatsDatabase.GetItem(itemId) : null;
            }

            return sd;
        }
    }
}