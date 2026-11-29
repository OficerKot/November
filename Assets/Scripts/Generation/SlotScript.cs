using UnityEngine;

public class SlotScript : MonoBehaviour
{
    [SerializeField]
    private GameObject[] variants;

    public GameObject[] Variants => variants;

    public void CopyVariantsFrom(SlotScript other)
    {
        if (other == null) return;
        variants = other.variants;
    }
}