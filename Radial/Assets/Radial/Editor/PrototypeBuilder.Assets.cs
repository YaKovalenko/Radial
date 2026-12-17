using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Radial.EditorTools
{
    public static partial class PrototypeBuilder
    {
        static void SetupRendering()
        {
            string rdPath = RenderDir + "/Radial_ForwardRenderer.asset";
            string rpPath = RenderDir + "/Radial_URP.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
            if (!rd)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, rdPath);
            }
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (!rp)
            {
                rp = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(rp, rpPath);
            }
            rp.shadowDistance = 60f;
            EditorUtility.SetDirty(rp);
            GraphicsSettings.defaultRenderPipeline = rp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static void SetupPlayer()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.enableFrameTimingStats = true;
        }

        static void ImportSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool sky = path.Contains("dusk_sky");
                var type = sky ? TextureImporterType.Default : TextureImporterType.Sprite;
                if (ti.textureType == type && (sky || ti.spriteImportMode == SpriteImportMode.Single)) continue;
                ti.textureType = type;
                if (!sky) ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = sky;
                ti.SaveAndReimport();
            }
        }

        static Texture2D Tex(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        static Sprite Spr(string p) => AssetDatabase.LoadAssetAtPath<Sprite>(p);

        static Material Lit(string name, Color c, float smooth = 0.35f)
        {
            var m = MatAsset(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.enableInstancing = true;
            return m;
        }

        static Material Unlit(string name, Texture2D tex)
        {
            var m = MatAsset(name, "Universal Render Pipeline/Unlit");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            return m;
        }

        static Material MatAsset(string name, string shader)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            else m.shader = Shader.Find(shader);
            EditorUtility.SetDirty(m);
            return m;
        }

        static PhysicsMaterial SlickMaterial()
        {
            string path = MatDir + "/PM_Slick.asset";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (!m) { m = new PhysicsMaterial("PM_Slick"); AssetDatabase.CreateAsset(m, path); }
            m.dynamicFriction = 0.05f;
            m.staticFriction = 0.05f;
            m.frictionCombine = PhysicsMaterialCombine.Minimum;
            m.bounciness = 0f;
            EditorUtility.SetDirty(m);
            return m;
        }

        static float OpaqueRadius(string path)
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height, minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (px[y * w + x].a < 128) continue;
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            Object.DestroyImmediate(tex);
            float ppu = Spr(path).pixelsPerUnit;
            return Mathf.Max(maxX - minX + 1, maxY - minY + 1) * 0.5f / ppu;
        }

        static Transform Sprite(Transform parent, string name, Sprite sprite, Material mat, float scale, Vector3 pos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat) sr.sharedMaterial = mat;
            sr.sortingOrder = order;
            return go.transform;
        }

        static Material s_spriteMat;
        static Sprite s_square, s_circle, s_cell;

        static Sprite FlatSprite(string name, bool circle, bool rimArg = true)
        {
            const int n = 128;
            string dir = Art + "/Flat";
            string path = $"{dir}/{name}.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(dir);
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                float c = (n - 1) * 0.5f, r = n * 0.5f, rim = 7f;
                bool withRim = rimArg;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float inside;
                    if (circle) inside = r - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    else inside = Mathf.Min(Mathf.Min(x, y), Mathf.Min(n - 1 - x, n - 1 - y)) + 0.5f;
                    float a = Mathf.Clamp01(inside + 0.5f);
                    float shade = withRim && inside < rim ? 0.8f : 1f;
                    tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = n;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Material FlatMaterial(Texture tex)
        {
            var m = MatAsset("M_Flat_" + tex.name, s_spriteMat.shader.name);
            m.mainTexture = tex;
            m.enableInstancing = true;
            return m;
        }

        static SpriteRenderer Flat(Transform parent, bool circle, Color color, int order)
        {
            var v = new GameObject("View");
            v.transform.SetParent(parent, false);
            var sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = circle ? s_circle : s_square;
            sr.sharedMaterial = s_spriteMat;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        static void Flatten(GameObject go, bool circle, Color color, int order)
        {
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            Flat(go.transform, circle, color, order);
        }
    }
}
