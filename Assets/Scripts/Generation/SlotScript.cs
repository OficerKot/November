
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

    [Header("Rotation Settings")]
    [SerializeField] private float yawOffset = 0f;
    [SerializeField] private Transform rotationPivot;

    [Header("Available Variants")]
    [SerializeField] private GameObject[] variants;

    [Header("Variant Weights")]
    [SerializeField] private int[] variantWeights;

    [Header("Automatic Opening Rules")]
    [SerializeField] private bool allowOpenings = true;

    public bool AllowOpenings => allowOpenings;

    public void SetAllowOpenings(bool value)
    {
        allowOpenings = value;
    }

    private bool IsVariantAllowed(GameObject prefab)
    {
        if (prefab == null)
            return false;

        if (allowOpenings || (slotType != SlotType.OuterWall &&
                              slotType != SlotType.Window))
            return true;

        return !ModuleInfo.RequiresOpening(prefab);
    }

    public SlotType Type => slotType;
    public GameObject[] Variants => variants;
    public float YawOffset => yawOffset;
    public Transform RotationPivot => rotationPivot;
    public void SetRotationPivot(Transform pivot)
    {
        rotationPivot = pivot;
    }

    private int GetVariantWeight(int index)
    {
        // Если вес не задан, используем стандартный вес 1.
        if (variantWeights == null ||
            index >= variantWeights.Length)
        {
            return 1;
        }

        // Отрицательные значения считаем нулевыми.
        return Mathf.Max(0, variantWeights[index]);
    }

    public bool TryGetRandomVariant(
        System.Random random,
        out GameObject prefab)
    {
        prefab = null;

        if (random == null ||
            variants == null ||
            variants.Length == 0)
        {
            return false;
        }

        // Считаем суммарный вес доступных вариантов.
        double totalWeight = 0;

        for (int i = 0; i < variants.Length; i++)
        {
            if (!IsVariantAllowed(variants[i]))
                continue;

            totalWeight += GetVariantWeight(i);
        }

        // Если все варианты имеют нулевой вес,
        // ничего не генерируем.
        if (totalWeight <= 0)
            return false;

        // Выбираем случайное число внутри суммы весов.
        double randomValue = random.NextDouble() * totalWeight;

        for (int i = 0; i < variants.Length; i++)
        {
            if (!IsVariantAllowed(variants[i]))
                continue;

            int weight = GetVariantWeight(i);

            if (weight <= 0)
                continue;

            if (randomValue < weight)
            {
                prefab = variants[i];
                return true;
            }

            randomValue -= weight;
        }

        return false;
    }

    public void CopyVariantsFrom(SlotScript other)
    {
        if (other == null)
            return;

        variants = other.variants != null
            ? (GameObject[])other.variants.Clone()
            : null;

        variantWeights = other.variantWeights != null
            ? (int[])other.variantWeights.Clone()
            : null;
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            0.15f
        );

        Gizmos.DrawLine(
            transform.position,
            transform.position + Vector3.up
        );

        if (rotationPivot != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                rotationPivot.position,
                0.15f
            );

            Gizmos.DrawLine(
                transform.position,
                rotationPivot.position
            );
        }
    }
}
