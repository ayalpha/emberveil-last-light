using System.Collections.Generic;
using UnityEngine;

namespace Emberveil
{
    public sealed class ArenaVisuals : MonoBehaviour
    {
        private readonly List<Material> owned = new List<Material>();
        public Material Stone { get; private set; }
        public Material Dark { get; private set; }
        public Material Cyan { get; private set; }
        public Material Gold { get; private set; }
        public Material Magenta { get; private set; }
        public Material Glow { get; private set; }
        public readonly Vector3[] Portals = { new Vector3(-4.2f, 1.8f, 7f), new Vector3(0f, 2f, 8.8f), new Vector3(4.2f, 1.8f, 7f) };

        public void Build()
        {
            Shader lit = Resources.Load<Shader>("EmberveilLit");
            Shader glow = Resources.Load<Shader>("EmberveilGlow");
            if (lit == null || glow == null) throw new MissingReferenceException("Emberveil shaders must remain in Assets/Resources.");
            Stone = Material(lit, new Color(0.15f, 0.19f, 0.28f), 0f);
            Dark = Material(lit, new Color(0.035f, 0.055f, 0.09f), 0f);
            Cyan = Material(lit, new Color(0.15f, 0.85f, 1f), 1.2f);
            Gold = Material(lit, new Color(1f, 0.53f, 0.12f), 1.1f);
            Magenta = Material(lit, new Color(0.85f, 0.12f, 0.45f), 1f);
            Glow = Material(glow, Color.white, 0f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.025f, 0.035f, 0.09f);
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.ambientLight = new Color(0.22f, 0.25f, 0.4f);
            GameObject sun = new GameObject("Moonlight");
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            light.color = new Color(0.55f, 0.68f, 1f);
            light.shadows = LightShadows.None;

            Shape("Ancient arena", PrimitiveType.Cylinder, new Vector3(0f, -0.18f, 3f), new Vector3(17f, 0.16f, 17f), Stone);
            Shape("Outer ground", PrimitiveType.Cylinder, new Vector3(0f, -0.4f, 4f), new Vector3(65f, 0.15f, 65f), Dark);
            Ring("Runic circle", new Vector3(0f, 0.02f, 2f), 4.2f, 0.025f, Cyan, true);
            Ring("Inner circle", new Vector3(0f, 0.025f, 1.2f), 1.1f, 0.02f, Gold, true);
            for (int i = 0; i < 12; i++)
            {
                float angle = (i * 30f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(angle) * 7.2f, 0f, 3f + Mathf.Cos(angle) * 7.2f);
                Shape("Standing stone", PrimitiveType.Cube, p + Vector3.up * 1.1f, new Vector3(0.65f, 2.2f, 0.8f), Stone);
                Shape("Stone ember", PrimitiveType.Cube, p + Vector3.up * 2.25f, new Vector3(0.25f, 0.08f, 0.35f), Gold);
            }
            for (int i = 0; i < 20; i++)
            {
                float angle = i * 137.5f * Mathf.Deg2Rad;
                float radius = 12f + (i % 4) * 2f;
                Vector3 p = new Vector3(Mathf.Sin(angle) * radius, 0f, 4f + Mathf.Cos(angle) * radius);
                GameObject trunk = Shape("Ash tree", PrimitiveType.Cylinder, p + Vector3.up * 2.5f, new Vector3(0.55f, 2.5f, 0.55f), Dark);
                trunk.transform.rotation = Quaternion.Euler((i % 3 - 1) * 7f, i * 19f, 0f);
                Shape("Canopy", PrimitiveType.Sphere, p + Vector3.up * 5.5f, new Vector3(3f, 2.8f, 3f), Dark);
            }
            for (int i = 0; i < Portals.Length; i++)
            {
                Ring("Rift " + (i + 1), Portals[i], 1.05f, 0.05f, Magenta, false);
                Shape("Rift foundation", PrimitiveType.Cube, Portals[i] + Vector3.down * 1.65f, new Vector3(2.4f, 0.3f, 0.8f), Stone);
            }
            Shape("Moon", PrimitiveType.Sphere, new Vector3(-10f, 12f, 29f), Vector3.one * 3.5f, Cyan);
            for (int i = 0; i < 30; i++)
            {
                float x = Mathf.Sin(i * 4.71f) * 22f;
                float y = 6f + (i % 7) * 1.5f;
                Shape("Ember star", PrimitiveType.Sphere, new Vector3(x, y, 24f), Vector3.one * 0.045f, Gold);
            }
        }

        private Material Material(Shader shader, Color color, float emission)
        {
            Material material = new Material(shader);
            material.SetColor("_Color", color);
            if (material.HasProperty("_Emission")) material.SetFloat("_Emission", emission);
            owned.Add(material);
            return material;
        }

        public GameObject Shape(string label, PrimitiveType kind, Vector3 position, Vector3 scale, Material material, Transform parent = null, bool solid = false)
        {
            GameObject item = GameObject.CreatePrimitive(kind);
            item.name = label;
            item.transform.SetParent(parent == null ? transform : parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            item.GetComponent<Collider>().enabled = solid;
            return item;
        }

        public LineRenderer Ring(string label, Vector3 center, float radius, float width, Material material, bool horizontal)
        {
            LineRenderer line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.transform.localPosition = center;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.startWidth = line.endWidth = width;
            line.sharedMaterial = material;
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI * 2f / 48f;
                line.SetPosition(i, horizontal ? new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius)
                    : new Vector3(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius, 0f));
            }
            return line;
        }

        public TextMesh Text(string label, Vector3 position, float size)
        {
            GameObject item = new GameObject(label);
            item.transform.SetParent(transform, false);
            item.transform.localPosition = position;
            TextMesh text = item.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 48;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.text = label;
            item.GetComponent<Renderer>().sharedMaterial = text.font.material;
            return text;
        }

        private void OnDestroy() { foreach (Material material in owned) Destroy(material); }
    }
}
