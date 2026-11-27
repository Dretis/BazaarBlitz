using FishNet.Serializing;

public static class ItemStatsSerializer
{
    public static void ItemStatsWriter(this Writer writer, ItemStats value)
    {
        if (value != null) writer.WriteInt32(value.Id);
        else writer.WriteInt32(-1);
    }

    public static ItemStats ItemStatsReader(this Reader reader)
    {
        int id = reader.ReadInt32();

        if (id != -1) 
        {
            return ItemStatsDatabase.GetItem(id);
        }

        return null;
    }
}
