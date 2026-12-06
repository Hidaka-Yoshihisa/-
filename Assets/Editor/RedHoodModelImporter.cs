using UnityEditor;
using UnityEngine;

namespace RedHoodSurvivor.Editor
{
    /// <summary>
    /// Configures consistent import settings for the Blender-authored RedHood_Rossi FBX
    /// and its 1024x1024 normal / awakened face textures.
    /// </summary>
    public class RedHoodModelImporter : AssetPostprocessor
    {
        private const string FbxPath = "Assets/Resources/Models/RedHood_Rossi.fbx";
        private const string CharTexPrefix = "Assets/Resources/Models/RedHood_CharTex";
        private const string CharNormPrefix = "Assets/Resources/Models/RedHood_CharNormal";
        private const string CapeNormPrefix = "Assets/Resources/Models/RedHood_CapeNormal";
        private const string FacePrefix = "Assets/Resources/Models/RedHood_FaceTex";
        private const string EyeIrisPrefix = "Assets/Resources/Models/RedHood_EyeIris";
        private const string HairPrefix = "Assets/Resources/Models/RedHood_HairTex";
        private const string CapePrefix = "Assets/Resources/Models/RedHood_CapeTex";
        private const string SkirtPrefix = "Assets/Resources/Models/RedHood_SkirtTex";

        void OnPreprocessModel()
        {
            if (assetPath != FbxPath) return;

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1.0f;
            importer.useFileScale = true;
            importer.importBlendShapes = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.isReadable = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }

        void OnPreprocessTexture()
        {
            bool isNormal = assetPath.StartsWith(CharNormPrefix) || assetPath.StartsWith(CapeNormPrefix);
            if (isNormal)
            {
                var nImporter = (TextureImporter)assetImporter;
                nImporter.textureType = TextureImporterType.NormalMap;
                nImporter.mipmapEnabled = true;
                nImporter.maxTextureSize = 2048;
                nImporter.wrapMode = TextureWrapMode.Clamp;
                return;
            }

            bool is2K = assetPath.StartsWith(CharTexPrefix) || assetPath.StartsWith(CapePrefix);
            bool isEye = assetPath.StartsWith(EyeIrisPrefix);
            bool isCharTex = is2K || assetPath.StartsWith(FacePrefix) || assetPath.StartsWith(HairPrefix) || assetPath.StartsWith(SkirtPrefix) || isEye;
            if (!isCharTex) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = is2K ? 2048 : (isEye ? 512 : 1024);
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
