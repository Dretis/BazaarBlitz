using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "StatMods/RandWarpToMapNodesMod")]
public class RandomWarpToMapNodesMod : StatModifierChangerSO
{
    public List<int> nodeIds;

    public override EntityStatsModifiers ApplyStatModChanges(EntityStatsModifiers currentStats, int currentTurn)
    {
        // DOES NOT WORK 
        // Try this for now, might change to be more efficient later.
        List<int> nodeIds = new List<int>();
        currentStats.warpDestinationId = nodeIds[Random.Range(0, nodeIds.Count)];

        return currentStats;
    }
}

