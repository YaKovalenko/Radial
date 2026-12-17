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
        const string MeshDir = Root + "/Meshes";
        public const string ScenePath = Root + "/Scenes/Radial_Prototype.unity";

        [MenuItem("Radial/Build Prototype")]
        public static void Build()
        {
            foreach (var d in new[] { MatDir, MeshDir, FragDir, ObsDir, BlockDir, RenderDir, ConfigDir, Root + "/Scenes" })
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
            var mBall = Lit("M_Ball", new Color(0.96f, 0.62f, 0.55f), 0.8f);
            var mWall = Lit("M_Wall", new Color(0.20f, 0.16f, 0.27f), 0.2f);
            var mPlug = Lit("M_Plug", new Color(0.86f, 0.95f, 0.88f));
            var mSky = Unlit("M_Sky", Tex(Art + "/Environment/dusk_sky_9x16.png"));
            var spriteMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            s_spriteMat = spriteMat;
            s_square = FlatSprite("flat_square", false);
            s_circle = FlatSprite("flat_circle", true);

            // ---------- fragments (prebuilt, shared mesh + material) ----------
            var fTile = FragmentPrefab("Frag_Tile", PrimitiveType.Cube, new Vector3(0.92f, 0.92f, 0.92f), mTile, false);
            var fBeam = FragmentPrefab("Frag_Beam", PrimitiveType.Cube, new Vector3(0.98f, 0.35f, 0.7f), mBeam, false);
            var fSphere = FragmentPrefab("Frag_Sphere", PrimitiveType.Sphere, Vector3.one * 1.3f, mSphere, true);
            var fBlade = FragmentPrefab("Frag_BladeSegment", PrimitiveType.Cube, new Vector3(0.93f, 0.5f, 0.6f), mBlade, false);
            var fBall = FragmentPrefab("Frag_Ball", PrimitiveType.Sphere, Vector3.one * 0.8f, mBall, true);
            var fPlug = FragmentPrefab("Frag_Plug", PrimitiveType.Cube, new Vector3(0.83f, 0.9f, 0.6f), mPlug, false);
            var fWedge = FragmentPrefab("Frag_Wedge", PrimitiveType.Cube, new Vector3(1.4f, 1.4f, 0.6f), mTile, false);

            // ---------- obstacles ----------
            var oBridge = TileBridge(fTile);
            var oShelfL = SphereShelf("Obs_SphereShelf_L", -1, fBeam, fSphere);
            var oShelfR = SphereShelf("Obs_SphereShelf_R", +1, fBeam, fSphere);
            var oBladeL = Blade("Obs_Blade_L", +1, fBlade, mHinge);
            var oBladeR = Blade("Obs_Blade_R", -1, fBlade, mHinge);
            var oCupL = BallContainerObstacle("Obs_BallCup_L", -1.8f, fBeam, fBall);
            var oCupR = BallContainerObstacle("Obs_BallCup_R", +1.8f, fBeam, fBall);
            var oVault = BallVault(fPlug, fBall, mWall);
            var oSpinner = Spinner(fBeam, fTile);
            var oTeethL = WallTeeth("Obs_WallTeeth_L", -1, fWedge, mWall);
            var oTeethR = WallTeeth("Obs_WallTeeth_R", +1, fWedge, mWall);
            var oBracketL = Bracket("Obs_TiltBracket_L", -1, fBeam, fSphere);
            var oBracketR = Bracket("Obs_TiltBracket_R", +1, fBeam, fSphere);
            var oSlideL = SlidingTeethWall("Obs_SlidingWall_L", -1, fWedge, mWall, new[] { 2f, 7f });
            var oSlideR = SlidingTeethWall("Obs_SlidingWall_R", +1, fWedge, mWall, new[] { 4.5f, 9.5f });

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
            var bCups = BlockPrefab("Block_BallCups", 4f, root =>
            {
                Place(oCupL, root, new Vector3(0, 1f, 0)); // side by side: both inner walls reach the path
                Place(oCupR, root, new Vector3(0, 1f, 0));
            });
            var bVault = BlockPrefab("Block_BallVault", 6f, root => Place(oVault, root, new Vector3(0, 1f, 0)));
            var bSpinners = BlockPrefab("Block_Spinners", 10f, root =>
            {
                SpinnerInstance(oSpinner, root, new Vector3(0f, 2.5f, 0f), 50f, 0f);
                SpinnerInstance(oSpinner, root, new Vector3(0f, 7.5f, 0f), -50f, 90f);
            });
            // brackets on both sides at different heights, opening away from the path, the bearing lip toward it
            var bBrackets = BlockPrefab("Block_TiltBrackets", 9f, root =>
            {
                Place(oBracketL, root, new Vector3(-1.4f, 1f, 0f));
                Place(oBracketR, root, new Vector3(1.4f, 5.5f, 0f));
            });
            // walls in opposite phase: one wedge comes in while the other one is out
            var bCorridor = BlockPrefab("Block_SlidingCorridor", 12f, root =>
            {
                SlidingWallInstance(oSlideL, root, -2.4f, 0f);
                SlidingWallInstance(oSlideR, root, 2.4f, 180f);
            });
            var bTeeth = BlockPrefab("Block_WallTeeth", 10f, root =>
            {
                Place(oTeethL, root, Vector3.zero);
                Place(oTeethR, root, Vector3.zero);
            });

            // ---------- levels: own layouts on the reference mechanics ----------
            var sequence = ConfigAsset<LevelSequence>(ConfigDir + "/LevelSequence.asset");
            sequence.levels.Clear();
            sequence.levels.Add(LevelAsset("Level_01", (bBridge, 4f), (bBrackets, 4f), (bCorridor, 4f)));
            sequence.levels.Add(LevelAsset("Level_02", (bCups, 4f), (bSpinners, 3f), (bCups, 3f), (bVault, 5f)));
            sequence.levels.Add(LevelAsset("Level_03", (bBlades, 4f), (bTeeth, 3f), (bSpheres, 3f)));
            EditorUtility.SetDirty(sequence);

            // ---------- block library and generated levels ----------
            var library = ConfigAsset<BlockLibrary>(ConfigDir + "/BlockLibrary.asset");
            library.blocks.Clear();
            AddToLibrary(library, BlockCategory.Easy, bBridge, bCups, bBrackets);
            AddToLibrary(library, BlockCategory.Medium, bSpheres, bVault, bSpinners);
            AddToLibrary(library, BlockCategory.Hard, bBlades, bCorridor, bTeeth);
            EditorUtility.SetDirty(library);
            var generator = ConfigAsset<LevelGeneratorConfig>(ConfigDir + "/LevelGeneratorConfig.asset");
            generator.library = library;
            generator.templates.Clear();
            generator.templates.Add(new LevelTemplate { name = "Easy-Medium-Easy", slots = { BlockCategory.Easy, BlockCategory.Medium, BlockCategory.Easy } });
            generator.templates.Add(new LevelTemplate { name = "Medium-Hard-Easy", slots = { BlockCategory.Medium, BlockCategory.Hard, BlockCategory.Easy } });
            EditorUtility.SetDirty(generator);

            BuildScene(sequence, generator, mSky, spriteMat);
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
            // Swappy frame pacing buffers an extra frame: smoother pacing, but the hole lags behind the finger
            PlayerSettings.Android.optimizedFramePacing = false;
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
            if (path.StartsWith(ObsDir)) BakeIntact(go);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject FragmentPrefab(string name, PrimitiveType type, Vector3 scale, Material mat, bool dynamic)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.localScale = scale;
            Flatten(go, type == PrimitiveType.Sphere, mat.GetColor("_BaseColor"), 5);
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
        /// <summary>U-shaped container of beams (bottom + two walls) with three balls resting inside.</summary>
        /// <param name="centreX">Container centre; the inner bottom beam reaches into the balloon's path.</param>
        static GameObject BallContainerObstacle(string name, float centreX, GameObject beam, GameObject ball)
        {
            var root = new GameObject(name);
            var obs = root.AddComponent<BallContainer>();
            for (int i = -1; i <= 1; i++)
                Place(beam, root.transform, new Vector3(centreX + i, 0f, 0f)).name = $"Bottom_{i + 1}";
            for (int s = -1; s <= 1; s += 2)
            for (int h = 0; h < 2; h++)
            {
                var w = Place(beam, root.transform, new Vector3(centreX + s * 1.65f, 0.5f + h * 0.98f, 0f));
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.name = $"Wall_{(s < 0 ? "L" : "R")}{h}";
            }
            var balls = new Fragment[3];
            for (int i = 0; i < balls.Length; i++)
            {
                var b = Place(ball, root.transform, new Vector3(centreX + (i - 1) * 0.85f, 0.175f + 0.41f, 0f));
                b.name = $"Ball_{i}";
                balls[i] = b.GetComponent<Fragment>();
            }
            obs.Setup(balls);
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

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

            var hinge = new GameObject("Hinge");
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.localScale = Vector3.one * 0.7f;
            Flat(hinge.transform, true, hingeMat.GetColor("_BaseColor"), 6);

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

        static void BuildScene(LevelSequence sequence, LevelGeneratorConfig generator, Material sky, Material spriteMat)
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
            cam.orthographic = true; // flat front view: same silhouette for sprites and colliders at any depth
            cam.orthographicSize = 8f;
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
            bg.transform.localScale = new Vector3(10.2f, 18f, 1f);
            var bgr = bg.GetComponent<MeshRenderer>();
            bgr.sharedMaterial = sky;
            bgr.shadowCastingMode = ShadowCastingMode.Off;

            var tuning = ConfigAsset<GameplayTuning>(ConfigDir + "/GameplayTuning.asset");
            var layout = sequence.levels[0]; // edit-time preview of the finish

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

            // chips of captured pieces (pooled at startup)
            var debrisGo = new GameObject("Debris");
            debrisGo.AddComponent<MeshFilter>();
            var debrisRenderer = debrisGo.AddComponent<MeshRenderer>();
            debrisRenderer.sharedMaterial = FlatMaterial(s_square.texture);
            debrisRenderer.sortingOrder = Fragment.CapturedSortingOrder;
            var debris = debrisGo.AddComponent<DebrisSwarm>();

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

            // decor behind the finish: flat balloons and balls, no colliders
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 1.6f;
                var pos = new Vector3(x, 2.2f + (i % 2) * 1.3f, 0.5f);
                if (i % 2 == 0) Sprite(finish.transform, "DecorBalloon_" + i, Spr(Art + "/Gameplay/balloon.png"), spriteMat, 0.3f, pos, 4);
                else
                {
                    var d = new GameObject("DecorBall_" + i).transform;
                    d.SetParent(finish.transform, false);
                    d.localPosition = pos;
                    d.localScale = Vector3.one * 0.8f;
                    Flat(d, true, new Color(0.96f, 0.62f, 0.55f), 4);
                }
            }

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
            installer.Setup(tuning, sequence, generator, cam, follow, balloonComp, vortex, levelRoot, debris);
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

            var btn = MakeButton(panel, "RetryButton", "RETRY", 0.42f, new Color(0.96f, 0.47f, 0.42f), font);
            var next = MakeButton(panel, "NextButton", "NEXT", 0.30f, new Color(0.42f, 0.78f, 0.66f), font);
            panel.gameObject.SetActive(false);

            var levelLabel = Rect("LevelLabel", canvasGo.transform, new Vector2(0f, 1f), new Vector2(1f, 1f)).gameObject.AddComponent<Text>();
            var llRt = (RectTransform)levelLabel.transform;
            llRt.pivot = new Vector2(0.5f, 1f);
            llRt.sizeDelta = new Vector2(0f, 60f);
            llRt.anchoredPosition = new Vector2(0f, -100f);
            levelLabel.font = font;
            levelLabel.fontSize = 44;
            levelLabel.fontStyle = FontStyle.Bold;
            levelLabel.alignment = TextAnchor.MiddleCenter;
            levelLabel.color = new Color(1f, 0.95f, 0.85f, 0.9f);
            levelLabel.raycastTarget = false;

            var hint = Rect("StartHint", canvasGo.transform, new Vector2(0f, 0.12f), new Vector2(1f, 0.2f)).gameObject.AddComponent<Text>();
            hint.font = font;
            hint.text = "DRAG TO MOVE THE BLACK HOLE";
            hint.fontSize = 48;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.color = new Color(1f, 0.95f, 0.85f, 0.85f);
            hint.raycastTarget = false;

            var hud = canvasGo.AddComponent<GameHud>();
            hud.Setup(panel.gameObject, text, btn, next, levelLabel, fill, hint.gameObject);
        }

        static Button MakeButton(Transform parent, string name, string caption, float y, Color color, Font font)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, y), new Vector2(0.5f, y));
            rt.sizeDelta = new Vector2(480f, 150f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var label = Rect("Label", rt, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = caption;
            label.fontSize = 64;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            return button;
        }

        static LevelLayout LevelAsset(string name, params (GameObject block, float gap)[] entries)
        {
            var layout = ConfigAsset<LevelLayout>($"{ConfigDir}/{name}.asset");
            layout.blocks.Clear();
            foreach (var (block, gap) in entries)
                layout.blocks.Add(new LevelLayout.Entry { block = block.GetComponent<Block>(), gapBefore = gap });
            EditorUtility.SetDirty(layout);
            return layout;
        }

        // ================= flat 2D views =================

        static Material s_spriteMat;
        static Sprite s_square, s_circle;

        /// <summary>
        /// White 1x1-unit sprite (full rect, pivot in the centre) with a slightly darker rim, tinted per object.
        /// Its edge is exactly the edge of a unit box / unit-diameter sphere collider, so the silhouette tells the player
        /// precisely where the collider is.
        /// </summary>
        static Sprite FlatSprite(string name, bool circle)
        {
            const int n = 128;
            string dir = Art + "/Flat";
            string path = $"{dir}/{name}.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(dir);
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                float c = (n - 1) * 0.5f, r = n * 0.5f, rim = 7f;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float inside; // distance to the edge, px
                    if (circle) inside = r - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    else inside = Mathf.Min(Mathf.Min(x, y), Mathf.Min(n - 1 - x, n - 1 - y)) + 0.5f;
                    float a = Mathf.Clamp01(inside + 0.5f);
                    float shade = inside < rim ? 0.8f : 1f;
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

        static void AddToLibrary(BlockLibrary library, BlockCategory category, params GameObject[] blocks)
        {
            foreach (var b in blocks)
                library.blocks.Add(new BlockLibrary.Entry { block = b.GetComponent<Block>(), category = category, gapBefore = 4f });
        }

        /// <summary>
        /// Whole-model view of an obstacle: for every set of fragments that move together (same parent, no own
        /// rigidbody) their sprite quads are merged into one mesh asset in the parent's space, drawn by one renderer.
        /// The mesh is an asset, so all instances of the prefab share it. At runtime <see cref="IntactView"/> shows it
        /// until the first capture in the group and then switches to the separate fragment views.
        /// </summary>
        static void BakeIntact(GameObject root)
        {
            var groups = new System.Collections.Generic.Dictionary<Transform, System.Collections.Generic.List<Fragment>>();
            var order = new System.Collections.Generic.List<Transform>();
            foreach (var f in root.GetComponentsInChildren<Fragment>(true))
            {
                if (f.GetComponent<Rigidbody>()) continue; // free bodies (spheres, balls) move on their own: keep their own view
                var p = f.transform.parent;
                if (!groups.TryGetValue(p, out var list)) { groups[p] = list = new System.Collections.Generic.List<Fragment>(); order.Add(p); }
                list.Add(f);
            }
            for (int g = 0; g < order.Count; g++)
            {
                var parent = order[g];
                var frags = groups[parent];
                Texture tex = null;
                bool mixed = false;
                foreach (var f in frags)
                {
                    var t = f.GetComponentInChildren<SpriteRenderer>(true).sprite.texture;
                    if (tex && t != tex) mixed = true;
                    tex = t;
                }
                if (mixed || frags.Count < 2) continue;

                var verts = new System.Collections.Generic.List<Vector3>();
                var uvs = new System.Collections.Generic.List<Vector2>();
                var colors = new System.Collections.Generic.List<Color>();
                var tris = new System.Collections.Generic.List<int>();
                var toParent = parent.worldToLocalMatrix;
                int order0 = 5;
                foreach (var f in frags)
                {
                    var sr = f.GetComponentInChildren<SpriteRenderer>(true);
                    order0 = sr.sortingOrder;
                    var m = toParent * sr.transform.localToWorldMatrix;
                    int baseIndex = verts.Count;
                    var sv = sr.sprite.vertices;
                    var su = sr.sprite.uv;
                    for (int i = 0; i < sv.Length; i++)
                    {
                        verts.Add(m.MultiplyPoint3x4(sv[i]));
                        uvs.Add(su[i]);
                        colors.Add(sr.color);
                    }
                    foreach (var t in sr.sprite.triangles) tris.Add(baseIndex + t);
                }

                string meshPath = $"{MeshDir}/{root.name}_{g}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, meshPath); }
                mesh.Clear();
                mesh.name = $"{root.name}_{g}";
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colors);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);

                var view = new GameObject("IntactView");
                view.transform.SetParent(parent, false);
                view.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = view.AddComponent<MeshRenderer>();
                mr.sharedMaterial = FlatMaterial(tex);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingOrder = order0;
                view.AddComponent<IntactView>().Setup(frags.ToArray());
            }
        }

        static Material FlatMaterial(Texture tex)
        {
            var m = MatAsset("M_Flat_" + tex.name, s_spriteMat.shader.name);
            m.mainTexture = tex;
            m.enableInstancing = true;
            return m;
        }

        /// <summary>Front sprite of unit size under the given transform (follows it, scales with it).</summary>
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

        /// <summary>Replace a primitive's lit mesh by a flat sprite; the 3D collider stays and decides collisions.</summary>
        static void Flatten(GameObject go, bool circle, Color color, int order)
        {
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            Flat(go.transform, circle, color, order);
        }

        /// <summary>
        /// Open bracket beside the path: tilting frame (floor, back wall, top arm, inner lip) + a physical sphere on the floor.
        /// The pivot is the inner bottom corner, the floor runs outward from it.
        /// </summary>
        /// <param name="side">-1: left of the path, +1: right.</param>
        static GameObject Bracket(string name, int side, GameObject beam, GameObject sphere)
        {
            var root = new GameObject(name);
            var obs = root.AddComponent<TiltingBracket>();
            var frameGo = new GameObject("Frame");
            frameGo.transform.SetParent(root.transform, false);
            var rb = frameGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var f = frameGo.transform;
            for (int i = 0; i < 2; i++)
                Place(beam, f, new Vector3(side * (0.5f + i), 0f, 0f)).name = $"Floor_{i}";
            // the bearing segment between the sphere and the path
            var lip = Place(beam, f, new Vector3(-side * 0.175f, 0.66f, 0f));
            lip.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            lip.name = "Lip";
            for (int h = 0; h < 2; h++)
            {
                var back = Place(beam, f, new Vector3(side * 2.175f, 0.66f + h * 0.98f, 0f));
                back.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                back.name = $"Back_{h}";
            }
            Place(beam, f, new Vector3(side * 1.5f, 2.3f, 0f)).name = "Top";
            var rest = new Vector3(side * 0.66f, 0.175f + 0.66f, 0f);
            var s = Place(sphere, root.transform, rest);
            s.name = "Sphere";
            obs.Setup(rb, s.GetComponent<Fragment>(), rest, side);
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

        /// <summary>Wall whose inner face is at the root; diamond wedges sit on the face and reach toward the path.</summary>
        static GameObject SlidingTeethWall(string name, int side, GameObject wedge, Material wallMat, float[] ys)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            root.AddComponent<SlidingWall>().Setup(side, 1.7f, 3.2f, 0f);
            Wall(root.transform, "Wall", new Vector3(side * 1.75f, 6f, 0.3f), new Vector3(3.5f, 12f, 1f), wallMat);
            for (int i = 0; i < ys.Length; i++)
            {
                var t = Place(wedge, root.transform, new Vector3(0f, ys[i], 0f));
                t.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                t.name = $"Wedge_{i}";
            }
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

        static void SlidingWallInstance(GameObject prefab, Transform parent, float x, float phase)
        {
            var go = Place(prefab, parent, new Vector3(x, 0f, 0f));
            var so = new SerializedObject(go.GetComponent<SlidingWall>());
            so.FindProperty("phaseDegrees").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Wall(Transform parent, string name, Vector3 centre, Vector3 size, Material mat)
        {
            // indestructible scenery: a plain collider, not a Fragment, so it never harms the balloon or gets captured
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name;
            w.transform.SetParent(parent, false);
            w.transform.localPosition = centre;
            w.transform.localScale = size;
            Flatten(w, false, mat.GetColor("_BaseColor"), 3);
            return w;
        }

        /// <summary>Wide container across the corridor: balls rest on a floor sloping to a central opening closed by two plugs.</summary>
        static GameObject BallVault(GameObject plug, GameObject ball, Material wallMat)
        {
            var root = new GameObject("Obs_BallVault");
            var obs = root.AddComponent<BallContainer>();
            const float gap = 0.85f; // half-width of the central opening
            for (int s = -1; s <= 1; s += 2)
            {
                // floor from the side wall to the opening, sloping 8° down toward the centre
                var floor = Wall(root.transform, s < 0 ? "Floor_L" : "Floor_R", new Vector3(s * (gap + 1.85f), 0.25f, 0f), new Vector3(3.7f, 0.4f, 1f), wallMat);
                floor.transform.localRotation = Quaternion.Euler(0f, 0f, s * 8f);
                Wall(root.transform, s < 0 ? "Side_L" : "Side_R", new Vector3(s * 4.55f, 2.2f, 0f), new Vector3(0.5f, 4f, 1f), wallMat);
                Wall(root.transform, s < 0 ? "Lip_L" : "Lip_R", new Vector3(s * 3.75f, 4.0f, 0f), new Vector3(1.6f, 0.4f, 1f), wallMat);
            }
            for (int s = -1; s <= 1; s += 2)
                Place(plug, root.transform, new Vector3(s * 0.425f, 0.1f, 0f)).name = s < 0 ? "Plug_L" : "Plug_R";
            var balls = new Fragment[6];
            for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (gap + 0.45f + i * 0.85f);
                float floorTop = 0.45f + Mathf.Tan(8f * Mathf.Deg2Rad) * (Mathf.Abs(x) - gap - 1.85f);
                var b = Place(ball, root.transform, new Vector3(x, floorTop + 0.42f, 0f));
                b.name = $"Ball_{(s < 0 ? "L" : "R")}{i}";
                balls[i * 2 + (s < 0 ? 0 : 1)] = b.GetComponent<Fragment>();
            }
            obs.Setup(balls);
            return Save(root, $"{ObsDir}/Obs_BallVault.prefab");
        }

        /// <summary>Bracket-shaped figure of fragments turning around its centre.</summary>
        static GameObject Spinner(GameObject beam, GameObject tile)
        {
            var root = new GameObject("Obs_Spinner");
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            root.AddComponent<RotatingCluster>();
            for (int i = -1; i <= 1; i++)
            {
                var spine = Place(beam, root.transform, new Vector3(-0.9f, i * 0.98f, 0f));
                spine.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                spine.name = $"Spine_{i + 1}";
            }
            Place(beam, root.transform, new Vector3(0.05f, 1.3f, 0f)).name = "Arm_Top";
            Place(beam, root.transform, new Vector3(0.05f, -1.3f, 0f)).name = "Arm_Bottom";
            Place(beam, root.transform, new Vector3(1.0f, 1.3f, 0f)).name = "Arm_TopTip";
            var core = Place(tile, root.transform, new Vector3(0.3f, -0.1f, 0f));
            core.transform.localScale = Vector3.one * 0.7f;
            core.name = "Core";
            return Save(root, $"{ObsDir}/Obs_Spinner.prefab");
        }

        static void SpinnerInstance(GameObject prefab, Transform parent, Vector3 pos, float speed, float phase)
        {
            var go = Place(prefab, parent, pos);
            var so = new SerializedObject(go.GetComponent<RotatingCluster>());
            so.FindProperty("angularSpeed").floatValue = speed;
            so.FindProperty("phaseDegrees").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Dark side wall with diamond teeth whose tips reach into the balloon's path.</summary>
        /// <param name="side">-1: left wall, +1: right wall (teeth are staggered between the sides).</param>
        static GameObject WallTeeth(string name, int side, GameObject wedge, Material wallMat)
        {
            var root = new GameObject(name);
            root.AddComponent<Obstacle>();
            const float face = 1.35f;
            Wall(root.transform, "Wall", new Vector3(side * (face + 1.75f), 5f, 0.3f), new Vector3(3.5f, 10f, 1f), wallMat);
            float[] ys = side < 0 ? new[] { 1.5f, 4.5f, 7.5f } : new[] { 3f, 6f, 9f };
            for (int i = 0; i < ys.Length; i++)
            {
                var t = Place(wedge, root.transform, new Vector3(side * face, ys[i], 0f));
                t.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                t.name = $"Tooth_{i}";
            }
            return Save(root, $"{ObsDir}/{name}.prefab");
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
