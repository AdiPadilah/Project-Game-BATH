using UnityEditor;
using UnityEngine;

/// <summary>
/// StoryChildhoodImporter — Memastikan seluruh aset cerita & flashback di Resources/Story/Childhood
/// otomatis di-import sebagai Sprite (Single, Alpha Transparency, No Mipmaps).
/// </summary>
public class StoryChildhoodImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        string norm = assetPath.Replace('\\', '/');
        if (!norm.Contains("Assets/Resources/Story/Childhood/"))
            return;

        var ti = assetImporter as TextureImporter;
        if (ti == null) return;

        string fileName = System.IO.Path.GetFileNameWithoutExtension(norm);
        bool isPixelEnv = norm.Contains("/Env/") || norm.Contains("/Town/");
        bool isSoftGlow = fileName.StartsWith("radial_glow");
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = (isPixelEnv && !isSoftGlow) ? FilterMode.Point : FilterMode.Bilinear;
        if (fileName == "solid_white_4x4") ti.spritePixelsPerUnit = 4f;
        else if (isSoftGlow) ti.spritePixelsPerUnit = 48f;
        else ti.spritePixelsPerUnit = 100f;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
    }

    [MenuItem("Tools/REIMPORT STORY & CHILDHOOD ASSETS")]
    public static void ReimportStoryChildhoodAssets()
    {
        AssetDatabase.ImportAsset("Assets/Resources/Story/Childhood", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        Debug.Log("<color=cyan>[StoryChildhoodImporter] ✓ Seluruh sprite Aether Kecil, Elora, & Istana Asteria berhasil di-import!</color>");
    }
}
