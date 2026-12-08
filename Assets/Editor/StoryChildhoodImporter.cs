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
        if (!assetPath.Replace('\\', '/').Contains("Assets/Resources/Story/Childhood/"))
            return;

        var ti = assetImporter as TextureImporter;
        if (ti == null) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.spritePixelsPerUnit = 100f;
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
