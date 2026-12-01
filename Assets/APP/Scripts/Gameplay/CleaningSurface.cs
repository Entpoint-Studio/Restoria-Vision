using System;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.PolySpatial;

public class CleaningSurface : MonoBehaviour, ICleanable
{
    [Header("Shader Setting")]
    [SerializeField] private Shader paintingShader;
    [SerializeField] private Shader maskShader;
    [SerializeField] private bool isFullShader = false;
    [SerializeField] private int textureSize = 512; // 512 atau 1024 lebih aman untuk real-time MarkDirty di PolySpatial
    private RenderTexture paintingMap;
    private RenderTexture maskMap;
    private Material paintingMaterial;
    private Material maskMaterial;
    private Material paintableMaterial;
    private Renderer rend;
    private Mesh mesh;
    private CommandBuffer cb;

    [Header("Mask Color Setting")]
    [SerializeField] private Color paintingColor = Color.white;

    [Header("Computeshader components")]
    [SerializeField] private ComputeShader progressShader;
    private ComputeBuffer cBuffer;
    private int[] analysisResult;
    private int kernelMain, kernelInit;
    public int maskPixel = 0;
    public int paintedPixel = 0;
    public float progress = 0;
    public bool isDirtRemoved = false;

    [Header("Material Integration")]
    [SerializeField] private float forceClearTreshold = 99f;
    [SerializeField] private string maskTexturePropertyName = "_SubMask";
    [SerializeField] private Texture2D maskTexture;

    public static event Action<ICleanable> OnCreated;
    public static event Action<ICleanable> OnForceClean;

    void Start()
    {
        SetupShader();
        maskPixel = CalculateTexture(maskMap);
        OnCreated?.Invoke(this);
    }

    private void SetupShader()
    {
        rend = GetComponent<Renderer>();
        mesh = GetComponent<MeshFilter>().sharedMesh;

        paintingMaterial = new Material(paintingShader);
        maskMaterial = new Material(maskShader);
        paintableMaterial = rend.material;

        paintingMap = CreateRenderTexture(textureSize);
        maskMap = CreateRenderTexture(textureSize);

        if (!isFullShader)
        {
            maskMaterial.SetTexture("_MaskTexture", maskTexture);
            paintingMaterial.SetTexture("_MaskTexture", maskTexture);
            paintableMaterial.SetTexture("_Mask", maskTexture);
        }

        cb = new CommandBuffer { name = $"SurfaceWorldPainter-{name}" };

        cb.SetRenderTarget(paintingMap);
        cb.ClearRenderTarget(true, true, Color.black);

        cb.SetRenderTarget(maskMap);
        cb.ClearRenderTarget(true, true, Color.black);
        cb.DrawMesh(mesh, transform.localToWorldMatrix, maskMaterial, 0, 0);

        Graphics.ExecuteCommandBuffer(cb);
        cb.Clear();

        // Wajib: beri tahu PolySpatial bahwa RenderTexture telah diisi/diubah
        PolySpatialObjectUtils.MarkDirty(paintingMap);
        PolySpatialObjectUtils.MarkDirty(maskMap);

        paintableMaterial.SetTexture(maskTexturePropertyName, paintingMap);
        if (isFullShader)
        {
            paintableMaterial.SetTexture("_Mask", maskMap);
            paintingMaterial.SetTexture("_MaskTexture", maskMap);
        }
    }

    private RenderTexture CreateRenderTexture(int size)
    {
        RenderTexture rt = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32)
        {
            filterMode = FilterMode.Bilinear,
        };
        rt.Create();
        return rt;
    }

    int CalculateTexture(RenderTexture rt)
    {
        kernelMain = progressShader.FindKernel("CSMain");
        kernelInit = progressShader.FindKernel("CSInit");
        cBuffer = new ComputeBuffer(1, sizeof(int));
        analysisResult = new int[1];

        progressShader.SetTexture(kernelMain, "InputImage", rt);
        progressShader.SetTexture(kernelInit, "InputImage", rt);
        progressShader.SetBuffer(kernelMain, "ResultBuffer", cBuffer);
        progressShader.SetBuffer(kernelInit, "ResultBuffer", cBuffer);

        progressShader.Dispatch(kernelInit, 1, 1, 1);
        progressShader.Dispatch(kernelMain, rt.width / 8, rt.height / 8, 1);

        cBuffer.GetData(analysisResult);

        cBuffer.Release();
        cBuffer = null;

        return analysisResult[0];
    }

    public void CleanSurface(Vector3 hitPoint, Texture2D brush, Vector3 hitNormal, Vector3 direction, float scale = 0.5f, float strength = 0.5f)
    {
        var tempPercentage = paintedPixel;

        paintingMaterial.SetTexture("_BrushTexture", brush);
        paintingMaterial.SetVector("_BrushPosition", hitPoint);
        paintingMaterial.SetVector("_PaintDirection", hitNormal);
        paintingMaterial.SetFloat("_BrushScale", scale);
        paintingMaterial.SetFloat("_BrushStrength", strength);
        paintingMaterial.SetColor("_PaintingColor", paintingColor);
        paintingMaterial.SetVector("_ToolDirection", direction);

        cb.Clear();
        cb.SetRenderTarget(paintingMap);
        cb.DrawMesh(mesh, transform.localToWorldMatrix, paintingMaterial, 0, 0);
        Graphics.ExecuteCommandBuffer(cb);

        // Wajib: sinkronkan hasil goresan kuas ke RealityKit
        PolySpatialObjectUtils.MarkDirty(paintingMap);

        paintedPixel = CalculateTexture(paintingMap);
        isDirtRemoved = paintedPixel > tempPercentage;
        if (GetCleaningProgress() > forceClearTreshold)
        {
            ForceClean();
            OnForceClean?.Invoke(this);
        }
    }

    public float GetCleaningProgress()
    {
        if (maskPixel == 0) return 0f;
        float currentProgress = ((float)paintedPixel / maskPixel) * 100f;
        progress = Mathf.Clamp(currentProgress, 0f, 100f);
        return progress;
    }

    public bool IsCleanable()
    {
        var parent = GetComponentInParent<ICleanPart>();
        if (parent != null) return parent.IsCleanable();
        return false;
    }

    private void OnDestroy()
    {
        if (paintingMap != null) paintingMap.Release();
        if (maskMap != null) maskMap.Release();
        if (paintingMaterial != null) Destroy(paintingMaterial);
        if (maskMaterial != null) Destroy(maskMaterial);
        cb?.Release();
    }

    public void ForceClean()
    {
        if (cb != null && paintingMap != null)
        {
            cb.Clear();
            cb.SetRenderTarget(paintingMap);
            cb.ClearRenderTarget(true, true, paintingColor);
            Graphics.ExecuteCommandBuffer(cb);

            // Wajib: sinkronkan hasil ForceClean ke RealityKit
            PolySpatialObjectUtils.MarkDirty(paintingMap);

            paintableMaterial.SetFloat("_DirtStrength", 0f);

            paintedPixel = maskPixel;
            progress = 100f;
        }
    }

    public void OnInteractDetected() { }
    public void OnInteractEnded() { }
    public void SetColliderEnable(bool isActive) { }

    public void ShowClue(bool isShowing)
    {
        paintableMaterial.SetFloat("_ClueStrength", isShowing ? 1f : 0f);
    }

    public bool IsDustRemoved()
    {
        if (progress == 100) return false;
        return isDirtRemoved;
    }
}