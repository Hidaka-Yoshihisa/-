using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Cached procedural 3D meshes and radial spark sprite texture for stylized URP toon VFX.
    /// </summary>
    public static class ProceduralVfxMeshes
    {
        private static Mesh _crescentArc;
        private static Mesh _hollowRing;
        private static Mesh _tornadoCone;
        private static Mesh _energyLance;
        private static Mesh _softDisc;
        private static Mesh _telegraphQuad;
        private static Texture2D _sparkSprite;

        public static Mesh GetCrescentArc()
        {
            if (_crescentArc != null) return _crescentArc;

            const int segs = 28;
            float startDeg = -74f;
            float endDeg = 74f;
            float rIn = 0.42f;
            float rOut = 1.0f;

            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new List<int>(segs * 6);

            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = Mathf.Lerp(startDeg, endDeg, u) * Mathf.Deg2Rad;
                // Crescent tapers at tips
                float taper = Mathf.Max(0f, Mathf.Sin(u * Mathf.PI));
                float localIn = Mathf.Lerp(0.84f, rIn, taper);
                float localOut = Mathf.Lerp(0.88f, rOut, Mathf.Pow(taper, 0.35f));
                float archY = taper * 0.12f;

                float sinA = Mathf.Sin(ang);
                float cosA = Mathf.Cos(ang);

                verts[i * 2] = new Vector3(sinA * localIn, archY, cosA * localIn);
                verts[i * 2 + 1] = new Vector3(sinA * localOut, archY + 0.04f, cosA * localOut);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                if (i < segs)
                {
                    int b = i * 2;
                    tris.Add(b);
                    tris.Add(b + 1);
                    tris.Add(b + 3);
                    tris.Add(b);
                    tris.Add(b + 3);
                    tris.Add(b + 2);
                }
            }

            _crescentArc = BuildMesh("VfxCrescentArc", verts, uvs, tris.ToArray());
            return _crescentArc;
        }

        public static Mesh GetHollowRing()
        {
            if (_hollowRing != null) return _hollowRing;

            const int segs = 36;
            float rIn = 0.56f;
            float rOut = 1.0f;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new List<int>(segs * 6);

            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                verts[i * 2] = new Vector3(c * rIn, 0f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0.03f, s * rOut);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                if (i < segs)
                {
                    int b = i * 2;
                    tris.Add(b);
                    tris.Add(b + 1);
                    tris.Add(b + 3);
                    tris.Add(b);
                    tris.Add(b + 3);
                    tris.Add(b + 2);
                }
            }

            _hollowRing = BuildMesh("VfxHollowRing", verts, uvs, tris.ToArray());
            return _hollowRing;
        }

        public static Mesh GetTornadoCone()
        {
            if (_tornadoCone != null) return _tornadoCone;

            const int radSegs = 28;
            const int hSegs = 8;
            var verts = new Vector3[(radSegs + 1) * (hSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * hSegs * 6);

            for (int y = 0; y <= hSegs; y++)
            {
                float v = (float)y / hSegs;
                float radius = Mathf.Lerp(0.40f, 1.05f, Mathf.Pow(v, 0.72f));
                float height = v * 1.75f;
                float twist = v * 0.9f;
                for (int x = 0; x <= radSegs; x++)
                {
                    float u = (float)x / radSegs;
                    float ang = u * Mathf.PI * 2f + twist;
                    int idx = y * (radSegs + 1) + x;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * radius, height, Mathf.Sin(ang) * radius);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int y = 0; y < hSegs; y++)
            {
                for (int x = 0; x < radSegs; x++)
                {
                    int row0 = y * (radSegs + 1);
                    int row1 = (y + 1) * (radSegs + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x + 1);
                }
            }

            _tornadoCone = BuildMesh("VfxTornadoCone", verts, uvs, tris.ToArray());
            return _tornadoCone;
        }

        public static Mesh GetEnergyLance()
        {
            if (_energyLance != null) return _energyLance;

            const int radSegs = 16;
            const int lenSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (lenSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * lenSegs * 6);

            for (int l = 0; l <= lenSegs; l++)
            {
                float v = (float)l / lenSegs; // 0 tail (-Z) -> 1 tip (+Z)
                float z = Mathf.Lerp(-1.0f, 1.0f, v);
                float profile = Mathf.Max(0f, Mathf.Sin(v * Mathf.PI));
                float r = Mathf.Max(0.005f, Mathf.Pow(profile, 0.55f) * 0.52f);
                for (int c = 0; c <= radSegs; c++)
                {
                    float u = (float)c / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = l * (radSegs + 1) + c;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.78f, z);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int l = 0; l < lenSegs; l++)
            {
                for (int c = 0; c < radSegs; c++)
                {
                    int row0 = l * (radSegs + 1);
                    int row1 = (l + 1) * (radSegs + 1);
                    tris.Add(row0 + c);
                    tris.Add(row0 + c + 1);
                    tris.Add(row1 + c + 1);
                    tris.Add(row0 + c);
                    tris.Add(row1 + c + 1);
                    tris.Add(row1 + c);
                }
            }

            _energyLance = BuildMesh("VfxEnergyLance", verts, uvs, tris.ToArray());
            return _energyLance;
        }

        public static Mesh GetSoftDisc()
        {
            if (_softDisc != null) return _softDisc;

            const int radSegs = 32;
            var verts = new Vector3[(radSegs + 1) * 2];
            var uvs = new Vector2[(radSegs + 1) * 2];
            var tris = new List<int>(radSegs * 6);

            for (int i = 0; i <= radSegs; i++)
            {
                float u = (float)i / radSegs;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                verts[i * 2] = new Vector3(0f, 0f, 0f);
                verts[i * 2 + 1] = new Vector3(c, 0f, s);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                if (i < radSegs)
                {
                    int b = i * 2;
                    tris.Add(b);
                    tris.Add(b + 3);
                    tris.Add(b + 1);
                    tris.Add(b);
                    tris.Add(b + 2);
                    tris.Add(b + 3);
                }
            }

            _softDisc = BuildMesh("VfxSoftDisc", verts, uvs, tris.ToArray());
            return _softDisc;
        }

        public static Mesh GetTelegraphQuad()
        {
            if (_telegraphQuad != null) return _telegraphQuad;

            var verts = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f)
            };
            var uvs = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            var tris = new[] { 0, 2, 1, 0, 3, 2 };
            _telegraphQuad = BuildMesh("VfxTelegraphQuad", verts, uvs, tris);
            return _telegraphQuad;
        }

        public static Texture2D GetSparkSpriteTexture()
        {
            if (_sparkSprite != null) return _sparkSprite;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float orb = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                    float starX = Mathf.Clamp01(1f - Mathf.Abs(nx) * 4.5f) * Mathf.Clamp01(1f - Mathf.Abs(ny) * 1.15f);
                    float starY = Mathf.Clamp01(1f - Mathf.Abs(ny) * 4.5f) * Mathf.Clamp01(1f - Mathf.Abs(nx) * 1.15f);
                    float alpha = Mathf.Clamp01(Mathf.Max(orb, (starX + starY) * 0.72f));
                    tex.SetPixel(x, y, new Color(Palette.VfxCoreWhite.r, Palette.VfxCoreWhite.g, Palette.VfxCoreWhite.b, alpha));
                }
            }
            tex.Apply();
            _sparkSprite = tex;
            return _sparkSprite;
        }

        static Mesh BuildMesh(string name, Vector3[] verts, Vector2[] uvs, int[] tris)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
