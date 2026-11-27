using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using FishNet.Serializing;

public static class LocalizedStringSerializer
{
    public static void WriteLocalizedString(this Writer writer, LocalizedString value)
    {
        if (value == null) writer.WriteBoolean(false);
        else writer.WriteBoolean(true);

        string table = "";
        if (value.TableReference.ReferenceType == TableReference.Type.Name)
        {
            table = value.TableReference.TableCollectionName;
        }

        string entry = "";
        if (value.TableEntryReference.ReferenceType == TableEntryReference.Type.Name)
        {
            entry = value.TableReference.TableCollectionName;
        }

        writer.WriteString(table);
        writer.WriteString(entry);
    }

    public static LocalizedString ReadLocalizedString(this Reader reader)
    {
        if (reader.ReadBoolean()) return null;

        string table = reader.ReadStringAllocated();
        string entry = reader.ReadStringAllocated();

        return new LocalizedString(table, entry);
    }
}
