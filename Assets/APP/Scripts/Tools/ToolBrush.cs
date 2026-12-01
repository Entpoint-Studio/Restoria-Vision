using UnityEngine;

public class ToolBrush : MonoBehaviour, IToolBrush
{
    [Header("Brush Setting (Optional)")]
    [SerializeField] private Texture2D brushTexture;
    [Range(0, 1)][SerializeField] private float brushScale = 0.5f;
    [Range(0, 1)][SerializeField] private float brushStrength = 0.5f;
    [SerializeField] private Color paintingColor = Color.white;
    [SerializeField] private float brushDepth = 0.03f;

    [Header("Raycast Setting")]
    [SerializeField] private Transform tipPoint;
    [SerializeField] private LayerMask hitLayers;
    [Header("GUI Setting")]
    [SerializeField] private bool showDebugGUI = true;

    public Texture2D GetBrush => brushTexture;
    public float BrushScale => brushScale;
    public float BrushStrength => brushStrength;
    public Color BrushColor => paintingColor;
    public Transform BrushTransform => transform;
    public float BrushDepth => brushDepth;

    public bool HasCleanableHit { get; private set; }
    public ICleanable HitCleanable { get; private set; }
    public RaycastHit LastHit { get; private set; }

    private Texture2D colorSwatch;

    private void Awake()
    {
        colorSwatch = new Texture2D(1, 1);
    }

    private void OnDestroy()
    {
        if (colorSwatch != null)
        {
            Destroy(colorSwatch);
        }
    }

    private void Update()
    {
        CheckAndCleanTipRaycast();
    }

    private void CheckAndCleanTipRaycast()
    {
        HasCleanableHit = false;
        HitCleanable = null;

        if (tipPoint == null) return;

        Vector3 origin = tipPoint.position;
        Vector3 direction = tipPoint.forward;
        float maxDistance = Mathf.Max(brushDepth, 0.001f);

        if (Physics.Raycast(origin, direction, out RaycastHit hit, maxDistance, hitLayers))
        {
            LastHit = hit;
            HitCleanable = hit.collider.GetComponentInParent<ICleanable>();
            HasCleanableHit = HitCleanable != null;

            Debug.DrawRay(origin, direction * hit.distance, HasCleanableHit ? Color.green : Color.yellow);
            if (HasCleanableHit)
            {
                HitCleanable.CleanSurface(
                    hit.point,
                    brushTexture,
                    hit.normal,
                    transform.up,
                    brushScale,
                    brushStrength
                );

                Debug.Log($"[ToolBrush] Membersihkan {hit.collider.gameObject.name} di titik {hit.point}");
            }
        }
        else
        {
            Debug.DrawRay(origin, direction * maxDistance, Color.red);
        }
    }
}