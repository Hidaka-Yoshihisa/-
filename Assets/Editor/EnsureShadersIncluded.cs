using UnityEditor;
using UnityEngine;

namespace RedHoodSurvivor.Editor
{
    public static class EnsureShadersIncluded
    {
        private static readonly string[] RequiredShaders =
        {
            "RedHood/StorybookToon",
            "RedHood/StorybookToonSurface",
            "RedHood/StorybookToonTextured",
            "RedHood/StorybookVfx",
            "Sprites/Default"
        };

        public static string RegisterCustomShaders()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                return "ERROR: GraphicsSettings.asset not found";
            }

            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null || !prop.isArray)
            {
                return "ERROR: m_AlwaysIncludedShaders missing";
            }

            int added = 0;
            foreach (string shaderName in RequiredShaders)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    return $"ERROR: Shader not found or compile error: {shaderName}";
                }

                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                    added++;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(assets[0]);
            AssetDatabase.SaveAssets();
            return $"ShadersOK | TotalIncluded={prop.arraySize} | NewlyAdded={added}";
        }
    }
}
