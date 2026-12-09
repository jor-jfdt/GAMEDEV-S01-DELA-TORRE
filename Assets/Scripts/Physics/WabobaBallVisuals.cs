using UnityEngine;
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
#endif

[RequireComponent(typeof(MeshRenderer))]
public class WabobaBallVisuals : MonoBehaviour
{
    [Header("Two-Panel Waboba Mini Palette")]
    public Color mintPanelColor = new Color(0.30f, 0.77f, 0.59f, 1f);
    public Color logoCreamWhite = new Color(0.96f, 0.97f, 0.95f, 1f);
    public Color flameCoralRed = new Color(0.90f, 0.29f, 0.22f, 1f);
    public Color flameSandCream = new Color(0.95f, 0.84f, 0.58f, 1f);
    public Color flameSeaTeal = new Color(0.22f, 0.65f, 0.64f, 1f);
    public Color seamThreadColor = new Color(0.16f, 0.45f, 0.38f, 1f);

#if UNITY_EDITOR
    [ContextMenu("Bake Waboba Mini Material To Disk")]
    public void BakeWabobaMiniMaterialToDisk()
    {
        const int width = 512;
        const int height = 256;
        int totalPixels = width * height;

        Color32[] albedoPixels = new Color32[totalPixels];
        float[] heightField = new float[totalPixels];

        Color32 mint32 = mintPanelColor;
        Color32 logo32 = logoCreamWhite;
        Color32 coral32 = flameCoralRed;
        Color32 sand32 = flameSandCream;
        Color32 teal32 = flameSeaTeal;
        Color32 thread32 = seamThreadColor;
        Color32 seamGroove32 = Color.Lerp(mintPanelColor, flameSeaTeal, 0.5f) * 0.78f;

        for (int py = 0; py < height; py++)
        {
            float v = (float)py / height;
            float phi = v * Mathf.PI;
            float sinPhi = Mathf.Sin(phi);
            float y = -Mathf.Cos(phi);
            int rowOffset = py * width;

            for (int px = 0; px < width; px++)
            {
                float u = (float)px / width;
                float theta = u * Mathf.PI * 2f;
                float x = sinPhi * Mathf.Cos(theta);
                float z = sinPhi * Mathf.Sin(theta);

                float seamValue = x + 0.36f * (y * y - z * z);
                float absSeam = Mathf.Abs(seamValue);
                float fabricGrain = (Mathf.Sin(px * 1.8f) * Mathf.Cos(py * 1.8f)) * 0.015f;

                int idx = rowOffset + px;
                float bumpHeight = fabricGrain;

                if (absSeam < 0.026f)
                {
                    float stitchWave = Mathf.Sin((y + z) * 95f);
                    bool isThread = stitchWave > 0.35f && absSeam < 0.017f;
                    albedoPixels[idx] = isThread ? thread32 : seamGroove32;
                    bumpHeight = isThread ? 0.25f : -0.65f;
                }
                else if (seamValue > 0f)
                {
                    albedoPixels[idx] = mint32;

                    if (x > 0.55f)
                    {
                        float invX = 1f / Mathf.Max(0.2f, x);
                        float lx = -z * invX;
                        float ly = y * invX;

                        if (IsInsideWabobaMark(lx, ly))
                        {
                            albedoPixels[idx] = logo32;
                            bumpHeight += 0.08f;
                        }
                    }
                }
                else
                {
                    float warpX = x * 3.4f + Mathf.Sin(y * 4.5f + z * 3.2f) * 1.15f;
                    float warpY = y * 4.2f + Mathf.Cos(x * 3.8f - z * 4.1f) * 1.10f;
                    float wave = Mathf.Sin(warpX + Mathf.Sin(warpY * 1.6f))
                               + 0.55f * Mathf.Cos(warpY * 2.1f - warpX * 0.8f);

                    if (wave > 0.38f)
                        albedoPixels[idx] = coral32;
                    else if (wave > -0.22f)
                        albedoPixels[idx] = sand32;
                    else
                        albedoPixels[idx] = teal32;
                }

                heightField[idx] = bumpHeight;
            }
        }

        Texture2D albedoTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        albedoTex.SetPixels32(albedoPixels);
        albedoTex.Apply(false, false);

        Texture2D normalTex = BuildNormalMapFast(heightField, width, height, 2.2f);

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");

        string albedoPath = "Assets/Materials/WabobaMini_Albedo.png";
        string normalPath = "Assets/Materials/WabobaMini_Normal.png";
        string matPath = "Assets/Materials/Mat_WabobaMini.mat";

        File.WriteAllBytes(albedoPath, albedoTex.EncodeToPNG());
        File.WriteAllBytes(normalPath, normalTex.EncodeToPNG());

        DestroyImmediate(albedoTex);
        DestroyImmediate(normalTex);

        AssetDatabase.Refresh();

        TextureImporter albedoImporter = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
        if (albedoImporter != null)
        {
            albedoImporter.wrapMode = TextureWrapMode.Repeat;
            albedoImporter.SaveAndReimport();
        }

        TextureImporter normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (normalImporter != null)
        {
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.wrapMode = TextureWrapMode.Repeat;
            normalImporter.SaveAndReimport();
        }

        Texture2D savedAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        Texture2D savedNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

        if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null)
            AssetDatabase.DeleteAsset(matPath);

