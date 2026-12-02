using System;
using System.Collections.Generic;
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

    [Header("Automatic Opening Rules")]
    [SerializeField, Range(0f, 0.45f)] private float openingEdgeMargin = 0.15f;
    [SerializeField, Min(0f)] private float openingCheckDepth = 0.35f;

    [ContextMenu("Generate Slots")]
    public void GenerateSlots()
    {
#if UNITY_EDITOR
        if (mappings == null || mappings.Length == 0)
        {
            Debug.LogWarning("Не задано ни одной связки (mappings).");
            return;
        }

        if (Application.isPlaying)
        {
            Debug.LogWarning("Создавай слоты вне Play Mode.", this);
            return;
        }

        var innerGeometry = new List<Vector3[]>();
        if (!TryCollectInnerGeometry(innerGeometry))
            return;

        // Предотвращаем случайное повторное создание слотов.
        foreach (var mapping in mappings)
        {
            if (mapping != null && mapping.targetRoot != null &&
                mapping.targetRoot.GetComponentsInChildren<SlotScript>(true).Length > 0)
            {
                Debug.LogWarning("В целевых контейнерах уже есть слоты. " +
                    "Удали старые слоты перед Generate Slots.", mapping.targetRoot);
                return;
            }
        }

        int totalCreated = 0;
        int checkedExterior = 0;
        int blockedExterior = 0;
        int missingGeometry = 0;

        foreach (var mapping in mappings)
        {
            if (mapping == null || mapping.sourceRoot == null || mapping.slotPrefab == null || mapping.targetRoot == null)
            {
                Debug.LogWarning("Пропущена связка: не все поля заполнены.");
                continue;
            }

            if (mapping.slotPrefab.GetComponent<SlotScript>() == null)
            {
                Debug.LogWarning("На корне префаба слота нет SlotScript.", mapping.slotPrefab);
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

                SlotScript slot = instance.GetComponent<SlotScript>();
                if (slot.Type == SlotType.OuterWall || slot.Type == SlotType.Window)
                {
                    checkedExterior++;
                    bool hasGeometry = TryIsOpeningBlocked(wall, innerGeometry, out bool blocked);
                    if (!hasGeometry)
                    {
                        missingGeometry++;
                        blocked = true;
                        Debug.LogWarning("Не удалось определить габариты внешней стены. " +
                            "Проёмы запрещены для безопасности: " + wall.name, wall);
                    }
                    slot.SetAllowOpenings(!blocked);
                    if (blocked) blockedExterior++;
                    EditorUtility.SetDirty(slot);
                }

                created++;
            }

            Debug.Log($"{mapping.sourceRoot.name} → создано слотов: {created}");
            totalCreated += created;
        }

        Debug.Log($"Всего создано слотов: {totalCreated}. " +
            $"Проверено внешних: {checkedExterior}. " +
            $"Проёмы запрещены: {blockedExterior}. " +
            $"Без геометрии: {missingGeometry}.");
#else
        Debug.LogWarning("Генерация слотов доступна только в редакторе Unity.");
#endif
    }

    #if UNITY_EDITOR
    // Анализируем исходную геометрию даже у скрытых объектов.
    // Не используем Collider.bounds: у выключенного коллайдера он пустой.
    private static Vector3[] GetCorners(Transform t, Vector3 center, Vector3 size)
    {
        var corners = new Vector3[8];
        int i = 0;
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 offset = Vector3.Scale(size * 0.5f, new Vector3(x, y, z));
            corners[i++] = t.TransformPoint(center + offset);
        }
        return corners;
    }

    private static List<Vector3[]> GetGeometry(Transform wall)
    {
        var result = new List<Vector3[]>();
        foreach (BoxCollider box in wall.GetComponentsInChildren<BoxCollider>(true))
        {
            if (box.isTrigger) continue;
            result.Add(GetCorners(box.transform, box.center, box.size));
        }
        // У исходного шаблона иногда нет коллайдеров.
        if (result.Count == 0)
        {
            foreach (MeshFilter mesh in wall.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh.sharedMesh == null) continue;
                Bounds b = mesh.sharedMesh.bounds;
                result.Add(GetCorners(mesh.transform, b.center, b.size));
            }
        }
        return result;
    }

    private bool TryCollectInnerGeometry(List<Vector3[]> result)
    {
        var visited = new HashSet<Transform>();
        bool foundMapping = false;
        foreach (var mapping in mappings)
        {
            if (mapping == null || mapping.sourceRoot == null || mapping.slotPrefab == null)
                continue;
            SlotScript slot = mapping.slotPrefab.GetComponent<SlotScript>();
            if (slot == null || slot.Type != SlotType.InnerWall) continue;
            foundMapping = true;
            foreach (Transform wall in mapping.sourceRoot)
            {
                if (wall.GetComponent<MeshRenderer>() == null || !visited.Add(wall)) continue;
                var geometry = GetGeometry(wall);
                if (geometry.Count == 0)
                {
                    Debug.LogError("Нет геометрии внутренней стены: " + wall.name, wall);
                    return false;
                }
                result.AddRange(geometry);
            }
        }
        if (!foundMapping || result.Count == 0)
        {
            Debug.LogError("Не найдены исходные внутренние стены. Проверь Mappings " +
                "и Slot Type = InnerWall на префабах слотов.", this);
            return false;
        }
        return true;
    }

    private static void Project(Vector3[] corners, Vector3 axis, Vector3 origin,
        out float min, out float max)
    {
        min = float.PositiveInfinity;
        max = float.NegativeInfinity;
        foreach (Vector3 corner in corners)
        {
            float value = Vector3.Dot(corner - origin, axis);
            min = Mathf.Min(min, value);
            max = Mathf.Max(max, value);
        }
    }

    private static bool Overlaps(Vector3[] corners, Vector3 axis, Vector3 origin,
        float min, float max)
    {
        Project(corners, axis, origin, out float otherMin, out float otherMax);
        return otherMax > min + 0.0001f && otherMin < max - 0.0001f;
    }

    private bool TryIsOpeningBlocked(Transform wall, List<Vector3[]> innerGeometry,
        out bool blocked)
    {
        blocked = false;
        var geometry = GetGeometry(wall);
        Vector3[] main = null;
        Vector3 tangent = Vector3.zero;
        float bestScore = 0f;
        // Выбираем основной короб стены по площади вертикальной грани.
        // Оси берём из геометрии, а не из pivot или сторон света.
        foreach (Vector3[] corners in geometry)
        {
            Vector3 longest = Vector3.zero;
            foreach (int i in new[] { 1, 2, 4 })
            {
                Vector3 edge = Vector3.ProjectOnPlane(corners[i] - corners[0], Vector3.up);
                if (edge.sqrMagnitude > longest.sqrMagnitude) longest = edge;
            }
            Project(corners, Vector3.up, corners[0], out float low, out float high);
            float score = longest.magnitude * (high - low);
            if (score > bestScore)
            {
                bestScore = score;
                main = corners;
                tangent = longest.normalized;
            }
        }
        if (main == null || tangent.sqrMagnitude < 0.5f) return false;

        Vector3 normal = Vector3.Cross(Vector3.up, tangent).normalized;
        Vector3 origin = main[0];
        Project(main, tangent, origin, out float left, out float right);
        Project(main, normal, origin, out float near, out float far);
        Project(main, Vector3.up, origin, out float bottom, out float top);
        float margin = (right - left) * Mathf.Clamp(openingEdgeMargin, 0f, 0.45f);
        float verticalMargin = (top - bottom) * 0.1f;
        float depth = Mathf.Max(0f, openingCheckDepth);

        foreach (Vector3[] inner in innerGeometry)
        {
            if (Overlaps(inner, tangent, origin, left + margin, right - margin) &&
                Overlaps(inner, normal, origin, near - depth, far + depth) &&
                Overlaps(inner, Vector3.up, origin, bottom + verticalMargin, top - verticalMargin))
            {
                blocked = true;
                break;
            }
        }
        return true;
    }
    #endif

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