using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class ItemStatsDatabase
{
    private static Dictionary<int, ItemStats> _items;// = new Dictionary<int, ItemStats>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Initialize()
    {
        _items = new Dictionary<int, ItemStats>();
        //Debug.Log($"ItemStatsDatabase | Adding poop");
        ItemStats[] itemsLoaded = Resources.LoadAll<ItemStats>("Items");
        foreach (var item in itemsLoaded)
        {
            //Debug.Log($"I HAVE {item.name} with ID: {item.Id}");
            if (!_items.ContainsKey(item.Id))
            {
                //Debug.Log($"Adding {item.name} with ID: {item.Id}");
                _items.Add(item.Id, item);
            }
        }
    }

    public static ItemStats GetItem(int id)
    {
        if (_items.TryGetValue(id, out ItemStats item))
        {
            return item;
        }
        else
        {
            Debug.Log($"Cannot find Item with ID: {id}");
            return null;
        }
    }
}
