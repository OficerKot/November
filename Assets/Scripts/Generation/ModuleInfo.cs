using UnityEngine;
using System;

public enum OpeningRule
{
    Automatic,
    RequiresClearOpening,
    NoOpeningRequired
}

public class ModuleInfo : MonoBehaviour
{
    [SerializeField] private OpeningRule openingRule = OpeningRule.Automatic;

    public static bool RequiresOpening(GameObject prefab)
    {
        if (prefab == null) return false;

        ModuleInfo info = prefab.GetComponent<ModuleInfo>();
        if (info != null)
        {
            if (info.openingRule == OpeningRule.RequiresClearOpening) return true;
            if (info.openingRule == OpeningRule.NoOpeningRequired) return false;
        }

        string n = prefab.name;
        return n.IndexOf("balcony", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("window", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("балкон", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("окно", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
