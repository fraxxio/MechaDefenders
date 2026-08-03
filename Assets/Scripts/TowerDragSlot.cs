using UnityEngine;
using UnityEngine.EventSystems;

public class TowerDragSlot : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] GameObject towerPrefab;

    public void OnPointerDown(PointerEventData eventData)
    {
        TowerPlacementManager.Instance.BeginPlacement(towerPrefab);
    }
}
