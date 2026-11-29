using UnityEngine;
using System.Collections.Generic;

public class FloorGenerator : MonoBehaviour
{
    [Header("Generation settings")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed = 12345;

    [Header("Roots")]
    [SerializeField] private Transform slotsRoot;       
    [SerializeField] private Transform generatedRoot;   

    [Header("Debug")]
    [SerializeField] private Transform[] originalRoots;

    private Dictionary<GameObject, List<GameObject>> pool = new Dictionary<GameObject, List<GameObject>>();
    private List<GameObject> activeObjects = new List<GameObject>();

    [ContextMenu("Generate")]
    public void Generate()
    {
        if (slotsRoot == null || generatedRoot == null)
        {
            Debug.LogError("slotsRoot или generatedRoot не назначены.");
            return;
        }

        if (useRandomSeed)
        {
            seed = Random.Range(0, 100000);
        }
        
        Random.InitState(seed);
        Debug.Log($"Seed generation: {seed}");

        foreach (var obj in activeObjects)
        {
            if (obj != null) obj.SetActive(false);
        }
        activeObjects.Clear();

        var slots = slotsRoot.GetComponentsInChildren<SlotScript>(includeInactive: false);
        Debug.Log($"Найдено слотов: {slots.Length}");

        int spawned = 0;
        foreach (var slot in slots)
        {
            var variants = slot.Variants;
            if (variants == null || variants.Length == 0)
                continue;

            int index = Random.Range(0, variants.Length);
            var prefab = variants[index];
            if (prefab == null)
                continue;

            var instance = GetFromPool(prefab);
            
            instance.transform.position = slot.transform.position;
            instance.transform.rotation = slot.transform.rotation;
            instance.SetActive(true);

            activeObjects.Add(instance);
            spawned++;
        }

        Debug.Log($"Walls generated: {spawned}");
    }

    private GameObject GetFromPool(GameObject prefab)
    {
        if (!pool.ContainsKey(prefab))
        {
            pool[prefab] = new List<GameObject>();
        }

        foreach (var obj in pool[prefab])
        {
            if (obj != null && !obj.activeSelf)
                return obj;
        }

        var newObj = Instantiate(prefab, generatedRoot);
        newObj.name = prefab.name;
        pool[prefab].Add(newObj);
        return newObj;
    }

    /* -------------- */

    [ContextMenu("Clear Generated")]
    public void ClearGenerated()
    {
        if (generatedRoot == null) return;

        pool.Clear();
        activeObjects.Clear();

        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
        {
            var child = generatedRoot.GetChild(i).gameObject;
            #if UNITY_EDITOR
                if (!Application.isPlaying)
                    DestroyImmediate(child);
                else
                    Destroy(child);
            #else
                Destroy(child);
            #endif
        }
    }

    [ContextMenu("Hide Originals")]
    public void HideOriginals()
    {
        SetOriginalsActive(false);
    }

    [ContextMenu("Show Originals")]
    public void ShowOriginals()
    {
        SetOriginalsActive(true);
    }

    private void SetOriginalsActive(bool isActive)
    {
        if (originalRoots == null) return;

        foreach (var root in originalRoots)
        {
            if (root != null)
                root.gameObject.SetActive(isActive);
        }
    }
}