using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class GeneratedModule : MonoBehaviour
{
    [SerializeField] private SlotScript sourceSlot;

    public SlotScript SourceSlot => sourceSlot;

    public void Initialize(SlotScript slot)
    {
        sourceSlot = slot;
    }

    [ContextMenu("Select Source Slot")]
    private void SelectSourceSlot()
    {
#if UNITY_EDITOR
        if (sourceSlot == null)
        {
            Debug.LogWarning("Исходный слот не назначен.");
            return;
        }

        Selection.activeGameObject = sourceSlot.gameObject;
        EditorGUIUtility.PingObject(sourceSlot.gameObject);
#endif
    }
}
