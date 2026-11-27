using FishNet.Serializing;

public static class StatModifierChangerSOSerializer
{
    public static void StatModifierChangerSOWriter(this Writer writer, StatModifierChangerSO value)
    {
        // temp
        switch (value)
        {
            case AllDiesFinalValueMod:
                break;

        }
        writer.Write(value);
        //else writer.Write(null);
    }

    public static StatModifierChangerSO StatModifierChangerSOReader(this Reader reader)
    {
        // temp
        reader.Read<StatModifierChangerSO>();

        return null;
    }
}
