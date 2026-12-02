
using UnityEngine;
using System;
using System.Collections.Generic;

public class FloorGenerator : MonoBehaviour
{
    [Header("Generation settings")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed = 12345;

    [Header("Roots")]
    [SerializeField] private Transform slotsRoot;
    [SerializeField] private Transform generatedRoot;

    [Header("Original objects")]
    [SerializeField] private Transform[] originalRoots;

    // Пул созданных объектов.
    private readonly Dictionary<GameObject, List<GameObject>> pool = new();

    // Связь между слотом и созданным для него объектом.
    private readonly Dictionary<SlotScript, GameObject> activeBySlot = new();

    [ContextMenu("Generate")]
    public void Generate()
    {
        GenerateSlots(null);
    }

    [ContextMenu("Generate Floors")]
    public void GenerateFloors()
    {
        GenerateSlots(SlotType.Floor);
    }

    [ContextMenu("Generate Outer Walls")]
    public void GenerateOuterWalls()
    {
        GenerateSlots(SlotType.OuterWall);
    }

    [ContextMenu("Generate Inner Walls")]
    public void GenerateInnerWalls()
    {
        GenerateSlots(SlotType.InnerWall);
    }

    [ContextMenu("Generate Doorways")]
    public void GenerateDoorways()
    {
        GenerateSlots(SlotType.Doorway);
    }

    [ContextMenu("Generate Windows")]
    public void GenerateWindows()
    {
        GenerateSlots(SlotType.Window);
    }

    private void GenerateSlots(SlotType? selectedType)
    {
        if (!ValidateRoots())
            return;

        // Создаём новый seed, если включён случайный режим.
        if (useRandomSeed)
        {
            seed = unchecked(Environment.TickCount ^ GetEntityId().GetHashCode());
        }

        // Для отдельных категорий используем отдельную последовательность.
        int operationSeed = seed;

        if (selectedType.HasValue)
        {
            operationSeed = unchecked(seed * 31 + (int)selectedType.Value);
        }

        System.Random random = new System.Random(operationSeed);

        string generationName = selectedType.HasValue
            ? selectedType.Value.ToString()
            : "Full Floor";

        Debug.Log($"Начинаем генерацию: {generationName}. Seed: {seed}");

        // Если генерируем весь этаж — отключаем все предыдущие объекты.
        // Если только категорию — отключаем объекты только этой категории.
        PreparePreviousGeneration(selectedType);

        SlotScript[] slots = slotsRoot.GetComponentsInChildren<SlotScript>(
            includeInactive: false
        );

        int spawned = 0;
        int skipped = 0;

        foreach (SlotScript slot in slots)
        {
            if (slot == null)
                continue;

            // Если выбрана конкретная категория,
            // пропускаем все остальные типы слотов.
            if (selectedType.HasValue && slot.Type != selectedType.Value)
                continue;

            if (!slot.TryGetRandomVariant(random, out GameObject prefab))
            {
                skipped++;

                Debug.LogWarning(
                    $"Слот {slot.name} пропущен: нет разрешённых вариантов с положительным весом.",
                    slot
                );

                continue;
            }

            GameObject instance = GetFromPool(prefab);

            if (instance == null)
            {
                skipped++;
                continue;
            }

            // Исходная позиция слота.
            Vector3 finalPosition = slot.transform.position;

            // Дополнительный поворот вокруг вертикальной оси.
            Quaternion rotationOffset = Quaternion.AngleAxis(
                slot.YawOffset,
                transform.up
            );

            // Итоговая ориентация объекта.
            Quaternion finalRotation =
                rotationOffset * slot.transform.rotation;

            // Если назначена отдельная точка вращения,
            // корректируем позицию объекта.
            if (slot.RotationPivot != null)
            {
                Vector3 pivotPosition = slot.RotationPivot.position;

                finalPosition = pivotPosition +
                    rotationOffset * (finalPosition - pivotPosition);
            }

            instance.transform.SetPositionAndRotation(
                finalPosition,
                finalRotation
            );

        // Получаем компонент связи со слотом.
        GeneratedModule module =
            instance.GetComponent<GeneratedModule>();

        // Если компонента ещё нет — добавляем его.
        if (module == null)
        {
            module = instance.AddComponent<GeneratedModule>();
        }

        // Запоминаем исходный слот.
        module.Initialize(slot);

        instance.SetActive(true);

        activeBySlot[slot] = instance;

            spawned++;
        }

        Debug.Log(
            $"Генерация завершена: {generationName}. " +
            $"Активировано: {spawned}. Пропущено: {skipped}."
        );
    }

    private void PreparePreviousGeneration(SlotType? selectedType)
    {
        if (!selectedType.HasValue)
        {
            // Полная генерация: отключаем всё.
            foreach (GameObject obj in activeBySlot.Values)
            {
                if (obj != null)
                    obj.SetActive(false);
            }

            activeBySlot.Clear();
            return;
        }

        // Частичная генерация: отключаем только нужную категорию.
        List<SlotScript> slotsToRemove = new List<SlotScript>();

        foreach (var pair in activeBySlot)
        {
            SlotScript slot = pair.Key;
            GameObject obj = pair.Value;

            if (slot == null || slot.Type == selectedType.Value)
            {
                if (obj != null)
                    obj.SetActive(false);

                slotsToRemove.Add(slot);
            }
        }

        foreach (SlotScript slot in slotsToRemove)
        {
            activeBySlot.Remove(slot);
        }
    }

    private bool ValidateRoots()
    {
        if (slotsRoot == null)
        {
            Debug.LogError("Не назначен Slots Root.", this);
            return false;
        }

        if (generatedRoot == null)
        {
            Debug.LogError("Не назначен Generated Root.", this);
            return false;
        }

        if (slotsRoot == generatedRoot ||
            slotsRoot.IsChildOf(generatedRoot) ||
            generatedRoot.IsChildOf(slotsRoot))
        {
            Debug.LogError(
                "Slots Root и Generated Root не должны находиться друг внутри друга.",
                this
            );

            return false;
        }

        return true;
    }

    private GameObject GetFromPool(GameObject prefab)
    {
        if (prefab == null)
            return null;

        if (!pool.TryGetValue(prefab, out List<GameObject> objects))
        {
            objects = new List<GameObject>();
            pool.Add(prefab, objects);
        }

        foreach (GameObject obj in objects)
        {
            if (obj != null && !obj.activeSelf)
                return obj;
        }

        GameObject newObject = Instantiate(prefab, generatedRoot);
        newObject.name = prefab.name;

        objects.Add(newObject);

        return newObject;
    }

    [ContextMenu("Clear Generated")]
    public void ClearGenerated()
    {
        if (generatedRoot == null)
        {
            Debug.LogWarning("Не назначен Generated Root.", this);
            return;
        }

        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child = generatedRoot.GetChild(i).gameObject;

#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(child);
            else
                Destroy(child);
#else
            Destroy(child);
#endif
        }

        pool.Clear();
        activeBySlot.Clear();

        Debug.Log("Сгенерированные объекты очищены.", this);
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
        if (originalRoots == null)
            return;

        foreach (Transform root in originalRoots)
        {
            if (root != null)
                root.gameObject.SetActive(isActive);
        }
    }
}
