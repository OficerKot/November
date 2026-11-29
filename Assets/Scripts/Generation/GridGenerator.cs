using UnityEngine;

public class GridGenerator : MonoBehaviour
{
    [Header("Префабы")]
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject cornerPrefab;

    [Header("Куда складывать")]
    [SerializeField] private Transform generatedRoot;

    [Header("Настройки карты")]
    private int[,] map = new int[,]
    {
        { 0, 0, 0, 0, 0 },
        { 0, 1, 1, 1, 0 },
        { 0, 1, 1, 1, 0 },
        { 0, 1, 1, 1, 0 },
        { 0, 0, 0, 0, 0 }
    };

    private float cellSize = 2f;

    [ContextMenu("Generate Grid")]
    public void GenerateGrid()
    {
        if (generatedRoot == null || floorPrefab == null || wallPrefab == null || cornerPrefab == null)
        {
            Debug.LogError("Не все поля заполнены в GridGenerator!");
            return;
        }

        // Очищаем старые объекты (если есть)
        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(generatedRoot.GetChild(i).gameObject);
        }

        int width = map.GetLength(0);
        int height = map.GetLength(1);

        float half = cellSize / 2f; // Это 1 юнит. Поможет ставить стены на границы.

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                if (map[x, z] == 1)
                {
                    Vector3 floorPos = new Vector3(x * cellSize, 0, z * cellSize);

                    // 1. Ставим пол
                    Instantiate(floorPrefab, floorPos, floorPrefab.transform.rotation, generatedRoot);

                    // Проверяем соседей
                    bool hasNorth = IsFloor(x, z + 1);
                    bool hasSouth = IsFloor(x, z - 1);
                    bool hasEast  = IsFloor(x + 1, z);
                    bool hasWest  = IsFloor(x - 1, z);

                    if (!hasNorth) {
                        var w = Instantiate(wallPrefab, floorPos + new Vector3(0, 0, half), wallPrefab.transform.rotation, generatedRoot);
                        w.transform.Rotate(new Vector3(0, 90f, 0), Space.World);
                    }
                    if (!hasSouth) {
                        var w = Instantiate(wallPrefab, floorPos + new Vector3(0, 0, -half), wallPrefab.transform.rotation, generatedRoot);
                        w.transform.Rotate(new Vector3(0, 90f, 0), Space.World);
                    }
                    if (!hasEast) {
                        var w = Instantiate(wallPrefab, floorPos + new Vector3(half, 0, 0), wallPrefab.transform.rotation, generatedRoot);
                        w.transform.Rotate(new Vector3(0, 90f, 0), Space.World);
                    }
                    if (!hasWest) {
                        var w = Instantiate(wallPrefab, floorPos + new Vector3(-half, 0, 0), wallPrefab.transform.rotation, generatedRoot);
                        w.transform.Rotate(new Vector3(0, 90f, 0), Space.World);
                    }
                }
            }
        }

        Debug.Log("Сетка успешно сгенерирована!");
    }

    private bool IsFloor(int x, int z)
    {
        if (x < 0 || x >= map.GetLength(0) || z < 0 || z >= map.GetLength(1))
            return false;
        return map[x, z] == 1;
    }
}