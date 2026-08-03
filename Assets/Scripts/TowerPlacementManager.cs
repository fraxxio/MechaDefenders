using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TowerPlacementManager : MonoBehaviour
{
    public static TowerPlacementManager Instance { get; private set; }

    [SerializeField] LayerMask groundMask;
    [SerializeField] LayerMask blockedMask; // Track, Obstacle, Turret
    [SerializeField] float placeRadius = 0.4f; // ponytail: tune to tile size
    [SerializeField] Transform towersParent;

    Camera cam;
    GameObject prefab;
    GameObject ghost;
    Renderer[] ghostRenderers;
    MaterialPropertyBlock mpb;

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
        mpb = new MaterialPropertyBlock();
    }

    // Called by TowerDragSlot on pointer down over a UI slot.
    public void BeginPlacement(GameObject towerPrefab)
    {
        if (ghost != null) Destroy(ghost);
        prefab = towerPrefab;
        ghost = Instantiate(towerPrefab);
        foreach (var c in ghost.GetComponentsInChildren<Collider>()) c.enabled = false;
        ghostRenderers = ghost.GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        if (ghost == null || Mouse.current == null) return;

        // Over UI = cancel zone while dragging.
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool valid = false;
        Vector3 point = default;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!overUI && Physics.Raycast(ray, out RaycastHit hit, 500f, groundMask | blockedMask))
        {
            point = hit.point;
            ghost.SetActive(true);
            ghost.transform.position = point;
            bool onGround = ((1 << hit.collider.gameObject.layer) & groundMask) != 0;
            valid = onGround && !Physics.CheckSphere(point + Vector3.up * placeRadius, placeRadius, blockedMask);
            Tint(valid ? Color.green : Color.red);
        }
        else
        {
            ghost.SetActive(false);
        }

        if (!Mouse.current.leftButton.isPressed)
        {
            if (valid) Place(point);
            Destroy(ghost);
            ghost = null;
        }
    }

    void Tint(Color color)
    {
        foreach (var r in ghostRenderers)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", color);
            r.SetPropertyBlock(mpb);
        }
    }

    void Place(Vector3 point)
    {
        var tower = Instantiate(prefab, point, Quaternion.identity, towersParent);
        tower.tag = "Tower";
        int turretLayer = LayerMask.NameToLayer("Turret");
        foreach (var t in tower.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = turretLayer;
        // Kenney prefabs ship without colliders; one is needed to block stacking.
        if (tower.GetComponentInChildren<Collider>() == null)
        {
            var box = tower.AddComponent<BoxCollider>();
            var rend = tower.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                box.center = tower.transform.InverseTransformPoint(rend.bounds.center);
                box.size = rend.bounds.size;
            }
        }
    }
}
