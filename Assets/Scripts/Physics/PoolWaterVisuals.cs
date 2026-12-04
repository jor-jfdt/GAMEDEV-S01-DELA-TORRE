using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class PoolWaterVisuals : MonoBehaviour
{
    [Header("Wave Ripple Settings")]
    public Vector2 primaryWaveSpeed = new Vector2(0.03f, 0.05f);
    public Vector2 secondaryWaveSpeed = new Vector2(-0.04f, 0.02f);
    [Range(0.1f, 2f)] public float rippleStrength = 0.65f;

    private Material waterMat;
    private Vector2 offset1;
    private Vector2 offset2;

    private void Start()
    {
        waterMat = GetComponent<MeshRenderer>().material;

        // Generate a seamless procedural normal map for pool ripples
        Texture2D rippleNormal = GenerateSeamlessRippleNormal(128);

        waterMat.EnableKeyword("_NORMALMAP");
        waterMat.EnableKeyword("_DETAIL_MULX2");

        waterMat.SetTexture("_BumpMap", rippleNormal);
        waterMat.SetFloat("_BumpScale", rippleStrength);

        waterMat.SetTexture("_DetailNormalMap", rippleNormal);
        waterMat.SetFloat("_DetailNormalMapScale", rippleStrength * 0.8f);
        waterMat.SetTextureScale("_DetailNormalMap", new Vector2(1.7f, 1.7f));
    }

    private void Update()
    {
        if (waterMat == null) return;

        offset1 += primaryWaveSpeed * Time.deltaTime;
        offset2 += secondaryWaveSpeed * Time.deltaTime;

        waterMat.SetTextureOffset("_BumpMap", offset1);
        waterMat.SetTextureOffset("_DetailNormalMap", offset2);
    }

    private Texture2D GenerateSeamlessRippleNormal(int size)
    {
        float[,] heights = new float[size, size];

        // Layer periodic sine/cosine waves so edges tile seamlessly
        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size * Mathf.PI * 2f;
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size * Mathf.PI * 2f;
                float h = Mathf.Sin(u * 2f + Mathf.Cos(v * 2f)) * 0.5f
                        + Mathf.Cos(v * 3f - Mathf.Sin(u * 2f)) * 0.35f
                        + Mathf.Sin((u + v) * 4f) * 0.15f;
                heights[x, y] = h;
            }
        }

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            int yPrev = (y - 1 + size) % size;
            int yNext = (y + 1) % size;

            for (int x = 0; x < size; x++)
            {
                int xPrev = (x - 1 + size) % size;
                int xNext = (x + 1) % size;

                float dx = (heights[xNext, y] - heights[xPrev, y]) * 1.5f;
                float dy = (heights[x, yNext] - heights[x, yPrev]) * 1.5f;

                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                tex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
            }
        }

        tex.Apply();
        return tex;
    }
}