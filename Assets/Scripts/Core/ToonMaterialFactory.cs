using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Shared toon material factory reading exclusively from Palette and StorybookToon shaders.
    /// </summary>
    public static class ToonMaterialFactory
    {
        public static Material CreateToon(Color baseColor, float outlineWidth = 2.2f, float rimStrength = 0.22f, Color? emission = null)
        {
            Shader shader = Shader.Find("RedHood/StorybookToon");
            if (shader == null)
            {
                Debug.LogError("Shader 'RedHood/StorybookToon' missing.");
                return null;
            }
            var mat = new Material(shader);
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowTint", Palette.Shadow);
            mat.SetColor("_RimColor", Palette.SunDay);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetColor("_OutlineColor", Palette.Outline);
            mat.SetFloat("_OutlineWidth", outlineWidth);
            mat.SetColor("_EmissionColor", emission ?? Palette.NoEmission);
            return mat;
        }

        public static Material CreateSurface(Color baseColor, Texture2D map = null, Vector2? tiling = null)
        {
            Shader shader = Shader.Find("RedHood/StorybookToonSurface");
            if (shader == null)
            {
                Debug.LogError("Shader 'RedHood/StorybookToonSurface' missing.");
                return null;
            }
            var mat = new Material(shader);
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowTint", Palette.Shadow);
            if (map != null)
            {
                mat.SetTexture("_BaseMap", map);
                if (tiling.HasValue)
                {
                    mat.SetTextureScale("_BaseMap", tiling.Value);
                }
            }
            return mat;
        }
    }
}
