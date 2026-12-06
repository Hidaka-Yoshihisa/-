using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace RedHoodSurvivor.Editor
{
    public static class JapaneseFontSetup
    {
        public const string SourceFontPath = "Assets/Fonts/NotoSansJP-VF.ttf";
        public const string TargetAssetPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/NotoSansJP SDF.asset";
        public const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public static string SetupJapaneseFont()
        {
            AssetDatabase.ImportAsset(SourceFontPath, ImportAssetOptions.ForceUpdate);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                return $"ERROR: Could not load source font at {SourceFontPath}";
            }

            TMP_Settings tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (tmpSettings == null)
            {
                return $"ERROR: Could not load TMP Settings at {TmpSettingsPath}";
            }

            SerializedObject settingsObj = new SerializedObject(tmpSettings);
            SerializedProperty defaultFontProp = settingsObj.FindProperty("m_defaultFontAsset");
            TMP_FontAsset prevDefault = defaultFontProp != null ? defaultFontProp.objectReferenceValue as TMP_FontAsset : null;

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TargetAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(TargetAssetPath);
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                48,
                6,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                return "ERROR: TMP_FontAsset.CreateFontAsset returned null";
            }

            fontAsset.name = "NotoSansJP SDF";
            fontAsset.isMultiAtlasTexturesEnabled = true;
            fontAsset.boldStyle = 1.0f;
            fontAsset.normalStyle = 0.25f;

            AssetDatabase.CreateAsset(fontAsset, TargetAssetPath);

            bool matPersisted = false;
            if (fontAsset.material != null)
            {
                fontAsset.material.name = "NotoSansJP SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                matPersisted = true;
            }

            int atlasPersistedCount = 0;
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex != null)
                    {
                        tex.name = i == 0 ? "NotoSansJP SDF Atlas" : $"NotoSansJP SDF Atlas {i}";
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);
                        atlasPersistedCount++;
                    }
                }
            }

            if (defaultFontProp != null)
            {
                defaultFontProp.objectReferenceValue = fontAsset;
            }

            SerializedProperty fallbackProp = settingsObj.FindProperty("m_fallbackFontAssets");
            if (fallbackProp != null && fallbackProp.isArray)
            {
                var fallbacks = new List<TMP_FontAsset>();
                for (int i = 0; i < fallbackProp.arraySize; i++)
                {
                    var existing = fallbackProp.GetArrayElementAtIndex(i).objectReferenceValue as TMP_FontAsset;
                    if (existing != null && existing != fontAsset && !fallbacks.Contains(existing))
                    {
                        fallbacks.Add(existing);
                    }
                }
                if (prevDefault != null && prevDefault != fontAsset && !fallbacks.Contains(prevDefault))
                {
                    fallbacks.Add(prevDefault);
                }

                fallbackProp.arraySize = fallbacks.Count;
                for (int i = 0; i < fallbacks.Count; i++)
                {
                    fallbackProp.GetArrayElementAtIndex(i).objectReferenceValue = fallbacks[i];
                }
            }

            settingsObj.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tmpSettings);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            bool addOk = fontAsset.TryAddCharacters("修羅ずきんLITTLE RED RAMPAGE戦闘民族の赤ずきんおばあちゃんの家百裂パンチラッシュ見切り覚醒！★", out string missing);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();

            TMP_FontAsset activeDefault = TMP_Settings.defaultFontAsset;
            int missingCount = string.IsNullOrEmpty(missing) ? 0 : missing.Length;
            return $"AssetCreated=True | MatPersisted={matPersisted} | AtlasPersisted={atlasPersistedCount > 0} ({atlasPersistedCount}) | MissingCount={missingCount} (AddOk={addOk}) | DefaultFontName={(activeDefault != null ? activeDefault.name : "NULL")}";
        }
    }
}
