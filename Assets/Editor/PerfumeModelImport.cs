using UnityEditor;

/// <summary>
/// Import rules for the Blender models and generated textures under Assets/Perfume/Models: materials
/// stay embedded only so each slot keeps its Blender name (the builder replaces them by that name),
/// no animation, cameras or lights, readable meshes (the world builder combines them), textures at most 1024 px except the
/// bottle label (2048, sharper ASTC for the text).
/// </summary>
class PerfumeModelImport : AssetPostprocessor
{
    const string k_Root = "Assets/Perfume/Models/";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(k_Root))
            return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importBlendShapes = false;
        importer.isReadable = true;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.importNormals = ModelImporterNormals.Import;
        importer.useFileScale = true;
        importer.globalScale = 1f;
        importer.addCollider = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(k_Root))
            return;
        var importer = (TextureImporter)assetImporter;
        var label = assetPath.Contains("MG_Label");
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.alphaIsTransparency = assetPath.Contains("Petal");
        importer.maxTextureSize = label ? 2048 : 1024;
        importer.wrapMode = label ? UnityEngine.TextureWrapMode.Clamp : UnityEngine.TextureWrapMode.Repeat;
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = importer.maxTextureSize;
        android.format = label ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
        importer.SetPlatformTextureSettings(android);
    }
}