        Material ballMat = new Material(Shader.Find("Standard"));
        ballMat.mainTexture = savedAlbedo;
        ballMat.EnableKeyword("_NORMALMAP");
        ballMat.SetTexture("_BumpMap", savedNormal);
        ballMat.SetFloat("_BumpScale", 0.65f);
        ballMat.SetFloat("_Metallic", 0f);
        ballMat.SetFloat("_Glossiness", 0.22f);

        AssetDatabase.CreateAsset(ballMat, matPath);
        AssetDatabase.SaveAssets();

        MeshRenderer mr = GetComponent<MeshRenderer>();
        mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        EditorUtility.SetDirty(mr);

        Debug.Log("[Waboba] Baked Mat_WabobaMini.mat to Assets/Materials/. You can now remove WabobaBallVisuals.");
    }

    private bool IsInsideWabobaMark(float lx, float ly)
    {
        if (lx >= -0.44f && lx <= 0.44f && ly >= -0.02f && ly <= 0.28f)
        {
            float t = (lx + 0.42f) / 0.84f;
            float wCurve = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.16f;
            float arcLift = (1f - t) * 0.08f;
            if (Mathf.Abs(ly - (wCurve + arcLift)) < 0.032f)
                return true;
        }

        if (ly >= -0.14f && ly <= -0.07f)
        {
            if ((lx >= -0.22f && lx <= -0.08f) ||
                (lx >= -0.04f && lx <= 0.02f) ||
                (lx >= 0.06f && lx <= 0.18f) ||
                (lx >= 0.22f && lx <= 0.28f))
            {
                return true;
            }
        }

        return false;
    }

    private Texture2D BuildNormalMapFast(float[] heights, int w, int h, float strength)
    {
        Color32[] normPixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            int y0 = Mathf.Max(0, y - 1) * w;
            int y1 = Mathf.Min(h - 1, y + 1) * w;
            int row = y * w;

            for (int x = 0; x < w; x++)
            {
                int x0 = (x - 1 + w) % w;
                int x1 = (x + 1) % w;

                float dx = (heights[row + x1] - heights[row + x0]) * strength;
                float dy = (heights[y1 + x] - heights[y0 + x]) * strength;

                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                normPixels[row + x] = new Color32(
                    (byte)((n.x * 0.5f + 0.5f) * 255f),
                    (byte)((n.y * 0.5f + 0.5f) * 255f),
                    (byte)((n.z * 0.5f + 0.5f) * 255f),
                    255
                );
            }
        }

        Texture2D norm = new Texture2D(w, h, TextureFormat.RGBA32, false);
        norm.SetPixels32(normPixels);
        norm.Apply(false, false);
        return norm;
    }
#endif
}