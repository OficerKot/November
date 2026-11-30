using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[Serializable]
public class SlotMapping
{
    [Tooltip("Контейнер с оригинальными стенами. Например: OuterWalls 2x1")]
    public Transform sourceRoot;

    [Tooltip("Префаб слота, из которого берутся Variants. Например: OWall(2x1)Slot")]
    public GameObject slotPrefab;

    [Tooltip("Контейнер, куда складывать созданные слоты. Например: Slots/WallSlots/O_2x1")]
    public Transform targetRoot;
}

public class WallToSlotConverter : MonoBehaviour
{
    [SerializeField]
    private SlotMapping[] mappings;

    [ContextMenu("Generate Slots")]
    public void GenerateSlots()
    {
#if UNITY_EDITOR
        if (mappings == null || mappings.Length == 0)
        {
            Debug.LogWarning("Не задано ни одной связки (mappings).");
            return;
        }

        int totalCreated = 0;

        foreach (var mapping in mappings)
        {
            if (mapping.sourceRoot == null || mapping.slotPrefab == null || mapping.targetRoot == null)
            {
                Debug.LogWarning("Пропущена связка: не все поля заполнены.");
                continue;
            }

            int created = 0;
            for (int i = 0; i < mapping.sourceRoot.childCount; i++)
            {
                var wall = mapping.sourceRoot.GetChild(i);

                // Пропускаем всё, что не похоже на стену (без MeshRenderer).
                if (wall.GetComponent<MeshRenderer>() == null)
                    continue;

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(mapping.slotPrefab);
                instance.name = wall.name + "_Slot";
                instance.transform.SetParent(mapping.targetRoot, true);
                instance.transform.position = wall.position;
                instance.transform.rotation = wall.rotation;
                instance.transform.localScale = wall.localScale;

                PrefabUtility.UnpackPrefabInstance(
                    instance,
                    PrefabUnpackMode.Completely,
                    InteractionMode.AutomatedAction);

                created++;
            }

            Debug.Log($"{mapping.sourceRoot.name} → создано слотов: {created}");
            totalCreated += created;
        }

        Debug.Log($"Всего создано слотов: {totalCreated}");
#else
        Debug.LogWarning("Генерация слотов доступна только в редакторе Unity.");
#endif
    }

    [ContextMenu("Setup Wall Rotation Pivots")]
    public void SetupWallRotationPivots()
    {
    #if UNITY_EDITOR

        if (mappings == null || mappings.Length == 0)
        {
            Debug.LogWarning("Mappings не настроены.");
            return;
        }

        int created = 0;
        int alreadyConfigured = 0;
        int notFound = 0;

        // Собираем все внешние слоты из настроенных контейнеров.
        var outerSlots =
            new System.Collections.Generic.HashSet<SlotScript>();

        // Запоминаем соответствия между слотами и исходными стенами.
        var matches =
            new System.Collections.Generic.Dictionary<SlotScript, Transform>();

        var ambiguousSlots =
            new System.Collections.Generic.HashSet<SlotScript>();

        foreach (var mapping in mappings)
        {
            if (mapping == null ||
                mapping.sourceRoot == null ||
                mapping.targetRoot == null)
            {
                continue;
            }

            SlotScript[] slots =
                mapping.targetRoot.GetComponentsInChildren<SlotScript>(true);

            foreach (SlotScript slot in slots)
            {
                // Пока исправляем только внешние стены.
                if (slot.Type != SlotType.OuterWall)
                    continue;

                outerSlots.Add(slot);

                foreach (Transform wall in mapping.sourceRoot)
                {
                    MeshFilter meshFilter =
                        wall.GetComponent<MeshFilter>();

                    if (meshFilter == null ||
                        meshFilter.sharedMesh == null)
                    {
                        continue;
                    }

                    // Проверяем название исходного объекта.
                    if (slot.name != wall.name + "_Slot")
                        continue;

                    // Проверяем совпадение исходных позиций.
                    float distance = Vector3.Distance(
                        slot.transform.position,
                        wall.position
                    );

                    if (distance > 0.01f)
                        continue;

                    // Не используем неоднозначные соответствия.
                    if (matches.TryGetValue(slot, out Transform previousWall))
                    {
                        if (previousWall != wall)
                            ambiguousSlots.Add(slot);
                    }
                    else
                    {
                        matches.Add(slot, wall);
                    }
                }
            }
        }

        foreach (SlotScript slot in outerSlots)
        {
            // Не трогаем уже настроенные точки вращения.
            if (slot.RotationPivot != null)
            {
                alreadyConfigured++;
                continue;
            }

            if (ambiguousSlots.Contains(slot) ||
                !matches.TryGetValue(slot, out Transform wall))
            {
                notFound++;

                Debug.LogWarning(
                    $"Не удалось однозначно найти исходную стену для {slot.name}.",
                    slot
                );

                continue;
            }

            MeshFilter meshFilter = wall.GetComponent<MeshFilter>();

            // Центр геометрии исходной модели в мировых координатах.
            Vector3 worldCenter = meshFilter.transform.TransformPoint(
                meshFilter.sharedMesh.bounds.center
            );

            // Создаём дополнительную точку вращения.
            GameObject pivotObject = new GameObject("RotationPivot");

            pivotObject.transform.SetParent(slot.transform, false);

            pivotObject.transform.position = worldCenter;

            Undo.RegisterCreatedObjectUndo(
                pivotObject,
                "Create Rotation Pivot"
            );

            Undo.RecordObject(slot, "Assign Rotation Pivot");

            slot.SetRotationPivot(pivotObject.transform);

            EditorUtility.SetDirty(slot);

            PrefabUtility.RecordPrefabInstancePropertyModifications(slot);

            created++;
        }

        Debug.Log(
            $"Настройка RotationPivot завершена.\n" +
            $"Создано: {created}\n" +
            $"Уже настроено: {alreadyConfigured}\n" +
            $"Не найдено соответствий: {notFound}"
        );

    #else

        Debug.LogWarning(
            "Настройка RotationPivot доступна только в редакторе Unity."
        );

    #endif
    }

}