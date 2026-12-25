using System;
using System.Collections.Generic;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CreateAssetMenuAttribute : Attribute
    {
        public string fileName;
        public string menuName;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class HeaderAttribute : Attribute
    {
        public HeaderAttribute(string header) { }
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class RequireComponentAttribute : Attribute
    {
        public RequireComponentAttribute(Type requiredComponent) { }
    }

    public static class Mathf
    {
        public const float PI = 3.14159265f;
        public const float Rad2Deg = 57.2957795f;
        public const float Deg2Rad = 0.01745329f;
        public static float Abs(float f) => Math.Abs(f);
        public static float Sign(float f) => f >= 0f ? 1f : -1f;
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
        public static int RoundToInt(float f) => (int)Math.Round(f);
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }

    public static class Random
    {
        public static float value => 0.5f;
        public static float Range(float min, float max) => min;
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0f, 0f);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static float Distance(Vector2 a, Vector2 b) => (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-6f ? this / m : zero; } }
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => new Quaternion { w = 1f };
        public static Quaternion Euler(float x, float y, float z) => identity;
        public static Vector3 operator *(Quaternion q, Vector3 v) => v;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; this.a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f, 1f);
        public static Color Lerp(Color a, Color b, float t) => new Color(Mathf.Lerp(a.r, b.r, t), Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t), Mathf.Lerp(a.a, b.a, t));
        public static Color operator *(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a);
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Vector2 size => new Vector2(width, height);
        public bool Overlaps(Rect other) => false;
    }

    public struct Ray { }
    public struct RaycastHit { public Collider collider; }

    public enum LightType { Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum CameraClearFlags { Skybox, SolidColor }
    public enum PrimitiveType { Sphere, Capsule, Cube }
    public enum RenderMode { ScreenSpaceOverlay }
    public enum TextAnchor { UpperLeft, MiddleLeft, MiddleCenter }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }

    public class Object
    {
        public string name;
        public static void Destroy(Object obj) { }
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object => original;
        public static T Instantiate<T>(T original, Vector3 pos, Quaternion rot, Transform parent) where T : Object => original;
        public static T FindFirstObjectByType<T>() where T : Object => default(T);
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public class Component : Object
    {
        public Transform transform { get; set; }
        public GameObject gameObject { get; set; }
        public T GetComponent<T>() where T : Component => default(T);
        public T GetComponentInParent<T>() where T : Component => default(T);
        public T GetComponentInChildren<T>() where T : Component => default(T);
    }

    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { }
    public class Font : Object { }

    public static class Resources
    {
        public static T GetBuiltinResource<T>(string path) where T : Object => default(T);
    }

    public static class Application
    {
        public static string persistentDataPath => "/tmp";
    }

    public static class Screen
    {
        public static int width => 1280;
        public static int height => 720;
    }

    public static class Time
    {
        public static float time => 0f;
        public static float deltaTime => 0.016f;
        public static float unscaledDeltaTime => 0.016f;
    }

    public static class Debug
    {
        public static void Log(object msg) { }
    }

    public static class RenderSettings
    {
        public static Color ambientLight;
    }

    public static class JsonUtility
    {
        public static string ToJson(object obj, bool prettyPrint = false) => "{}";
        public static T FromJson<T>(string json) => default(T);
    }

    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance) { hit = default(RaycastHit); return false; }
    }

    public class Shader : Object
    {
        public static Shader Find(string name) => new Shader();
    }

    public class Material : Object
    {
        public Color color;
        public int renderQueue;
        public Material(Shader s) { }
        public bool HasProperty(string name) => true;
        public void SetColor(string name, Color v) { }
        public Color GetColor(string name) => color;
        public void SetFloat(string name, float v) { }
        public void EnableKeyword(string k) { }
    }

    public class Mesh : Object
    {
        public Rendering.IndexFormat indexFormat;
        public int subMeshCount;
        public void SetVertices(List<Vector3> v) { }
        public void SetNormals(List<Vector3> n) { }
        public void SetTriangles(List<int> t, int sub) { }
        public void RecalculateBounds() { }
    }

    public class GameObject : Object
    {
        public string tag;
        public Transform transform { get; set; } = new Transform();
        public GameObject() { }
        public GameObject(string name) { this.name = name; }
        public T AddComponent<T>() where T : Component, new() => new T { gameObject = this, transform = transform };
        public T GetComponent<T>() where T : Component => default(T);
        public void SetActive(bool a) { }
        public static GameObject CreatePrimitive(PrimitiveType type) => new GameObject();
    }

    public class Transform : Component
    {
        public Vector3 position;
        public Vector3 localPosition;
        public Vector3 localScale;
        public Vector3 up;
        public Quaternion rotation;
        public Quaternion localRotation;
        public void SetParent(Transform p, bool stay) { }
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, anchoredPosition, sizeDelta;
        public Rect rect => new Rect(0f, 0f, 1280f, 720f);
    }

    public class Camera : Behaviour
    {
        public bool orthographic;
        public float orthographicSize, nearClipPlane, farClipPlane;
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
        public Ray ScreenPointToRay(Vector2 p) => default(Ray);
        public Vector3 WorldToScreenPoint(Vector3 p) => new Vector3(640f, 360f, 10f);
    }

    public class AudioListener : Behaviour { }
    public class Light : Behaviour { public LightType type; public LightShadows shadows; public Color color; public float range, intensity; }
    public class Collider : Component { }
    public class BoxCollider : Collider { public Vector3 size; }
    public class CapsuleCollider : Collider { public Vector3 center; public float radius, height; }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component { public Material[] sharedMaterials; public Material sharedMaterial; public Rendering.ShadowCastingMode shadowCastingMode; }
    public class MeshRenderer : Renderer { }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }

    namespace Rendering
    {
        public enum IndexFormat { UInt16, UInt32 }
        public enum ShadowCastingMode { Off, On }
        public enum BlendMode { SrcAlpha = 5, OneMinusSrcAlpha = 10 }
        public enum RenderQueue { Transparent = 3000 }
    }

    namespace UI
    {
        public class Graphic : MonoBehaviour { public Color color; public bool raycastTarget; public RectTransform rectTransform => new RectTransform(); }
        public class Image : Graphic { }
        public class Text : Graphic { public Font font; public int fontSize; public TextAnchor alignment; public string text; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; }
        public class ButtonClickedEvent { public void AddListener(Action cb) { } }
        public class Button : MonoBehaviour { public Graphic targetGraphic; public ButtonClickedEvent onClick = new ButtonClickedEvent(); }
        public class CanvasScaler : MonoBehaviour
        {
            public enum ScaleMode { ScaleWithScreenSize }
            public ScaleMode uiScaleMode;
            public Vector2 referenceResolution;
            public float matchWidthOrHeight;
        }
        public class GraphicRaycaster : MonoBehaviour { }
    }

    namespace EventSystems
    {
        public class EventSystem : MonoBehaviour
        {
            public static EventSystem current => null;
            public bool IsPointerOverGameObject() => false;
        }
        public class StandaloneInputModule : MonoBehaviour { }
    }

    namespace InputSystem
    {
        public class ButtonControl { public bool isPressed; public bool wasPressedThisFrame; }
        public class Vector2Control { public Vector2 ReadValue() => Vector2.zero; }
        public class Keyboard
        {
            public static Keyboard current => null;
            public ButtonControl aKey = new ButtonControl(), dKey = new ButtonControl(), sKey = new ButtonControl(), wKey = new ButtonControl();
            public ButtonControl leftArrowKey = new ButtonControl(), rightArrowKey = new ButtonControl(), downArrowKey = new ButtonControl(), upArrowKey = new ButtonControl();
            public ButtonControl qKey = new ButtonControl(), eKey = new ButtonControl(), spaceKey = new ButtonControl();
            public ButtonControl digit1Key = new ButtonControl(), digit2Key = new ButtonControl(), digit3Key = new ButtonControl();
        }
        public class Mouse
        {
            public static Mouse current => null;
            public Vector2Control scroll = new Vector2Control();
            public Vector2Control position = new Vector2Control();
            public ButtonControl leftButton = new ButtonControl(), rightButton = new ButtonControl(), middleButton = new ButtonControl();
        }
        public class TouchControl { public ButtonControl press = new ButtonControl(); public Vector2Control position = new Vector2Control(); }
        public class Touchscreen
        {
            public static Touchscreen current => null;
            public List<TouchControl> touches = new List<TouchControl>();
        }
        namespace UI
        {
            public class InputSystemUIInputModule : MonoBehaviour { }
        }
    }

    namespace SceneManagement
    {
        public struct Scene { }
    }
}

namespace UnityEditor
{
    using UnityEngine;

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItemAttribute : Attribute
    {
        public MenuItemAttribute(string itemName) { }
    }

    public sealed class EditorBuildSettingsScene
    {
        public EditorBuildSettingsScene(string path, bool enabled) { }
    }

    public static class EditorBuildSettings
    {
        public static EditorBuildSettingsScene[] scenes;
    }

    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : Object => default(T);
        public static void CreateAsset(Object asset, string path) { }
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static bool IsValidFolder(string path) => true;
        public static string CreateFolder(string parent, string name) => "";
    }

    namespace SceneManagement
    {
        public enum NewSceneSetup { EmptyScene }
        public enum NewSceneMode { Single }
        public static class EditorSceneManager
        {
            public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m) => default(UnityEngine.SceneManagement.Scene);
            public static bool SaveScene(UnityEngine.SceneManagement.Scene s, string path) => true;
        }
    }
}
