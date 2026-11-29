using System;
using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Cached procedural 3D meshes and painted chibi face textures for Red Hood,
    /// dress-up accessories, projectiles, and storybook toon wolves.
    /// </summary>
    public static class ProceduralCharMeshes
    {
        private static Texture2D _faceNormalTex;
        private static Texture2D _faceAwakenedTex;

        private static Mesh _chibiHead;
        private static Mesh _hairBangs;
        private static Mesh _sculptedHood;
        private static Mesh _hoodTail;
        private static Mesh _bodice;
        private static Mesh _bellSkirt;
        private static Mesh _curvedApron;
        private static Mesh _flowingCape;
        private static Mesh _taperedLimb;
        private static Mesh _gauntlet;
        private static Mesh _chibiBoot;

        private static Mesh _wickerBasket;
        private static Mesh _baguette;
        private static Mesh _bowRibbon;
        private static Mesh _wineBottle;

        private static Mesh _wolfTorso;
        private static Mesh _wolfHead;
        private static Mesh _wolfEar;
        private static Mesh _bushyTail;
        private static Mesh _wolfLeg;
        private static Mesh _grannyBonnet;
        private static Mesh _alphaMane;

        public static Texture2D GetRedHoodFaceTexture(bool awakened)
        {
            if (awakened && _faceAwakenedTex != null) return _faceAwakenedTex;
            if (!awakened && _faceNormalTex != null) return _faceNormalTex;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color skin = Palette.RedHoodSkin;
            Color blush = Palette.FaceBlush;
            Color outline = Palette.Outline;
            Color iris = awakened ? Palette.AccentEvoGold : Palette.RedHoodHair;
            Color irisBright = awakened ? Palette.AccentAura : Palette.Bark;
            Color whiteHi = Palette.FaceEyeHighlight;
            Color mouthCol = Palette.FaceMouth;

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = skin;

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    Color c = skin;

                    // Soft rosy blush ovals under eyes
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float cx = 0.5f + side * 0.165f;
                        float cy = 0.315f;
                        float dx = (u - cx) / 0.072f;
                        float dy = (v - cy) / 0.036f;
                        float d2 = dx * dx + dy * dy;
                        if (d2 < 1.0f)
                        {
                            float w = Mathf.SmoothStep(1f, 0f, d2) * 0.65f;
                            c = Color.Lerp(c, blush, w);
                        }
                    }

                    // Expressive anime chibi eyes (symmetrical, positioned clearly below bangs)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float ex = 0.5f + side * 0.115f;
                        float ey = 0.415f;
                        float rx = 0.058f;
                        float ry = 0.078f;
                        float nx = (u - ex) / rx;
                        float ny = (v - ey) / ry;
                        float ed = Mathf.Sqrt(nx * nx + ny * ny);

                        if (ed < 1.15f)
                        {
                            // Crisp upper eyelash lid
                            if (ny > 0.25f && ed > 0.72f && ed < 1.14f)
                            {
                                c = outline;
                            }
                            else if (ed < 0.94f)
                            {
                                // Iris gradient + dark outer ring
                                float grad = Mathf.Clamp01((ny + 0.8f) * 0.5f);
                                Color eyeCol = Color.Lerp(irisBright, iris, grad);
                                if (ed > 0.82f) eyeCol = outline;
                                // Pupil
                                if (ed < 0.42f && !awakened) eyeCol = outline;
                                if (awakened && ed < 0.28f) eyeCol = whiteHi;

                                // Large upper-left specular highlight
                                float hx1 = (u - (ex - 0.018f)) / 0.019f;
                                float hy1 = (v - (ey + 0.028f)) / 0.022f;
                                float hx2 = (u - (ex + 0.015f)) / 0.011f;
                                float hy2 = (v - (ey - 0.024f)) / 0.012f;
                                if (hx1 * hx1 + hy1 * hy1 < 1f || hx2 * hx2 + hy2 * hy2 < 1f)
                                {
                                    eyeCol = whiteHi;
                                }

                                c = eyeCol;
                            }
                        }

                        // Determined eyebrows
                        float bx = (u - (ex + side * 0.005f)) / 0.050f;
                        float slope = (u - ex) * side * -0.22f;
                        float by = (v - (ey + 0.098f + slope)) / 0.011f;
                        if (bx * bx + by * by < 1f)
                        {
                            c = Palette.RedHoodHair;
                        }
                    }

                    // Cute battle-tribe smile curve (center v ~ 0.255)
                    float mx = (u - 0.5f) / 0.055f;
                    if (Mathf.Abs(mx) < 1f)
                    {
                        float curveY = 0.255f + mx * mx * 0.022f;
                        if (Mathf.Abs(v - curveY) < 0.0085f)
                        {
                            c = mouthCol;
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            if (awakened) _faceAwakenedTex = tex;
            else _faceNormalTex = tex;
            return tex;
        }

        public static Mesh GetChibiHeadMesh()
        {
            if (_chibiHead != null) return _chibiHead;

            const int radSegs = 28;
            const int vSegs = 20;
            var verts = new Vector3[(radSegs + 1) * (vSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * vSegs * 6);

            for (int y = 0; y <= vSegs; y++)
            {
                float v = (float)y / vSegs;
                float phi = (v - 0.5f) * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                // Soft puffy chibi cheeks around lower-mid (v ~ 0.38)
                float cheekBoost = Mathf.Exp(-Mathf.Pow((v - 0.38f) / 0.22f, 2f)) * 0.06f;
                float rx = (0.29f + cheekBoost) * cosPhi;
                float rz = 0.275f * cosPhi;
                float py = 0.265f * sinPhi;

                for (int x = 0; x <= radSegs; x++)
                {
                    float u = (float)x / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    float px = Mathf.Cos(ang) * rx;
                    float pz = Mathf.Sin(ang) * rz;

                    // Slightly flatter front face (+Z) for readable anime eyes
                    if (pz > 0f) pz *= 0.90f;

                    int idx = y * (radSegs + 1) + x;
                    verts[idx] = new Vector3(px, py, pz);

                    // Clean planar UV on front hemisphere, neutral skin UV on back
                    if (pz > -0.02f)
                    {
                        float fu = Mathf.Clamp01(0.5f + px / 0.44f);
                        float fv = Mathf.Clamp01(0.5f + py / 0.44f);
                        uvs[idx] = new Vector2(fu, fv);
                    }
                    else
                    {
                        uvs[idx] = new Vector2(0.04f, 0.04f);
                    }
                }
            }

            AppendGridTris(tris, radSegs, vSegs);
            _chibiHead = BuildMesh("ChibiHeadMesh", verts, uvs, tris.ToArray());
            return _chibiHead;
        }

        public static Mesh GetBangsHairMesh()
        {
            if (_hairBangs != null) return _hairBangs;

            const int radSegs = 24;
            const int vSegs = 12;
            var verts = new Vector3[(radSegs + 1) * (vSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * vSegs * 6);

            for (int y = 0; y <= vSegs; y++)
            {
                float v = (float)y / vSegs;
                float phi = Mathf.Lerp(0.03f, 0.50f, v) * Mathf.PI;
                float cosPhi = Mathf.Cos(phi);
                float sinPhi = Mathf.Sin(phi);

                for (int x = 0; x <= radSegs; x++)
                {
                    float u = (float)x / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);

                    // Jagged cute bangs fringe sitting neatly above eyes + side cheek locks
                    float frontFactor = Mathf.Clamp01(sa);
                    float fringeSpike = frontFactor * Mathf.Sin(u * Mathf.PI * 10f) * 0.024f * (1f - v);
                    float sideLocks = Mathf.Exp(-Mathf.Pow((Mathf.Abs(ca) - 0.88f) / 0.20f, 2f)) * (1f - v) * 0.09f;

                    float rMod = 0.302f + frontFactor * 0.012f;
                    float px = ca * rMod * cosPhi;
                    float pz = sa * 0.285f * cosPhi;
                    float py = 0.268f * sinPhi + 0.03f - fringeSpike - sideLocks;

                    int idx = y * (radSegs + 1) + x;
                    verts[idx] = new Vector3(px, py, pz);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            AppendGridTris(tris, radSegs, vSegs);
            _hairBangs = BuildMesh("ChibiBangsMesh", verts, uvs, tris.ToArray());
            return _hairBangs;
        }

        public static Mesh GetSculptedHoodMesh()
        {
            if (_sculptedHood != null) return _sculptedHood;

            // Smooth closed volumetric hood wrapping head cleanly with rounded front roll (no seam pinch)
            const int uSegs = 28;
            const int profileSegs = 16;
            var verts = new Vector3[(uSegs + 1) * (profileSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(uSegs * profileSegs * 6);

            for (int p = 0; p <= profileSegs; p++)
            {
                float vp = (float)p / profileSegs;
                float lat, rScale, yScale, zShift;
                if (vp <= 0.55f)
                {
                    float t = vp / 0.55f;
                    lat = Mathf.Lerp(-0.32f * Mathf.PI, 0.50f * Mathf.PI, t);
                    rScale = 0.375f;
                    yScale = 0.355f;
                    zShift = -0.045f;
                }
                else if (vp <= 0.72f)
                {
                    float t = (vp - 0.55f) / 0.17f;
                    float arc = Mathf.Sin(t * Mathf.PI);
                    lat = Mathf.Lerp(0.50f * Mathf.PI, 0.45f * Mathf.PI, t);
                    rScale = Mathf.Lerp(0.375f, 0.312f, t) + arc * 0.015f;
                    yScale = Mathf.Lerp(0.355f, 0.305f, t) + arc * 0.018f;
                    zShift = Mathf.Lerp(-0.045f, -0.015f, t) + arc * 0.025f;
                }
                else
                {
                    float t = (vp - 0.72f) / 0.28f;
                    lat = Mathf.Lerp(0.45f * Mathf.PI, -0.26f * Mathf.PI, t);
                    rScale = 0.312f;
                    yScale = 0.305f;
                    zShift = -0.015f;
                }

                for (int x = 0; x <= uSegs; x++)
                {
                    float u = (float)x / uSegs;
                    float edgePinch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.25f);
                    float effR = Mathf.Lerp(0.33f, rScale, edgePinch);
                    float lon = Mathf.Lerp(-124f, 124f, u) * Mathf.Deg2Rad;
                    float px = Mathf.Sin(lon) * Mathf.Cos(lat) * effR;
                    float py = Mathf.Sin(lat) * yScale + 0.045f;
                    float pz = -Mathf.Cos(lon) * Mathf.Cos(lat) * effR + zShift;

                    int idx = p * (uSegs + 1) + x;
                    verts[idx] = new Vector3(px, py, pz);
                    uvs[idx] = new Vector2(u, vp);
                }
            }

            AppendGridTris(tris, uSegs, profileSegs);
            _sculptedHood = BuildMesh("SculptedHoodMesh", verts, uvs, tris.ToArray());
            return _sculptedHood;
        }

        public static Mesh GetHoodTailMesh()
        {
            if (_hoodTail != null) return _hoodTail;

            const int radSegs = 14;
            const int lenSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (lenSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * lenSegs * 6);

            for (int l = 0; l <= lenSegs; l++)
            {
                float v = (float)l / lenSegs;
                float z = -v * 0.52f;
                float y = 0.08f * Mathf.Sin(v * Mathf.PI) - v * v * 0.14f;
                float r = Mathf.Lerp(0.18f, 0.045f, Mathf.Pow(v, 0.85f));
                if (v > 0.85f) r *= Mathf.Clamp01((1f - v) / 0.15f + 0.25f);

                for (int c = 0; c <= radSegs; c++)
                {
                    float u = (float)c / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = l * (radSegs + 1) + c;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * r, y + Mathf.Sin(ang) * r, z);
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
                    tris.Add(row1 + c + 1);
                    tris.Add(row0 + c + 1);
                    tris.Add(row0 + c);
                    tris.Add(row1 + c);
                    tris.Add(row1 + c + 1);
                }
            }

            _hoodTail = BuildMesh("HoodTailMesh", verts, uvs, tris.ToArray());
            return _hoodTail;
        }

        public static Mesh GetFittedBodiceMesh()
        {
            if (_bodice != null) return _bodice;
            _bodice = BuildLathe("BodiceMesh", 20, 10,
                v => Mathf.Lerp(0.18f, 0.22f, Mathf.Sin(v * Mathf.PI)),
                v => Mathf.Lerp(-0.18f, 0.28f, v),
                0.90f);
            return _bodice;
        }

        public static Mesh GetBellSkirtMesh()
        {
            if (_bellSkirt != null) return _bellSkirt;

            const int radSegs = 32;
            const int vSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (vSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * vSegs * 6);

            for (int y = 0; y <= vSegs; y++)
            {
                float v = (float)y / vSegs; // 0 = hem, 1 = waist
                float baseR = Mathf.Lerp(0.36f, 0.19f, Mathf.Pow(v, 0.72f));
                float py = Mathf.Lerp(-0.26f, 0.04f, v);
                float pleatAmp = (1f - v) * 0.022f;

                for (int x = 0; x <= radSegs; x++)
                {
                    float u = (float)x / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    float pleat = Mathf.Sin(u * Mathf.PI * 20f) * pleatAmp;
                    float r = baseR + pleat;
                    int idx = y * (radSegs + 1) + x;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * r, py, Mathf.Sin(ang) * r * 0.94f);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            AppendGridTris(tris, radSegs, vSegs);
            _bellSkirt = BuildMesh("BellSkirtMesh", verts, uvs, tris.ToArray());
            return _bellSkirt;
        }

        public static Mesh GetCurvedApronMesh()
        {
            if (_curvedApron != null) return _curvedApron;

            // Matches BellSkirt front arc (+Z side, centered around angle = PI/2) cleanly without clipping!
            const int uSegs = 14;
            const int vSegs = 10;
            var verts = new Vector3[(uSegs + 1) * (vSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(uSegs * vSegs * 6);

            for (int y = 0; y <= vSegs; y++)
            {
                float v = (float)y / vSegs;
                float baseR = Mathf.Lerp(0.382f, 0.212f, Mathf.Pow(v, 0.72f));
                float py = Mathf.Lerp(-0.24f, 0.04f, v);
                for (int x = 0; x <= uSegs; x++)
                {
                    float u = (float)x / uSegs;
                    float ang = Mathf.Lerp(54f, 126f, u) * Mathf.Deg2Rad;
                    int idx = y * (uSegs + 1) + x;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * baseR, py, Mathf.Sin(ang) * baseR * 0.95f);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            AppendGridTris(tris, uSegs, vSegs);
            _curvedApron = BuildMesh("CurvedApronMesh", verts, uvs, tris.ToArray());
            return _curvedApron;
        }

        public static Mesh GetFlowingCapeMesh()
        {
            if (_flowingCape != null) return _flowingCape;

            // Closed double-walled mantle behind shoulders so inner surface never exposes dark outline
            const int uSegs = 18;
            const int pSegs = 12;
            var verts = new Vector3[(uSegs + 1) * (pSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(uSegs * pSegs * 6);

            for (int p = 0; p <= pSegs; p++)
            {
                float vp = (float)p / pSegs;
                bool outer = vp <= 0.5f;
                float v = outer ? (vp * 2f) : (1f - (vp - 0.5f) * 2f); // 0=hem -> 1=collar -> 0=hem
                float r = Mathf.Lerp(0.42f, 0.20f, v);
                float py = Mathf.Lerp(-0.48f, 0.02f, v);
                float backSweep = (1f - v) * -0.14f;
                float wallOffset = outer ? -0.024f : 0.024f;

                for (int x = 0; x <= uSegs; x++)
                {
                    float u = (float)x / uSegs;
                    float edgePinch = Mathf.Sin(u * Mathf.PI);
                    float ang = Mathf.Lerp(-142f, -38f, u) * Mathf.Deg2Rad;
                    float px = Mathf.Cos(ang) * r;
                    float pz = Mathf.Sin(ang) * r + backSweep + wallOffset * edgePinch;

                    int idx = p * (uSegs + 1) + x;
                    verts[idx] = new Vector3(px, py, pz);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            AppendGridTris(tris, uSegs, pSegs);
            _flowingCape = BuildMesh("FlowingCapeMesh", verts, uvs, tris.ToArray());
            return _flowingCape;
        }

        public static Mesh GetTaperedLimbMesh()
        {
            if (_taperedLimb != null) return _taperedLimb;
            _taperedLimb = BuildLathe("TaperedLimbMesh", 14, 8,
                v => Mathf.Lerp(0.068f, 0.056f, v) * Mathf.Sin(Mathf.Lerp(0.15f, 0.85f, v) * Mathf.PI),
                v => Mathf.Lerp(-0.24f, 0.02f, v),
                1.0f);
            return _taperedLimb;
        }

        public static Mesh GetGauntletMesh()
        {
            if (_gauntlet != null) return _gauntlet;
            _gauntlet = BuildLathe("GauntletMesh", 14, 8,
                v => Mathf.Sin(Mathf.Lerp(0.05f, 0.95f, v) * Mathf.PI) * 0.088f,
                v => Mathf.Lerp(-0.08f, 0.08f, v),
                1.05f);
            return _gauntlet;
        }

        public static Mesh GetChibiBootMesh()
        {
            if (_chibiBoot != null) return _chibiBoot;
            _chibiBoot = BuildLathe("ChibiBootMesh", 16, 8,
                v => v < 0.35f ? Mathf.Lerp(0.085f, 0.095f, v / 0.35f) : Mathf.Lerp(0.080f, 0.092f, (v - 0.35f) / 0.65f),
                v => Mathf.Lerp(-0.09f, 0.07f, v),
                1.25f);
            return _chibiBoot;
        }

        public static Mesh GetWickerBasketMesh()
        {
            if (_wickerBasket != null) return _wickerBasket;
            _wickerBasket = BuildLathe("WickerBasketMesh", 16, 8,
                v => Mathf.Lerp(0.09f, 0.145f, v),
                v => Mathf.Lerp(-0.10f, 0.10f, v),
                0.95f);
            return _wickerBasket;
        }

        public static Mesh GetBaguetteMesh()
        {
            if (_baguette != null) return _baguette;
            _baguette = BuildLathe("BaguetteMesh", 16, 12,
                v =>
                {
                    float baseProfile = Mathf.Max(0f, Mathf.Sin(v * Mathf.PI));
                    float ridge = 1f - Mathf.Abs(Mathf.Sin(v * Mathf.PI * 4f)) * 0.10f;
                    return Mathf.Max(0.01f, Mathf.Pow(baseProfile, 0.55f) * 0.115f * ridge);
                },
                v => Mathf.Lerp(-0.56f, 0.56f, v),
                0.92f);
            return _baguette;
        }

        public static Mesh GetBowRibbonMesh()
        {
            if (_bowRibbon != null) return _bowRibbon;

            // Pinched twin-wing horizontal ribbon silhouette along X
            const int uSegs = 20;
            const int vSegs = 8;
            var verts = new Vector3[(uSegs + 1) * (vSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(uSegs * vSegs * 6);

            for (int y = 0; y <= vSegs; y++)
            {
                float v = (float)y / vSegs;
                float ang = v * Mathf.PI * 2f;
                for (int x = 0; x <= uSegs; x++)
                {
                    float u = (float)x / uSegs;
                    float px = Mathf.Lerp(-0.16f, 0.16f, u);
                    float lobe = Mathf.Clamp01(Mathf.Abs(u - 0.5f) * 2f);
                    float r = Mathf.Lerp(0.03f, 0.085f, lobe) * (1f - Mathf.Pow(lobe, 4f) * 0.55f);
                    int idx = y * (uSegs + 1) + x;
                    verts[idx] = new Vector3(px, Mathf.Sin(ang) * r, Mathf.Cos(ang) * r * 0.55f);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int y = 0; y < vSegs; y++)
            {
                for (int x = 0; x < uSegs; x++)
                {
                    int row0 = y * (uSegs + 1);
                    int row1 = (y + 1) * (uSegs + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row1 + x);
                    tris.Add(row0 + x);
                    tris.Add(row0 + x + 1);
                    tris.Add(row1 + x + 1);
                }
            }

            _bowRibbon = BuildMesh("BowRibbonMesh", verts, uvs, tris.ToArray());
            return _bowRibbon;
        }

        public static Mesh GetWineBottleMesh()
        {
            if (_wineBottle != null) return _wineBottle;
            _wineBottle = BuildLathe("WineBottleMesh", 14, 12,
                v =>
                {
                    if (v < 0.08f) return Mathf.Lerp(0.02f, 0.13f, v / 0.08f);
                    if (v < 0.55f) return 0.13f;
                    if (v < 0.72f) return Mathf.Lerp(0.13f, 0.052f, (v - 0.55f) / 0.17f);
                    if (v < 0.94f) return 0.052f;
                    return 0.064f;
                },
                v => Mathf.Lerp(-0.24f, 0.26f, v),
                1.0f);
            return _wineBottle;
        }

        public static Mesh GetWolfTorsoMesh()
        {
            if (_wolfTorso != null) return _wolfTorso;

            // Arched canine torso extending along Z (-0.48 haunches -> +0.40 broad chest)
            const int radSegs = 16;
            const int lenSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (lenSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * lenSegs * 6);

            for (int l = 0; l <= lenSegs; l++)
            {
                float v = (float)l / lenSegs;
                float z = Mathf.Lerp(-0.48f, 0.42f, v);
                float endTaper = Mathf.Sin(Mathf.Lerp(0.08f, 0.92f, v) * Mathf.PI);
                float chestSwell = v > 0.45f ? 1.22f : 0.95f;
                float rx = 0.24f * endTaper * chestSwell;
                float ry = 0.25f * endTaper * chestSwell;
                float archY = Mathf.Sin(v * Mathf.PI) * 0.04f;

                for (int c = 0; c <= radSegs; c++)
                {
                    float u = (float)c / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = l * (radSegs + 1) + c;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rx, archY + Mathf.Sin(ang) * ry, z);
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

            _wolfTorso = BuildMesh("WolfTorsoMesh", verts, uvs, tris.ToArray());
            return _wolfTorso;
        }

        public static Mesh GetWolfHeadMesh()
        {
            if (_wolfHead != null) return _wolfHead;

            // Angular canine skull tapering cleanly forward into a muzzle along +Z
            const int radSegs = 16;
            const int lenSegs = 10;
            var verts = new Vector3[(radSegs + 1) * (lenSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * lenSegs * 6);

            for (int l = 0; l <= lenSegs; l++)
            {
                float v = (float)l / lenSegs; // 0 = back skull, 1 = snout tip
                float z = Mathf.Lerp(-0.20f, 0.36f, v);
                float rx, ry, yOff;
                if (v < 0.45f)
                {
                    float t = v / 0.45f;
                    rx = Mathf.Lerp(0.14f, 0.21f, Mathf.Sin(t * Mathf.PI * 0.65f));
                    ry = Mathf.Lerp(0.14f, 0.19f, Mathf.Sin(t * Mathf.PI * 0.65f));
                    yOff = 0.02f;
                }
                else
                {
                    float t = (v - 0.45f) / 0.55f;
                    rx = Mathf.Lerp(0.19f, 0.065f, Mathf.Pow(t, 0.85f));
                    ry = Mathf.Lerp(0.16f, 0.055f, Mathf.Pow(t, 0.85f));
                    yOff = Mathf.Lerp(0.01f, -0.045f, t);
                }

                for (int c = 0; c <= radSegs; c++)
                {
                    float u = (float)c / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = l * (radSegs + 1) + c;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rx, yOff + Mathf.Sin(ang) * ry, z);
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

            _wolfHead = BuildMesh("WolfHeadMesh", verts, uvs, tris.ToArray());
            return _wolfHead;
        }

        public static Mesh GetWolfEarMesh()
        {
            if (_wolfEar != null) return _wolfEar;
            _wolfEar = BuildLathe("WolfEarMesh", 10, 6,
                v => Mathf.Lerp(0.068f, 0.008f, v),
                v => Mathf.Lerp(0f, 0.24f, v),
                0.65f);
            return _wolfEar;
        }

        public static Mesh GetBushyTailMesh()
        {
            if (_bushyTail != null) return _bushyTail;

            const int radSegs = 12;
            const int lenSegs = 8;
            var verts = new Vector3[(radSegs + 1) * (lenSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * lenSegs * 6);

            for (int l = 0; l <= lenSegs; l++)
            {
                float v = (float)l / lenSegs;
                float z = -v * 0.42f;
                float y = Mathf.Sin(v * Mathf.PI * 0.8f) * 0.16f + v * 0.12f;
                float r = Mathf.Sin(Mathf.Lerp(0.15f, 0.96f, v) * Mathf.PI) * 0.105f;
                for (int c = 0; c <= radSegs; c++)
                {
                    float u = (float)c / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = l * (radSegs + 1) + c;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * r, y + Mathf.Sin(ang) * r, z);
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
                    tris.Add(row1 + c + 1);
                    tris.Add(row0 + c + 1);
                    tris.Add(row0 + c);
                    tris.Add(row1 + c);
                    tris.Add(row1 + c + 1);
                }
            }

            _bushyTail = BuildMesh("WolfBushyTailMesh", verts, uvs, tris.ToArray());
            return _bushyTail;
        }

        public static Mesh GetWolfLegMesh()
        {
            if (_wolfLeg != null) return _wolfLeg;
            _wolfLeg = BuildLathe("WolfLegMesh", 10, 6,
                v => v < 0.25f ? 0.068f : Mathf.Lerp(0.052f, 0.068f, (v - 0.25f) / 0.75f),
                v => Mathf.Lerp(-0.20f, 0.04f, v),
                1.05f);
            return _wolfLeg;
        }

        public static Mesh GetGrannyBonnetMesh()
        {
            if (_grannyBonnet != null) return _grannyBonnet;
            _grannyBonnet = BuildLathe("GrannyBonnetMesh", 22, 8,
                v => Mathf.Sin(Mathf.Lerp(0.10f, 0.92f, v) * Mathf.PI) * (0.25f + (v < 0.25f ? 0.04f * Mathf.Sin(v * 60f) : 0f)),
                v => Mathf.Lerp(-0.04f, 0.16f, v),
                1.0f);
            return _grannyBonnet;
        }

        public static Mesh GetAlphaManeMesh()
        {
            if (_alphaMane != null) return _alphaMane;
            _alphaMane = BuildLathe("AlphaManeMesh", 24, 8,
                v =>
                {
                    float bell = Mathf.Sin(v * Mathf.PI);
                    return bell * 0.34f;
                },
                v => Mathf.Lerp(-0.18f, 0.18f, v),
                0.95f);
            return _alphaMane;
        }

        static Mesh BuildLathe(string name, int radSegs, int vSegs, Func<float, float> radiusAtV, Func<float, float> yAtV, float zScale)
        {
            var verts = new Vector3[(radSegs + 1) * (vSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(radSegs * vSegs * 6);

            for (int y = 0; y <= vSegs; y++)
            {
                float v = (float)y / vSegs;
                float r = Mathf.Max(0.002f, radiusAtV(v));
                float py = yAtV(v);
                for (int x = 0; x <= radSegs; x++)
                {
                    float u = (float)x / radSegs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = y * (radSegs + 1) + x;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * r, py, Mathf.Sin(ang) * r * zScale);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            AppendGridTris(tris, radSegs, vSegs);
            return BuildMesh(name, verts, uvs, tris.ToArray());
        }

        static void AppendGridTris(List<int> tris, int xSegs, int ySegs)
        {
            for (int y = 0; y < ySegs; y++)
            {
                for (int x = 0; x < xSegs; x++)
                {
                    int row0 = y * (xSegs + 1);
                    int row1 = (y + 1) * (xSegs + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x);
                    tris.Add(row1 + x + 1);
                    tris.Add(row0 + x + 1);
                }
            }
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
