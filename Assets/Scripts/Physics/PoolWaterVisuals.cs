using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class PoolWaterVisuals : MonoBehaviour
{
    [Header("Water Appearance")]
    public Color waterTint = new Color(0.06f, 0.58f, 0.78f, 1f);
    [Range(0.15f, 0.85f)] public float waterOpacity = 0.36f;
    [Range(0.1f, 2.5f)] public float rippleStrength = 1.15f;

    [Header("Wave Ripple Speed")]
    public Vector2 primaryWaveSpeed = new Vector2(0.04f, 0.06f);
    public Vector2 secondaryWaveSpeed = new Vector2(-0.05f, 0.03f);

    private Material waterMat;
    private Vector2 offset1;
    private Vector2 offset2;

    private void Start()
    {
        waterMat = GetComponent<MeshRenderer>().material;

        Color col = waterTint;
        col.a = waterOpacity;
        waterMat.color = col;

        waterMat.SetFloat("_BumpScale", rippleStrength);
        waterMat.SetFloat("_DetailNormalMapScale", rippleStrength * 0.85f);
    }

    private void Update()
    {
        if (waterMat == null) return;

        offset1 += primaryWaveSpeed * Time.deltaTime;
        offset2 += secondaryWaveSpeed * Time.deltaTime;

        waterMat.SetTextureOffset("_MainTex", offset1);
        waterMat.SetTextureOffset("_BumpMap", offset1);
        waterMat.SetTextureOffset("_DetailNormalMap", offset2);
    }
}