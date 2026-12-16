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
    /// <summary>
    /// Builds the stage-1 content: shared materials, fragment / obstacle / block prefabs and the playable scene.
    /// Menu: Radial/Build Prototype. Re-running overwrites the generated assets.
    /// </summary>
    public static class PrototypeBuilder
    {
        const string Root = "Assets/Radial";
        const string Art = "Assets/Radial/Assets"; // sprite pack
        const string MatDir = Root + "/Materials";
        const string FragDir = Root + "/Prefabs/Fragments";
        const string ObsDir = Root + "/Prefabs/Obstacles";
        const string BlockDir = Root + "/Prefabs/Blocks";
        const string RenderDir = Root + "/Rendering";
        const string ConfigDir = Root + "/Config";
        public const string ScenePath = Root + "/Scenes/Radial_Prototype.unity";

        [MenuItem("Radial/Build Prototype")]
        public static void Build()
        {
            foreach (var d in new[] { MatDir, FragDir, ObsDir, BlockDir, RenderDir, ConfigDir, Root + "/Scenes" })
                Directory.CreateDirectory(d);
            AssetDatabase.Refresh();

            SetupRendering();
            SetupPlayer();
            ImportSprites();

            // ---------- shared materials ----------
            var mTile = Lit("M_Tile", new Color(0.60f, 0.89f, 0.76f));
            var mBeam = Lit("M_Beam", new Color(0.27f, 0.62f, 0.50f));
            var mSphere = Lit("M_Sphere", new Color(0.52f, 0.86f, 0.73f), 0.75f);
            var mBlade = Lit("M_Blade", new Color(0.74f, 0.62f, 0.92f));
            var mHinge = Lit("M_Hinge", new Color(0.22f, 0.13f, 0.26f));
            var mSky = Unlit("M_Sky", Tex(Art + "/Environment/dusk_sky_9x16.png"));
            var spriteMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

            // ---------- fragments (prebuilt, shared mesh + material) ----------
            var fTile = FragmentPrefab("Frag_Tile", PrimitiveType.Cube, new Vector3(0.92f, 0.92f, 0.92f), mTile, false);
            var fBeam = FragmentPrefab("Frag_Beam", PrimitiveType.Cube, new Vector3(0.98f, 0.35f, 0.7f), mBeam, false);
            var fSphere = FragmentPrefab("Frag_Sphere", PrimitiveType.Sphere, Vector3.one * 1.3f, mSphere, true);
            var fBlade = FragmentPrefab("Frag_BladeSegment", PrimitiveType.Cube, new Vector3(0.93f, 0.5f, 0.6f), mBlade, false);

            // ---------- obstacles ----------
            var oBridge = TileBridge(fTile);
            var oShelfL = SphereShelf("Obs_SphereShelf_L", -1, fBeam, fSphere);
            var oShelfR = SphereShelf("Obs_SphereShelf_R", +1, fBeam, fSphere);
            var oBladeL = Blade("Obs_Blade_L", +1, fBlade, mHinge);
            var oBladeR = Blade("Obs_Blade_R", -1, fBlade, mHinge);

            // ---------- blocks ----------
            var bBridge = BlockPrefab("Block_TileBridge", 6f, root =>
            {
                Place(oBridge, root, new Vector3(0, 0.5f, 0));
                Place(oBridge, root, new Vector3(0, 4.5f, 0));
            });
            var bSpheres = BlockPrefab("Block_SphereSupports", 10f, root =>
            {
                Place(oShelfL, root, new Vector3(0, 1f, 0));
                Place(oShelfR, root, new Vector3(0, 5f, 0));
                Place(oShelfL, root, new Vector3(0, 9f, 0));
            });
            var bBlades = BlockPrefab("Block_Blades", 12f, root =>
            {
                BladeInstance(oBladeL, root, 1.5f, 0f);
                BladeInstance(oBladeR, root, 5f, 120f);
                BladeInstance(oBladeL, root, 8.5f, 240f);
                BladeInstance(oBladeR, root, 11.5f, 60f);
            });

            BuildScene(new[] { bBridge, bSpheres, bBlades }, new[] { 4f, 5f, 5f }, mSky, spriteMat);
            AssetDatabase.SaveAssets();
            Debug.Log("[Radial] Prototype built: " + ScenePath);
        }

        // ================= assets =================

        static void SetupRendering()
        {
            // The project came from the 2D template (2D Renderer). The 3D prototype needs the Universal (forward) renderer.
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

        static GameObject Save(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject FragmentPrefab(string name, PrimitiveType type, Vector3 scale, Material mat, bool dynamic)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (dynamic)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.mass = 3f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
            }
            go.AddComponent<Fragment>();
            return Save(go, $"{FragDir}/{name}.prefab");
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 localPos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = localPos;
            return go;
        }

        static GameObject TileBridge(GameObject tile)
        {
            var root = new GameObject("Obs_TileBridge");
            root.AddComponent<Obstacle>();
            for (int row = 0; row < 2; row++)
            for (int col = -4; col <= 4; col++)
                Place(tile, root.transform, new Vector3(col, row, 0)).name = $"Tile_{row}_{col + 4}";
            return Save(root, $"{ObsDir}/Obs_TileBridge.prefab");
        }

        /// <param name="wall">-1: shelf attached to the left wall, +1: right wall.</param>
        static GameObject SphereShelf(string name, int wall, GameObject beam, GameObject sphere)
        {
            var root = new GameObject(name);
            var obs = root.AddComponent<SphereOnSupports>();
            var supports = new Fragment[5];
            for (int i = 0; i < supports.Length; i++)
            {
                // from the wall (|x| = 4) inward to the centre (x = 0)
                var b = Place(beam, root.transform, new Vector3(wall * (4f - i), 0f, 0f));
                b.name = $"Support_{i}";
                supports[i] = b.GetComponent<Fragment>();
            }
            var s = Place(sphere, root.transform, new Vector3(wall * 3f, 0.175f + 0.65f, 0f));
            s.name = "Sphere";
            obs.Setup(s.GetComponent<Fragment>(), supports);
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

        /// <param name="side">+1: hinge on the left wall, -1: hinge on the right wall.</param>
        static GameObject Blade(string name, int side, GameObject segment, Material hingeMat)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var blade = root.AddComponent<SwingingBlade>();
            blade.Setup(side, 0f, 3f);

            var hinge = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hinge.name = "Hinge";
            Object.DestroyImmediate(hinge.GetComponent<Collider>());
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hinge.transform.localScale = new Vector3(0.7f, 0.45f, 0.7f);
            hinge.GetComponent<MeshRenderer>().sharedMaterial = hingeMat;

            for (int i = 0; i < 5; i++)
                Place(segment, root.transform, new Vector3(side * (0.75f + i * 0.95f), 0f, 0f)).name = $"Segment_{i}";
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

        static void BladeInstance(GameObject prefab, Transform parent, float y, float phase)
        {
            float x = prefab.GetComponent<SwingingBlade>() && prefab.name.EndsWith("_L") ? -4.6f : 4.6f;
            var go = Place(prefab, parent, new Vector3(x, y, 0f));
            var so = new SerializedObject(go.GetComponent<SwingingBlade>());
            so.FindProperty("phaseDegrees").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject BlockPrefab(string name, float length, System.Action<Transform> fill)
        {
            var root = new GameObject(name);
            var block = root.AddComponent<Block>();
            var so = new SerializedObject(block);
            so.FindProperty("length").floatValue = length;
            so.ApplyModifiedPropertiesWithoutUndo();
            fill(root.transform);
            return Save(root, $"{BlockDir}/{name}.prefab");
        }

        // ================= scene =================

        static void BuildScene(GameObject[] blocks, float[] gaps, Material sky, Material spriteMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.40f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.20f, 0.32f);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.95f, 0.9f);
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            // camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.24f, 0.22f, 0.38f);
            camGo.transform.position = new Vector3(0f, 4.5f, -22f);
            var follow = camGo.AddComponent<CameraFollow>();

            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "Sky";
            Object.DestroyImmediate(bg.GetComponent<Collider>());
            bg.transform.SetParent(camGo.transform, false);
            bg.transform.localPosition = new Vector3(0f, 0f, 60f);
            bg.transform.localScale = new Vector3(32f, 50f, 1f);
            var bgr = bg.GetComponent<MeshRenderer>();
            bgr.sharedMaterial = sky;
            bgr.shadowCastingMode = ShadowCastingMode.Off;

            var tuning = ConfigAsset<GameplayTuning>(ConfigDir + "/GameplayTuning.asset");
            var layout = ConfigAsset<LevelLayout>(ConfigDir + "/Level_01.asset");
            if (layout.blocks.Count == 0) // keep an edited layout on rebuild
            {
                for (int i = 0; i < blocks.Length; i++)
                    layout.blocks.Add(new LevelLayout.Entry { block = blocks[i].GetComponent<Block>(), gapBefore = gaps[i] });
                EditorUtility.SetDirty(layout);
            }

            // balloon
            var balloon = new GameObject("Balloon");
            balloon.transform.position = Vector3.zero;
            var brb = balloon.AddComponent<Rigidbody>();
            brb.isKinematic = true;
            var bcol = balloon.AddComponent<SphereCollider>();
            bcol.isTrigger = true;
            bcol.radius = 0.55f;
            bcol.center = new Vector3(0f, 0.15f, 0f);
            var balloonComp = balloon.AddComponent<Balloon>();
            Sprite(balloon.transform, "Visual", Spr(Art + "/Gameplay/balloon.png"), spriteMat, 0.42f, new Vector3(0f, -0.1f, -0.6f), 10);
            follow.Follow(balloon.transform.position);

            // vortex
            var vortexGo = new GameObject("BlackHole");
            vortexGo.transform.position = new Vector3(0f, 3.2f, 0f);
            // visible rim == capture radius: measure the opaque radius of both sprites and fit the ring onto the disc edge
            float discR = OpaqueRadius(Art + "/Gameplay/black_hole.png");
            float ringR = OpaqueRadius(Art + "/FX/capture_ring.png");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(vortexGo.transform, false);
            var spin = Sprite(visual, "Spiral", Spr(Art + "/Gameplay/black_hole.png"), spriteMat, 1f, new Vector3(0, 0, -0.9f), 20);
            var ring = Sprite(visual, "CaptureRing", Spr(Art + "/FX/capture_ring.png"), spriteMat, discR / ringR, new Vector3(0, 0, -0.95f), 21);
            ring.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.9f);
            var vortex = vortexGo.AddComponent<VortexView>();
            var vso = new SerializedObject(vortex);
            vso.FindProperty("spinVisual").objectReferenceValue = spin;
            vso.FindProperty("visualRoot").objectReferenceValue = visual;
            vso.FindProperty("visualRadiusAtScale1").floatValue = discR;
            visual.localScale = Vector3.one * (tuning.captureRadius / discR);
            vso.ApplyModifiedPropertiesWithoutUndo();

            // level: blocks are spawned under this root at startup from the layout asset
            var levelGo = new GameObject("Level");
            var levelRoot = levelGo.AddComponent<LevelRoot>();
            var finish = new GameObject("Finish");
            var fcol = finish.AddComponent<BoxCollider>();
            fcol.isTrigger = true;
            fcol.size = new Vector3(12f, 0.5f, 4f);
            finish.AddComponent<FinishLine>();
            Sprite(finish.transform, "Ribbon", Spr(Art + "/Environment/finish_ribbon.png"), spriteMat, 2.2f, new Vector3(0, 0, -0.3f), 5);
            levelRoot.Setup(finish.transform);
            PreviewFinish(layout, finish.transform);

            // decor: clouds along the sides
            var cloud = Spr(Art + "/Environment/cloud.png");
            var decor = new GameObject("Decor").transform;
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var c = Sprite(decor, "Cloud_" + i, cloud, spriteMat, 0.9f + 0.25f * (i % 3),
                    new Vector3(side * (4.6f + 0.4f * (i % 3)), 2f + i * 6.5f, 6f), -5);
                c.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.55f);
            }

            BuildUI();

            // composition root of the scene
            var contextGo = new GameObject("SceneContext");
            var installer = contextGo.AddComponent<GameplayInstaller>();
            installer.Setup(tuning, layout, cam, follow, balloonComp, vortex, levelRoot);
            var context = contextGo.AddComponent<Zenject.SceneContext>();
            context.Installers = new Zenject.MonoInstaller[] { installer };
            AssetDatabase.SaveAssets();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = scenes;
        }

        /// <summary>Edit-time preview of the finish position; the level places it again at startup.</summary>
        static void PreviewFinish(LevelLayout layout, Transform finish)
        {
            float y = layout.startOffset;
            foreach (var e in layout.blocks) if (e.block) y += e.gapBefore + e.block.Length;
            finish.position = new Vector3(0f, y + layout.finishGap, 0f);
        }

        static T ConfigAsset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        /// <summary>Half of the widest opaque extent of a sprite PNG, in world units at scale 1 (100 px per unit).</summary>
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

        static void BuildUI()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // progress bar
            var barBg = Rect("Progress", canvasGo.transform, new Vector2(0.15f, 1f), new Vector2(0.85f, 1f));
            barBg.pivot = new Vector2(0.5f, 1f);
            barBg.sizeDelta = new Vector2(0f, 22f);
            barBg.anchoredPosition = new Vector2(0f, -70f);
            barBg.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.07f, 0.16f, 0.55f);
            var fill = Rect("Fill", barBg, Vector2.zero, new Vector2(0f, 1f));
            fill.gameObject.AddComponent<Image>().color = new Color(0.96f, 0.47f, 0.42f);

            // result panel
            var panel = Rect("ResultPanel", canvasGo.transform, Vector2.zero, Vector2.one);
            panel.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.05f, 0.14f, 0.6f);
            var text = Rect("Title", panel, new Vector2(0f, 0.55f), new Vector2(1f, 0.7f)).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = 84;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.95f, 0.85f);

            var btnRt = Rect("RetryButton", panel, new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f));
            btnRt.sizeDelta = new Vector2(480f, 150f);
            var btnImg = btnRt.gameObject.AddComponent<Image>();
            btnImg.color = new Color(0.96f, 0.47f, 0.42f);
            var btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            var label = Rect("Label", btnRt, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = "RETRY";
            label.fontSize = 64;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            panel.gameObject.SetActive(false);

            var hint = Rect("StartHint", canvasGo.transform, new Vector2(0f, 0.12f), new Vector2(1f, 0.2f)).gameObject.AddComponent<Text>();
            hint.font = font;
            hint.text = "DRAG TO MOVE THE BLACK HOLE";
            hint.fontSize = 48;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.color = new Color(1f, 0.95f, 0.85f, 0.85f);
            hint.raycastTarget = false;

            var hud = canvasGo.AddComponent<GameHud>();
            hud.Setup(panel.gameObject, text, btn, fill, hint.gameObject);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
    }
}
