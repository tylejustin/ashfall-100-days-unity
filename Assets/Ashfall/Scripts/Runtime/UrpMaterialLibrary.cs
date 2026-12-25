using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashfall.Runtime
{
    /// <summary>
    /// Cached material provider using official built-in URP shaders (zero custom HLSL pink-shader risk).
    /// </summary>
    public class UrpMaterialLibrary
    {
        private readonly Shader _litShader;
        private readonly Shader _unlitShader;
        private readonly Dictionary<int, Material> _cache = new Dictionary<int, Material>();
        private readonly List<Material> _owned = new List<Material>();

        public UrpMaterialLibrary()
        {
            _litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_litShader == null) _litShader = Shader.Find("Standard");
            _unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (_unlitShader == null) _unlitShader = Shader.Find("Unlit/Color");
        }

        private static byte Quantize(float v)
        {
            int b = Mathf.Clamp(Mathf.RoundToInt(v * 255f / 8f) * 8, 0, 255);
            return (byte)b;
        }

        private static int BuildKey(byte r, byte g, byte b, byte a, bool unlit, bool emissive)
        {
            int h = 17;
            h = h * 31 + r;
            h = h * 31 + g;
            h = h * 31 + b;
            h = h * 31 + a;
            h = h * 31 + (unlit ? 1 : 0);
            h = h * 31 + (emissive ? 2 : 0);
            return h;
        }

        public Material GetLit(Color color, float smoothness = 0.22f, float metallic = 0.0f)
        {
            byte r = Quantize(color.r);
            byte g = Quantize(color.g);
            byte b = Quantize(color.b);
            byte a = 255;
            int key = BuildKey(r, g, b, a, false, false);
            Material mat;
            if (_cache.TryGetValue(key, out mat)) return mat;

            mat = new Material(_litShader);
            mat.name = "AshfallLit_" + r + "_" + g + "_" + b;
            Color c = new Color(r / 255f, g / 255f, b / 255f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            _cache[key] = mat;
            _owned.Add(mat);
            return mat;
        }

        public Material GetUnlit(Color color, float alpha = 1.0f)
        {
            byte r = Quantize(color.r);
            byte g = Quantize(color.g);
            byte b = Quantize(color.b);
            byte a = Quantize(alpha);
            int key = BuildKey(r, g, b, a, true, alpha < 0.99f);
            Material mat;
            if (_cache.TryGetValue(key, out mat)) return mat;

            mat = new Material(_unlitShader);
            mat.name = "AshfallUnlit_" + r + "_" + g + "_" + b + "_" + a;
            Color c = new Color(r / 255f, g / 255f, b / 255f, a / 255f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);

            if (a < 250)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }

            _cache[key] = mat;
            _owned.Add(mat);
            return mat;
        }

        public Material CreateUniqueTransparent(Color color, float alpha, bool unlit)
        {
            Material mat = new Material(unlit ? _unlitShader : _litShader);
            Color c = new Color(color.r, color.g, color.b, alpha);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            _owned.Add(mat);
            return mat;
        }

        public void DisposeAll()
        {
            for (int i = 0; i < _owned.Count; i++)
            {
                if (_owned[i] != null) Object.Destroy(_owned[i]);
            }
            _owned.Clear();
            _cache.Clear();
        }
    }
}
