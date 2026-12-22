using UnityEngine;

namespace AxeThrowing
{
    /// <summary>The throwing lane: floor, cage, lights and the movable target stand.</summary>
    public static class Arena
    {
        public static void Build(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.055f, 0.05f);
            camera.fieldOfView = 52f;
            camera.nearClipPlane = 0.05f;
            camera.transform.position = new Vector3(0f, 1.75f, -0.45f);
            camera.transform.rotation = Quaternion.Euler(4f, 0f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.32f, 0.29f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = camera.backgroundColor;
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 22f;
            QualitySettings.shadowDistance = 20f;

            var root = new GameObject("Arena").transform;

            Material floor = Art.Mat(Color.white, 0.2f, 0f,
                Art.Wood(512, new Color(0.2f, 0.13f, 0.08f), new Color(0.38f, 0.26f, 0.16f), 10, 11));
            Material wall = Art.Mat(Color.white, 0.05f, 0f,
                Art.Wood(512, new Color(0.17f, 0.11f, 0.07f), new Color(0.3f, 0.2f, 0.13f), 14, 23));
            Material post = Art.Mat(new Color(0.14f, 0.13f, 0.13f), 0.3f, 0.5f);
            Material line = Art.Mat(new Color(0.75f, 0.12f, 0.08f));
            Material lamp = Art.Mat(new Color(1f, 0.82f, 0.5f));
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.35f) * 1.5f);

            Art.Part(PrimitiveType.Cube, "Floor", root, new Vector3(0f, -0.1f, 4f), new Vector3(8f, 0.2f, 14f), floor);
            Art.Part(PrimitiveType.Cube, "BackWall", root, new Vector3(0f, 2f, 9f), new Vector3(8f, 4.4f, 0.2f), wall);
            Art.Part(PrimitiveType.Cube, "ThrowLine", root, new Vector3(0f, 0.005f, 0.9f), new Vector3(2.6f, 0.01f, 0.08f), line);

            foreach (float side in new[] { -1f, 1f })
            {
                Art.Part(PrimitiveType.Cube, "LaneLine", root, new Vector3(side * 1.3f, 0.005f, 4.5f),
                    new Vector3(0.05f, 0.01f, 8.8f), line);
                Art.Part(PrimitiveType.Cube, "SideWall", root, new Vector3(side * 3.2f, 1.6f, 4f),
                    new Vector3(0.2f, 3.6f, 14f), wall);
                for (float z = 1f; z <= 8.5f; z += 1.5f)
                {
                    Art.Part(PrimitiveType.Cube, "CagePost", root, new Vector3(side * 1.75f, 1.5f, z),
                        new Vector3(0.07f, 3f, 0.07f), post);
                }
                foreach (float height in new[] { 0.9f, 2.95f })
                {
                    Art.Part(PrimitiveType.Cube, "CageRail", root, new Vector3(side * 1.75f, height, 4.75f),
                        new Vector3(0.05f, 0.05f, 7.5f), post);
                }
            }

            var sun = new GameObject("Key Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 0.8f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38f, -22f, 0f);

            foreach (float z in new[] { 2.5f, 5.5f })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    GameObject bulb = Art.Part(PrimitiveType.Sphere, "Lamp", root,
                        new Vector3(side * 1.75f, 3.08f, z), Vector3.one * 0.16f, lamp);
                    bulb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var glow = new GameObject("Lamp Light").AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.75f, 0.45f);
                glow.range = 6f;
                glow.intensity = 0.9f;
                glow.transform.position = new Vector3(0f, 2.9f, z - 0.3f);
            }
        }

        /// <summary>The stand's origin is at floor level, on the face of the board.</summary>
        public static Transform BuildTarget()
        {
            var root = new GameObject("Target").transform;
            float size = ThrowMath.BoardHalfSize * 2f;
            float centre = ThrowMath.BoardCentreHeight;

            Material planks = Art.Mat(Color.white, 0.08f, 0f,
                Art.Wood(256, new Color(0.4f, 0.27f, 0.15f), new Color(0.65f, 0.48f, 0.3f), 5, 41));
            Art.Part(PrimitiveType.Cube, "Backing", root, new Vector3(0f, centre, 0.09f),
                new Vector3(size, size, 0.16f), planks);
            Art.Part(PrimitiveType.Quad, "Face", root, new Vector3(0f, centre, 0f),
                new Vector3(size, size, 1f), Art.Mat(Color.white, 0.05f, 0f, Art.Target()));

            foreach (float side in new[] { -1f, 1f })
            {
                Art.Part(PrimitiveType.Cube, "Leg", root, new Vector3(side * 0.55f, 0.75f, 0.24f),
                    new Vector3(0.11f, 1.5f, 0.11f), planks);
                Art.Part(PrimitiveType.Cube, "Foot", root, new Vector3(side * 0.55f, 0.05f, 0.24f),
                    new Vector3(0.14f, 0.1f, 0.8f), planks);
            }
            return root;
        }
    }
}
