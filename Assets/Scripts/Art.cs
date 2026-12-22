using System.Collections.Generic;
using UnityEngine;

namespace AxeThrowing
{
    /// <summary>Builds every mesh, material and texture in code, so the project needs no art files.</summary>
    public static class Art
    {
        static Material baseMaterial;

        public static Material Mat(Color colour, float smoothness = 0.15f, float metallic = 0f, Texture texture = null)
        {
            if (baseMaterial == null) baseMaterial = Resources.Load<Material>("Surface");
            var m = new Material(baseMaterial) { color = colour, mainTexture = texture };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        public static GameObject Part(PrimitiveType type, string name, Transform parent,
            Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>()); // flight is calculated, not simulated
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        public static Texture2D Wood(int size, Color dark, Color light, int planks, int seed)
        {
            var random = new System.Random(seed);
            var shade = new float[planks];
            for (int i = 0; i < planks; i++) shade[i] = (float)random.NextDouble() * 0.3f - 0.15f;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int plank = x * planks / size;
                    float grain = Mathf.PerlinNoise(x * 0.09f + plank * 13f + seed, y * 0.008f);
                    float fine = Mathf.PerlinNoise(x * 0.5f, y * 0.04f + seed);
                    Color c = Color.Lerp(dark, light, Mathf.Clamp01(grain * 0.8f + fine * 0.3f + shade[plank]));
                    if (x * planks % size < planks * 2) c *= 0.55f; // gap between planks
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            return Apply(size, pixels);
        }

        /// <summary>Wooden board with the scoring rings painted to match ThrowMath exactly.</summary>
        public static Texture2D Target()
        {
            const int size = 1024;
            Texture2D wood = Wood(size, new Color(0.55f, 0.38f, 0.2f), new Color(0.84f, 0.66f, 0.42f), 6, 7);
            Color[] pixels = wood.GetPixels();
            Object.Destroy(wood);

            var black = new Color(0.07f, 0.06f, 0.06f);
            var red = new Color(0.72f, 0.09f, 0.07f);
            var blue = new Color(0.08f, 0.33f, 0.75f);
            float metres = ThrowMath.BoardHalfSize * 2f / size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) * metres - ThrowMath.BoardHalfSize,
                        (y + 0.5f) * metres - ThrowMath.BoardHalfSize + ThrowMath.BoardCentreHeight);
                    int i = y * size + x;
                    float r = Vector2.Distance(p, new Vector2(0f, ThrowMath.BoardCentreHeight));

                    if (r <= ThrowMath.RingRadii[0]) pixels[i] = Color.Lerp(pixels[i], red, 0.92f);
                    else if (r <= ThrowMath.RingRadii[1]) pixels[i] = Color.Lerp(pixels[i], black, 0.85f);
                    foreach (float radius in ThrowMath.RingRadii)
                    {
                        if (Mathf.Abs(r - radius) < 0.007f) pixels[i] = radius < 0.1f ? Color.white : black;
                    }
                    foreach (Vector2 dot in ThrowMath.KillShots)
                    {
                        float d = Vector2.Distance(p, dot);
                        if (d <= ThrowMath.KillShotRadius) pixels[i] = blue;
                        else if (d <= ThrowMath.KillShotRadius + 0.008f) pixels[i] = Color.white;
                    }
                }
            }
            return Apply(size, pixels);
        }

        static Texture2D Apply(int size, Color[] pixels)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { anisoLevel = 8 };
            t.SetPixels(pixels);
            t.Apply();
            return t;
        }

        /// <summary>A hatchet: handle along +Y, cutting edge facing +Z, pivot at the spin centre.</summary>
        public static GameObject Axe()
        {
            var root = new GameObject("Axe");
            Material wood = Mat(Color.white, 0.35f, 0f,
                Wood(256, new Color(0.42f, 0.25f, 0.12f), new Color(0.7f, 0.48f, 0.26f), 1, 3));
            Material grip = Mat(new Color(0.09f, 0.07f, 0.06f), 0.1f);
            Material iron = Mat(new Color(0.2f, 0.21f, 0.23f), 0.55f, 0.8f);
            Material edge = Mat(new Color(0.82f, 0.84f, 0.87f), 0.75f, 0.85f);

            // Unity cylinders are 2 units tall, so the Y scale is half the length.
            Part(PrimitiveType.Cylinder, "Handle", root.transform, new Vector3(0f, -0.02f, 0f),
                new Vector3(0.038f, 0.25f, 0.048f), wood);
            Part(PrimitiveType.Cylinder, "Grip", root.transform, new Vector3(0f, -0.18f, 0f),
                new Vector3(0.043f, 0.085f, 0.054f), grip);
            Part(PrimitiveType.Sphere, "Knob", root.transform, new Vector3(0f, -0.27f, 0f),
                new Vector3(0.05f, 0.035f, 0.065f), wood);

            // Head outline as (z, y), extruded across X.
            Extrude("Head", root.transform, new[]
            {
                new Vector2(-0.055f, 0.165f), new Vector2(-0.055f, 0.235f), new Vector2(0.03f, 0.235f),
                new Vector2(0.115f, 0.285f), new Vector2(0.115f, 0.095f), new Vector2(0.03f, 0.165f)
            }, 0.046f, iron);
            Extrude("Edge", root.transform, new[]
            {
                new Vector2(0.115f, 0.095f), new Vector2(0.115f, 0.285f), new Vector2(0.142f, 0.25f),
                new Vector2(0.152f, 0.19f), new Vector2(0.142f, 0.13f)
            }, 0.018f, edge);
            return root;
        }

        // Outline must be convex-or-fan-friendly from its first point and wound clockwise in (z, y).
        static void Extrude(string name, Transform parent, Vector2[] outline, float thickness, Material material)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float half = thickness / 2f;
            int n = outline.Length;
            Vector3 At(int i, float x) => new Vector3(x, outline[i % n].y, outline[i % n].x);

            // Both windings are added so that no face can be culled by mistake.
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int s = vertices.Count;
                vertices.AddRange(new[] { a, b, c, a, c, b });
                for (int i = 0; i < 6; i++) triangles.Add(s + i);
            }

            for (int i = 1; i < n - 1; i++)
            {
                Triangle(At(0, half), At(i, half), At(i + 1, half));
                Triangle(At(0, -half), At(i + 1, -half), At(i, -half));
            }
            for (int i = 0; i < n; i++)
            {
                Triangle(At(i, -half), At(i + 1, -half), At(i + 1, half));
                Triangle(At(i, -half), At(i + 1, half), At(i, half));
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
