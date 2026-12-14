using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

// Generated art: every texture, sprite, mesh and material is made by code,
// so the game uses no downloaded art.
public static partial class FlailstormBuilder
{
    // ------------------------------------------------------------------ textures
    static Texture2D gridTexture, softCircleTexture, ringTexture, chainTexture;

    static void CreateTextures()
    {
        gridTexture = SaveTexture(TexturesDir + "/Grid.png", MakeGrid(256), TextureWrapMode.Repeat, false);
        softCircleTexture = SaveTexture(TexturesDir + "/SoftCircle.png", MakeRadial(64, 0f, 1f, 2f), TextureWrapMode.Clamp, false);
        ringTexture = SaveTexture(TexturesDir + "/Ring.png", MakeRing(128, 0.78f, 0.12f), TextureWrapMode.Clamp, false);
        chainTexture = SaveTexture(TexturesDir + "/Chain.png", MakeChain(64, 16), TextureWrapMode.Repeat, false);
    }

    static Texture2D MakeGrid(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // bright line on the cell border, faint line through the middle
                int dx = Mathf.Min(x, size - 1 - x);
                int dy = Mathf.Min(y, size - 1 - y);
                float edge = Mathf.Max(Glow(dx, 2.5f), Glow(dy, 2.5f));
                int mx = Mathf.Abs(x - size / 2), my = Mathf.Abs(y - size / 2);
                float mid = Mathf.Max(Glow(mx, 1f), Glow(my, 1f)) * 0.25f;
                float v = Mathf.Clamp01(edge + mid);
                t.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        return t;
    }

    static float Glow(float distance, float width)
    {
        return Mathf.Exp(-(distance * distance) / (width * width));
    }

    static Texture2D MakeRadial(int size, float inner, float outer, float power)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Pow(1f - Mathf.Clamp01(Mathf.InverseLerp(inner, outer, d)), power);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    static Texture2D MakeRing(int size, float radius, float width)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Glow(Mathf.Abs(d - radius), width) * (d < 1f ? 1f : 0f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    static Texture2D MakeChain(int w, int h)
    {
        // alternating bright links along the chain
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                float link = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f));
                float across = 1f - Mathf.Abs(v - 0.5f) * 2f;
                float a = Mathf.Clamp01(Mathf.Pow(across, 1.5f) * (0.35f + 0.65f * link));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    static Texture2D SaveTexture(string path, Texture2D texture, TextureWrapMode wrap, bool sprite, Vector4 border = default)
    {
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = wrap;
        importer.alphaIsTransparency = true;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = !sprite;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        if (sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.spriteBorder = border;
        }
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ------------------------------------------------------------------ UI sprites
    static Sprite spFadeRight, spFadeDown, spRounded, spOutline, spGlow, spCircle, spRingThick, spDiamond, spStar, spLock, spVignette, spPill, spWhite;

    static void CreateSprites()
    {
        string d = UIDir + "/Sprites/";
        spRounded = MakeSprite(d + "RoundedRect.png", RoundedRect(64, 18f, false, 0f), new Vector4(22, 22, 22, 22));
        spOutline = MakeSprite(d + "RoundedOutline.png", RoundedRect(64, 18f, true, 2.5f), new Vector4(22, 22, 22, 22));
        spPill = MakeSprite(d + "Pill.png", RoundedRect(64, 31f, false, 0f), new Vector4(31, 31, 31, 31));
        spGlow = MakeSprite(d + "Glow.png", GlowRect(128, 40f), new Vector4(60, 60, 60, 60));
        spCircle = MakeSprite(d + "Circle.png", MakeRadialSolid(128, 1f), Vector4.zero);
        spRingThick = MakeSprite(d + "RingThick.png", MakeRingSolid(128, 0.72f, 1f), Vector4.zero);
        spDiamond = MakeSprite(d + "Diamond.png", MakePolygon(64, 4, 0f), Vector4.zero);
        spFadeRight = MakeSprite(d + "FadeRight.png", HorizontalFade(256, 16), Vector4.zero);
        spFadeDown = MakeSprite(d + "FadeDown.png", VerticalFade(16, 256), Vector4.zero);
        spStar = MakeSprite(d + "Star.png", MakeStar(128), Vector4.zero);
        spLock = MakeSprite(d + "Lock.png", MakeLock(128), Vector4.zero);
        spVignette = MakeSprite(d + "Vignette.png", MakeVignette(256), Vector4.zero);
        spWhite = MakeSprite(d + "White.png", Solid(8), new Vector4(2, 2, 2, 2));
        MakeAppIcon();
    }

    static Sprite MakeSprite(string path, Texture2D tex, Vector4 border)
    {
        SaveTexture(path, tex, TextureWrapMode.Clamp, true, border);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Opaque on the left, fading to transparent on the right
    static Texture2D HorizontalFade(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = 1f - Mathf.SmoothStep(0f, 1f, x / (float)(w - 1));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    // Opaque at the top, fading to transparent at the bottom
    static Texture2D VerticalFade(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, y / (float)(h - 1))));
        return t;
    }

