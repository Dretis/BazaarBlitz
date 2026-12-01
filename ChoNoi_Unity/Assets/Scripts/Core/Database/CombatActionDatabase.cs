using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class CombatActionDatabase
{
    private static Dictionary<int, Action> _atkActions;
    private static Dictionary<int, Action> _defActions;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Initialize()
    {
        _atkActions = new Dictionary<int, Action>();
        _defActions = new Dictionary<int, Action>();

        Action[] actionsLoaded = Resources.LoadAll<Action>("Actions");
        foreach (var action in actionsLoaded)
        {
            if (action.phase is Action.ActionPhase.Attack)
            {
                if (!_atkActions.ContainsKey(action.Id))
                {
                    //Debug.Log($"Adding ATK - {action.name} with ID: {action.Id}");
                    _atkActions.Add(action.Id, action);
                }
            }
            else
            {
                if (!_defActions.ContainsKey(action.Id))
                {
                    //Debug.Log($"Adding DEF - {action.name} with ID: {action.Id}");
                    _defActions.Add(action.Id, action);
                }
            }
        }
    }

    public static Action GetAttackAction(int id)
    {
        if (_atkActions.TryGetValue(id, out Action item))
        {
            return item;
        }
        else
        {
            Debug.Log($"Cannot find Atk Action with ID: {id}");
            return null;
        }
    }
    public static Action GetDefendAction(int id)
    {
        if (_defActions.TryGetValue(id, out Action item))
        {
            return item;
        }
        else
        {
            Debug.Log($"Cannot find Def Action with ID: {id}");
            return null;
        }
    }
}
