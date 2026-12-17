using System.IO;
using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Obstacles;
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
        const string Root = "Assets/Radial";
        const string Art = "Assets/Radial/Assets";
        const string MatDir = Root + "/Materials";
        const string FragDir = Root + "/Prefabs/Fragments";
        const string ObsDir = Root + "/Prefabs/Obstacles";
        const string BlockDir = Root + "/Prefabs/Blocks";
        const string RenderDir = Root + "/Rendering";
        const string ConfigDir = Root + "/Config";
        const string MeshDir = Root + "/Meshes";
        public const string ScenePath = Root + "/Scenes/Radial_Prototype.unity";
        public const string BootstrapScenePath = Root + "/Scenes/Bootstrap.unity";

        [MenuItem("Radial/Build Prototype")]
        public static void Build()
        {
            foreach (var d in new[] { MatDir, MeshDir, FragDir, ObsDir, BlockDir, RenderDir, ConfigDir, Root + "/Scenes" })
                Directory.CreateDirectory(d);
            AssetDatabase.Refresh();

            SetupRendering();
            SetupPlayer();
            ImportSprites();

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
            s_cell = FlatSprite("flat_cell", false, false);

            var cut = ConfigAsset<FragmentationSettings>(ConfigDir + "/FragmentationSettings.asset");
            float cs = cut.boxCellSize;
            int N(float len) => Mathf.Max(1, Mathf.RoundToInt(len / cs));
            var fTile = BoxPiecePrefab("Frag_Tile", new Vector3(0.92f, 0.92f, 0.92f), mTile, cut.tileGrid, cut.tileGrid);
            var fBeam = BoxPiecePrefab("Frag_Beam", new Vector3(0.98f, 0.35f, 0.7f), mBeam, N(0.98f), N(0.35f));
            var fSphere = RoundPiecePrefab("Frag_Sphere", 1.3f, 1.3f, mSphere, cut.sphereGrid, cut.minEdgeCellArea);
            var fBlade = BoxPiecePrefab("Frag_BladeSegment", new Vector3(0.93f, 0.5f, 0.6f), mBlade, N(0.93f), N(0.5f));
            var fBall = RoundPiecePrefab("Frag_Ball", 0.8f, 0.8f, mBall, cut.ballGrid, cut.minEdgeCellArea);
            var fPlug = BoxPiecePrefab("Frag_Plug", new Vector3(0.83f, 0.9f, 0.6f), mPlug, N(0.83f), N(0.9f));
            var fWedge = BoxPiecePrefab("Frag_Wedge", new Vector3(1.4f, 1.4f, 0.6f), mTile, N(1.4f), N(1.4f));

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
            var oBallBrL = BallBracketObstacle("Obs_BallBracket_L", -1, fBall, mWall);
            var oBallBrR = BallBracketObstacle("Obs_BallBracket_R", +1, fBall, mWall);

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
                Place(oCupL, root, new Vector3(0, 1f, 0));
                Place(oCupR, root, new Vector3(0, 1f, 0));
            });
            var bVault = BlockPrefab("Block_BallVault", 6f, root => Place(oVault, root, new Vector3(0, 1f, 0)));
            var bSpinners = BlockPrefab("Block_Spinners", 10f, root =>
            {
                SpinnerInstance(oSpinner, root, new Vector3(0f, 2.5f, 0f), 50f, 0f);
                SpinnerInstance(oSpinner, root, new Vector3(0f, 7.5f, 0f), -50f, 90f);
            });
            var bBrackets = BlockPrefab("Block_TiltBrackets", 9f, root =>
            {
                Place(oBracketL, root, new Vector3(-1.4f, 1f, 0f));
                Place(oBracketR, root, new Vector3(1.4f, 5.5f, 0f));
            });
            var bCorridor = BlockPrefab("Block_SlidingCorridor", 12f, root =>
            {
                SlidingWallInstance(oSlideL, root, -2.4f, 0f);
                SlidingWallInstance(oSlideR, root, 2.4f, 180f);
            });
            var bBallBrackets = BlockPrefab("Block_BallBrackets", 8f, root =>
            {
                Place(oBallBrL, root, new Vector3(0f, 1f, 0f));
                Place(oBallBrR, root, new Vector3(0f, 4.5f, 0f));
            });
            var bTeeth = BlockPrefab("Block_WallTeeth", 10f, root =>
            {
                Place(oTeethL, root, Vector3.zero);
                Place(oTeethR, root, Vector3.zero);
            });

            var sequence = ConfigAsset<LevelSequence>(ConfigDir + "/LevelSequence.asset");
            if (sequence.levels.Count == 0)
            {
                sequence.levels.Add(LevelAsset("Level_01", (bBridge, 4f), (bBrackets, 4f), (bCorridor, 4f)));
                sequence.levels.Add(LevelAsset("Level_02", (bCups, 4f), (bSpinners, 3f), (bBallBrackets, 3f), (bVault, 5f)));
                sequence.levels.Add(LevelAsset("Level_03", (bBlades, 4f), (bTeeth, 3f), (bSpheres, 3f)));
            }
            EditorUtility.SetDirty(sequence);

            var library = ConfigAsset<BlockLibrary>(ConfigDir + "/BlockLibrary.asset");
            if (library.blocks.Count == 0)
            {
                AddToLibrary(library, BlockCategory.Easy, bBridge, bCups, bBrackets);
                AddToLibrary(library, BlockCategory.Medium, bSpheres, bVault, bSpinners, bBallBrackets);
                AddToLibrary(library, BlockCategory.Hard, bBlades, bCorridor, bTeeth);
            }
            EditorUtility.SetDirty(library);
            var generator = ConfigAsset<LevelGeneratorConfig>(ConfigDir + "/LevelGeneratorConfig.asset");
            if (!generator.library) generator.library = library;
            if (generator.templates.Count == 0)
            {
                generator.templates.Add(new LevelTemplate { name = "Easy-Medium-Easy", slots = { BlockCategory.Easy, BlockCategory.Medium, BlockCategory.Easy } });
                generator.templates.Add(new LevelTemplate { name = "Medium-Hard-Easy", slots = { BlockCategory.Medium, BlockCategory.Hard, BlockCategory.Easy } });
            }
            EditorUtility.SetDirty(generator);

            BuildScene(sequence, generator, mSky, spriteMat);
            AssetDatabase.SaveAssets();
            Debug.Log("[Radial] Prototype built: " + ScenePath);
        }

        static GameObject Save(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 localPos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = localPos;
            return go;
        }

        static GameObject BlockPrefab(string name, float length, System.Action<Transform> fill)
        {
            var root = new GameObject(name);
            var block = root.AddComponent<Block>();
            var so = new SerializedObject(block);
            so.FindProperty("_length").floatValue = length;
            so.ApplyModifiedPropertiesWithoutUndo();
            fill(root.transform);
            FinalizeBlock(block);
            return Save(root, $"{BlockDir}/{name}.prefab");
        }

        static void FinalizeBlock(Block block)
        {
            block.Setup(block.GetComponentsInChildren<Piece>(true), block.GetComponentsInChildren<Obstacle>(true));
            foreach (var cell in block.GetComponentsInChildren<Fragment>(true))
            {
                var so = new SerializedObject(cell);
                so.FindProperty("_canMove").boolValue = cell.GetComponentInParent<Rigidbody>() != null;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Wire(Object target, params (string field, Object value)[] links)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in links) so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void KeepTuning<T>(T fresh, string prefabPath, params string[] fields) where T : Component
        {
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var oldComponent = old ? old.GetComponent<T>() : null;
            if (!oldComponent) return;
            var from = new SerializedObject(oldComponent);
            var to = new SerializedObject(fresh);
            foreach (var f in fields)
            {
                var property = from.FindProperty(f);
                if (property != null) to.CopyFromSerializedProperty(property);
            }
            to.ApplyModifiedPropertiesWithoutUndo();
        }

        static T ConfigAsset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static LevelLayout LevelAsset(string name, params (GameObject block, float gap)[] entries)
        {
            var layout = ConfigAsset<LevelLayout>($"{ConfigDir}/{name}.asset");
            if (layout.blocks.Count > 0) return layout;
            foreach (var (block, gap) in entries)
                layout.blocks.Add(new LevelLayout.Entry { block = block.GetComponent<Block>(), gapBefore = gap });
            EditorUtility.SetDirty(layout);
            return layout;
        }

        static void AddToLibrary(BlockLibrary library, BlockCategory category, params GameObject[] blocks)
        {
            foreach (var b in blocks)
                library.blocks.Add(new BlockLibrary.Entry { block = b.GetComponent<Block>(), category = category, gapBefore = 4f });
        }
    }
}