    static Texture2D Solid(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) t.SetPixel(x, y, Color.white);
        return t;
    }

    // Signed distance to a rounded rectangle, used for smooth (anti-aliased) edges
    static float RoundedDistance(float x, float y, float half, float radius)
    {
        float qx = Mathf.Abs(x) - (half - radius);
        float qy = Mathf.Abs(y) - (half - radius);
        float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
    }

    static Texture2D RoundedRect(int size, float radius, bool outline, float thickness)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = RoundedDistance(x + 0.5f - half, y + 0.5f - half, half - 1f, radius);
                float a = Mathf.Clamp01(0.5f - d);
                if (outline) a *= Mathf.Clamp01(d + thickness + 0.5f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    static Texture2D GlowRect(int size, float blur)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = RoundedDistance(x + 0.5f - half, y + 0.5f - half, half - blur, 14f);
                float a = d <= 0f ? 1f : Mathf.Exp(-(d * d) / (blur * blur / 4f));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    static Texture2D MakeRadialSolid(int size, float radius)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - c, y + 0.5f - c).magnitude;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(c * radius - d)));
            }
        return t;
    }

    static Texture2D MakeRingSolid(int size, float inner, float outer)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - c, y + 0.5f - c).magnitude;
                float a = Mathf.Clamp01(c * outer - d) * Mathf.Clamp01(d - c * inner);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    static bool InsidePolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside;
    }

    // Draws a filled polygon with 4x4 supersampling for smooth edges
    static Texture2D FillPolygon(int size, Vector2[] poly)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                        if (InsidePolygon(new Vector2(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f), poly)) hits++;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, hits / 16f));
            }
        return t;
    }

    static Texture2D MakePolygon(int size, int sides, float rotation)
    {
        Vector2[] poly = new Vector2[sides];
        float r = size / 2f - 1f;
        for (int i = 0; i < sides; i++)
        {
            float a = (rotation + 360f / sides * i) * Mathf.Deg2Rad;
            poly[i] = new Vector2(size / 2f + Mathf.Cos(a) * r, size / 2f + Mathf.Sin(a) * r);
        }
        return FillPolygon(size, poly);
    }

    static Texture2D MakeStar(int size)
    {
        Vector2[] poly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float r = (i % 2 == 0 ? size / 2f - 2f : size / 4.6f);
            float a = (90f + 36f * i) * Mathf.Deg2Rad;
            poly[i] = new Vector2(size / 2f + Mathf.Cos(a) * r, size / 2f + Mathf.Sin(a) * r - size * 0.03f);
        }
        return FillPolygon(size, poly);
    }

    static Texture2D MakeLock(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                // body
                float body = -RoundedDistance(px - c, (py - size * 0.33f) * 1.35f, size * 0.33f, 10f);
                // shackle (half ring above the body)
                float d = new Vector2(px - c, py - size * 0.6f).magnitude;
                float shackle = py > size * 0.55f ? Mathf.Min(d - size * 0.17f, size * 0.26f - d) : -1f;
                // keyhole
                float hole = new Vector2(px - c, py - size * 0.36f).magnitude - size * 0.06f;
                float a = Mathf.Clamp01(Mathf.Max(Mathf.Min(body, hole), shackle) + 0.5f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return t;
    }

    static Texture2D MakeVignette(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2((x - c) / c, (y - c) / c).magnitude;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Pow(Mathf.InverseLerp(0.45f, 1.35f, d), 1.6f))));
            }
        return t;
    }

    // App icon: a glowing ball on a chain around a core
    static void MakeAppIcon()
    {
        int size = 512;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 core = new Vector2(200, 200), ball = new Vector2(350, 350);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y);
                float bg = RoundedDistance(x - 256f, y - 256f, 250f, 90f);
                Color col = new Color(0.03f, 0.03f, 0.09f, Mathf.Clamp01(0.5f - bg));
                // chain
                Vector2 ab = ball - core;
                float tt = Mathf.Clamp01(Vector2.Dot(p - core, ab) / ab.sqrMagnitude);
                float chain = (p - (core + ab * tt)).magnitude;
                col = Color.Lerp(col, new Color(0.7f, 0.5f, 1f, col.a), Mathf.Clamp01(8f - chain) * 0.9f);
                // glows
                float dc = (p - core).magnitude, db = (p - ball).magnitude;
                col += new Color(0.13f, 0.9f, 1f, 0f) * Glow(Mathf.Max(0f, dc - 60f), 40f) * 0.8f;
                col += new Color(1f, 0.25f, 0.85f, 0f) * Glow(Mathf.Max(0f, db - 80f), 50f) * 0.8f;
                if (dc < 60f) col = Color.Lerp(new Color(0.13f, 0.9f, 1f), Color.white, 1f - dc / 60f);
                if (db < 80f) col = Color.Lerp(new Color(1f, 0.25f, 0.85f), Color.white, Mathf.Pow(1f - db / 80f, 2f));
                col.a = Mathf.Clamp01(0.5f - bg);
                t.SetPixel(x, y, col);
            }
        Texture2D icon = SaveTexture(UIDir + "/AppIcon.png", t, TextureWrapMode.Clamp, false);
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
    }

    // ------------------------------------------------------------------ meshes
    static Mesh meshOcta, meshIco, meshTetra, meshHex, meshTorus, meshTorusThin, meshCube, meshSphere, meshCylinder, meshQuad;

    static void CreateMeshes()
    {
        meshOcta = SaveMesh("Octahedron", Octahedron());
        meshIco = SaveMesh("Icosahedron", Icosahedron());
        meshTetra = SaveMesh("Spike", Spike());
        meshHex = SaveMesh("HexPrism", Prism(6));
        meshTorus = SaveMesh("Torus", Torus(0.5f, 0.07f, 40, 8));
        meshTorusThin = SaveMesh("TorusThin", Torus(0.5f, 0.025f, 48, 6));

        // Unity's built-in primitive meshes
        meshCube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        meshSphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        meshCylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        meshQuad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
    }

    static Mesh SaveMesh(string name, Mesh mesh)
    {
        string path = MeshesDir + "/" + name + ".asset";
        mesh.name = name;
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(mesh, existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Builds a flat-shaded mesh (each triangle gets its own vertices = low-poly look)
    static Mesh FlatMesh(List<Vector3> verts, List<int> tris)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        for (int i = 0; i < tris.Count; i++)
        {
            v.Add(verts[tris[i]]);
            t.Add(i);
        }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static Mesh Octahedron()
    {
        var v = new List<Vector3> { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        for (int i = 0; i < v.Count; i++) v[i] *= 0.5f;
        var t = new List<int> { 0, 4, 3, 0, 3, 5, 0, 5, 2, 0, 2, 4, 1, 3, 4, 1, 5, 3, 1, 2, 5, 1, 4, 2 };
        return FlatMesh(v, t);
    }

    static Mesh Icosahedron()
    {
        float g = (1f + Mathf.Sqrt(5f)) / 2f;
        var v = new List<Vector3>
        {
            new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
            new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
            new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1),
        };
        for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized * 0.5f;
        var t = new List<int>
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };
        return FlatMesh(v, t);
    }

    // A small pyramid pointing along +Y (spikes on the ball and the bomber)
    static Mesh Spike()
    {
        var v = new List<Vector3>
        {
            new Vector3(0, 0.5f, 0),
            new Vector3(-0.25f, 0, -0.25f), new Vector3(0.25f, 0, -0.25f), new Vector3(0.25f, 0, 0.25f), new Vector3(-0.25f, 0, 0.25f)
        };
        var t = new List<int> { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 1, 2, 3, 1, 3, 4 };
        return FlatMesh(v, t);
    }

    static Mesh Prism(int sides)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * 2f * i / sides;
            v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0.5f, Mathf.Sin(a) * 0.5f));
            v.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
        }
        int top = v.Count; v.Add(new Vector3(0, 0.5f, 0));
        int bottom = v.Count; v.Add(new Vector3(0, -0.5f, 0));
        for (int i = 0; i < sides; i++)
        {
            int a = i * 2, b = ((i + 1) % sides) * 2;
            t.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });   // side
            t.AddRange(new[] { top, b, a });                      // top cap
            t.AddRange(new[] { bottom, a + 1, b + 1 });           // bottom cap
        }
        return FlatMesh(v, t);
    }

    static Mesh Torus(float radius, float tube, int segments, int sides)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var t = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.PI * 2f * i / segments;
            Vector3 centre = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            for (int j = 0; j <= sides; j++)
            {
                float b = Mathf.PI * 2f * j / sides;
                Vector3 normal = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                v.Add(centre + normal * tube);
                n.Add(normal);
            }
        }
        for (int i = 0; i < segments; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j, b = (i + 1) * (sides + 1) + j;
                t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    // ------------------------------------------------------------------ materials
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    static Material M(string name) { return mats[name]; }

    static void CreateMaterials()
    {
        mats.Clear();
        // Arena
        Material floor = Lit("Floor", new Color(0.025f, 0.03f, 0.06f), Palette.Cyan * 0.45f, 0.75f, 0.2f);
        floor.SetTexture("_EmissionMap", gridTexture);
        floor.SetTextureScale("_BaseMap", new Vector2(16f, 10f));
        floor.SetTextureScale("_EmissionMap", new Vector2(16f, 10f));
        Material outer = Lit("FloorOuter", new Color(0.01f, 0.01f, 0.025f), Palette.Purple * 0.22f, 0.2f, 0f);
        outer.SetTexture("_EmissionMap", gridTexture);
        outer.SetTextureScale("_BaseMap", new Vector2(30f, 30f));
        outer.SetTextureScale("_EmissionMap", new Vector2(30f, 30f));
        Lit("Wall", new Color(0.06f, 0.07f, 0.13f), Color.black, 0.7f, 0.6f);
        Lit("WallStrip", Palette.Cyan * 0.3f, Palette.Cyan * 1.4f, 0.5f, 0f);
        Lit("Pillar", new Color(0.08f, 0.09f, 0.16f), Color.black, 0.8f, 0.7f);
        Lit("PillarCap", Palette.Magenta * 0.3f, Palette.Magenta * 1.4f, 0.5f, 0f);

        // Player and ball
        Lit("PlayerCore", Palette.Cyan * 0.4f, Palette.Cyan * 2.5f, 0.8f, 0f);
        Lit("PlayerRing", Color.white * 0.6f, new Color(0.6f, 0.95f, 1f) * 2f, 0.9f, 0.5f);
        Lit("Ball", new Color(0.25f, 0.05f, 0.25f), Palette.Magenta * 2f, 0.9f, 0.3f);
        Lit("BallSpike", new Color(0.2f, 0.2f, 0.25f), Palette.Purple * 1.2f, 0.9f, 0.8f);
        Unlit("Shield", new Color(0.3f, 0.85f, 1f, 0.22f), true);
        Additive("Chain", new Color(0.75f, 0.55f, 1f) * 2.2f, chainTexture);
        Additive("Trail", Palette.Magenta * 2.5f, softCircleTexture);
        Additive("TrailCyan", Palette.Cyan * 2f, softCircleTexture);

        // Enemies
        Lit("Enemy_Chaser", Palette.Red * 0.3f, Palette.Red * 1.2f, 0.7f, 0.2f);
        Lit("Enemy_Mini", Palette.Pink * 0.3f, Palette.Pink * 1.2f, 0.7f, 0.2f);
        Lit("Enemy_Shooter", Palette.Orange * 0.3f, Palette.Orange * 1.2f, 0.7f, 0.2f);
        Lit("Enemy_Splitter", Palette.Green * 0.3f, Palette.Green * 1.2f, 0.7f, 0.2f);
        Lit("Enemy_Bomber", Palette.Yellow * 0.3f, Palette.Yellow * 1.2f, 0.7f, 0.2f);
        Lit("Enemy_Brute", Palette.Purple * 0.3f, Palette.Purple * 1.2f, 0.7f, 0.4f);
        Lit("BruteArmour", new Color(0.12f, 0.12f, 0.2f), Color.black, 0.85f, 0.9f);
        Lit("EnemyEye", Color.white, Color.white * 4f, 0.5f, 0f);
        Lit("Boss_Core", Palette.Purple * 0.3f, Palette.Purple * 1.6f, 0.8f, 0.3f);
        Lit("Boss_Plate", new Color(0.15f, 0.12f, 0.25f), Palette.Purple * 1.5f, 0.85f, 0.8f);
        Lit("Boss_Ring", new Color(0.2f, 0.1f, 0.2f), Palette.Red * 1.1f, 0.8f, 0.5f);
        Lit("Bullet", Palette.Orange * 0.5f, Palette.Orange * 4f, 0.5f, 0f);
        Lit("BossBullet", Palette.Red * 0.5f, Palette.Red * 4f, 0.5f, 0f);

        // Pickups and hazards
        Lit("Shard", Palette.Cyan * 0.4f, new Color(0.3f, 1f, 0.9f) * 3f, 0.8f, 0f);
        Lit("Heart", Palette.Pink * 0.4f, Palette.Pink * 3f, 0.7f, 0f);
        Lit("PowerMega", Palette.Magenta * 0.4f, Palette.Magenta * 3f, 0.7f, 0f);
        Lit("PowerShield", Palette.Cyan * 0.4f, Palette.Cyan * 3f, 0.7f, 0f);
        Lit("PowerMagnet", Palette.Yellow * 0.4f, Palette.Yellow * 3f, 0.7f, 0f);
        Unlit("Beacon", new Color(1f, 1f, 1f, 0.12f), true);
        Lit("Hazard", new Color(0.03f, 0.05f, 0.1f), new Color(0.1f, 0.3f, 0.6f) * 0.12f, 0.9f, 0.2f);
        Lit("HazardBorder", Palette.Yellow * 0.3f, Palette.Yellow * 1.5f, 0.5f, 0f);
        Lit("Laser", Palette.Red, Palette.Red * 6f, 0.5f, 0f);
        Lit("Portal", Color.black, Color.white * 1.5f, 0.5f, 0f);
        Lit("Decor", new Color(0.05f, 0.05f, 0.1f), Palette.Purple * 1.5f, 0.8f, 0.5f);
        Lit("DecorCyan", new Color(0.05f, 0.05f, 0.1f), Palette.Cyan * 1.5f, 0.8f, 0.5f);
        Lit("DecorMagenta", new Color(0.05f, 0.05f, 0.1f), Palette.Magenta * 1.5f, 0.8f, 0.5f);

        // Particles
        Additive("FX_Soft", Color.white * 2.5f, softCircleTexture);
        Additive("FX_Ring", Color.white * 2f, ringTexture);
        Additive("FX_Shard", Color.white * 2f, null);
    }

    static Material SaveMaterial(string name, Material m)
    {
        string path = MaterialsDir + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.shader = m.shader;
            existing.CopyPropertiesFromMaterial(m);
            existing.shaderKeywords = m.shaderKeywords;
            existing.renderQueue = m.renderQueue;
            existing.globalIlluminationFlags = m.globalIlluminationFlags;
            m = existing;
            EditorUtility.SetDirty(m);
        }
        else
        {
            AssetDatabase.CreateAsset(m, path);
        }
        mats[name] = m;
        return m;
    }

    static Material Lit(string name, Color baseColor, Color emission, float smoothness, float metallic)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", baseColor);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        // Emission is always on so scripts can make things glow or flash at runtime
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
        // URP only keeps the emission keyword when the material is marked as emissive
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return SaveMaterial(name, m);
    }

    // Transparent unlit material (shield bubble, beacons)
    static Material Unlit(string name, Color color, bool transparent)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", color);
        if (transparent) MakeTransparent(m, false);
        return SaveMaterial(name, m);
    }

    // Additive particle material: overlapping particles add up and glow with bloom
    static Material Additive(string name, Color tint, Texture texture)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetColor("_BaseColor", tint);
        if (texture != null) m.SetTexture("_BaseMap", texture);
        MakeTransparent(m, true);
        return SaveMaterial(name, m);
    }

    static void MakeTransparent(Material m, bool additive)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
    }

    // ------------------------------------------------------------------ fonts
    static TMP_FontAsset fontTitle, fontBody, fontMono;
    static Material titleGlowCyan, titleGlowMagenta, titleGlowWhite;

    static void CreateFonts()
    {
        fontTitle = MakeFont("Inter-SemiBold");
        fontBody = MakeFont("Inter-Regular");
        fontMono = MakeFont("RobotoMono-Bold");

        titleGlowCyan = MakeGlowMaterial("Title Glow Cyan", fontTitle, Palette.Cyan);
        titleGlowMagenta = MakeGlowMaterial("Title Glow Magenta", fontTitle, Palette.Magenta);
        titleGlowWhite = MakeGlowMaterial("Title Glow White", fontTitle, new Color(1f, 1f, 1f, 0.6f));
    }

    static TMP_FontAsset MakeFont(string name)
    {
        string path = UIDir + "/Fonts/" + name + " SDF.asset";
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;

        Font font = AssetDatabase.LoadAssetAtPath<Font>(UIDir + "/Fonts/" + name + ".ttf");
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        asset.name = name + " SDF";
        string chars = "";
        for (char c = (char)32; c < 127; c++) chars += c;
        chars += "·•×–—…%°";
        asset.TryAddCharacters(chars, out string _);

        AssetDatabase.CreateAsset(asset, path);
        asset.material.name = name + " SDF Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        foreach (Texture2D atlas in asset.atlasTextures)
        {
            atlas.name = name + " SDF Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
        }
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    static Material MakeGlowMaterial(string name, TMP_FontAsset font, Color glow)
    {
        string path = UIDir + "/Fonts/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(font.material);
            AssetDatabase.CreateAsset(m, path);
        }
        m.CopyPropertiesFromMaterial(font.material);
        m.EnableKeyword("GLOW_ON");
        Color g = glow;
        g.a = 0.55f;
        m.SetColor("_GlowColor", g);
        m.SetFloat("_GlowOffset", 0f);
        m.SetFloat("_GlowInner", 0.05f);
        m.SetFloat("_GlowOuter", 0.55f);
        m.SetFloat("_GlowPower", 0.75f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ physics
    static PhysicsMaterial ballPhysics, slipperyPhysics;

    static void CreatePhysicsMaterials()
    {
        ballPhysics = MakePhysicsMaterial("BouncyBall", 0.65f, 0f, PhysicsMaterialCombine.Maximum);
        slipperyPhysics = MakePhysicsMaterial("Slippery", 0.2f, 0f, PhysicsMaterialCombine.Average);
    }

    static PhysicsMaterial MakePhysicsMaterial(string name, float bounce, float friction, PhysicsMaterialCombine bounceCombine)
    {
        string path = MaterialsDir + "/Physics/" + name + ".physicMaterial";
        PhysicsMaterial m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (m == null)
        {
            m = new PhysicsMaterial(name);
            AssetDatabase.CreateAsset(m, path);
        }
        m.bounciness = bounce;
        m.dynamicFriction = friction;
        m.staticFriction = friction;
        m.frictionCombine = PhysicsMaterialCombine.Minimum;
        m.bounceCombine = bounceCombine;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ post processing
    static VolumeProfile postProfile;

    static void CreatePostProcessProfile()
    {
        string path = "Assets/Settings/FlailstormPostFX.asset";
        AssetDatabase.DeleteAsset(path);
        postProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(postProfile, path);

        Bloom bloom = postProfile.Add<Bloom>(true);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(1.4f);
        bloom.scatter.Override(0.72f);
        bloom.highQualityFiltering.Override(true);

        Tonemapping tone = postProfile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.Neutral);

        ColorAdjustments color = postProfile.Add<ColorAdjustments>(true);
        color.contrast.Override(12f);
        color.saturation.Override(12f);
        color.postExposure.Override(0.1f);

        Vignette vignette = postProfile.Add<Vignette>(true);
        vignette.intensity.Override(0.32f);
        vignette.smoothness.Override(0.45f);
        vignette.color.Override(new Color(0.02f, 0f, 0.06f));

        ChromaticAberration chroma = postProfile.Add<ChromaticAberration>(true);
        chroma.intensity.Override(0.06f);

        FilmGrain grain = postProfile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.15f);

        foreach (VolumeComponent c in postProfile.components)
        {
            c.name = c.GetType().Name;
            AssetDatabase.AddObjectToAsset(c, postProfile);
        }
        EditorUtility.SetDirty(postProfile);
        AssetDatabase.SaveAssets();
    }
}
