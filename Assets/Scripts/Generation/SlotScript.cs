
using UnityEngine;
using System;

public enum SlotType
{
    Floor,
    OuterWall,
    InnerWall,
    Doorway,
    Window
}

public class SlotScript : MonoBehaviour
{
    [Header("Slot Settings")]
    [SerializeField] private SlotType slotType;

    [Header("Available Variants")]
    [SerializeField] private GameObject[] variants;

    public SlotType Type => slotType;
    public GameObject[] Variants => variants;

    /// <summary>
    /// Выбирает случайный непустой вариант.
    /// Возвращает false, если доступных вариантов нет.
    /// </summary>
    public bool TryGetRandomVariant(System.Random random, out GameObject prefab)
    {
        prefab = null;

        if (random == null || variants == null || variants.Length == 0)
            return false;

        int validCount = 0;

        foreach (GameObject variant in variants)
        {
            if (variant != null)
                validCount++;
        }

        if (validCount == 0)
            return false;

        int selectedIndex = random.Next(validCount);

        for (int i = 0; i < variants.Length; i++)
        {
            if (variants[i] == null)
                continue;

            if (selectedIndex == 0)
            {
                prefab = variants[i];
                return true;
            }

            selectedIndex--;
        }

        return false;
    }

    public void CopyVariantsFrom(SlotScript other)
    {
        if (other == null)
            return;

        variants = other.variants;
    }
}
