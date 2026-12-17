using System.IO;
using Radial.Radial.Scripts.Balloon;
using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Diagnostics;
using Radial.Radial.Scripts.Infrastructure;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.UI;
using Radial.Radial.Scripts.UI.InGame;
using Radial.Radial.Scripts.UI.Lose;
using Radial.Radial.Scripts.UI.Main;
using Radial.Radial.Scripts.UI.Win;
using Radial.Radial.Scripts.StaticData;
using Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem;
using Radial.Radial.Scripts.Infrastructure.Services.Updater;
using Radial.Radial.Scripts.Vortex;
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

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.orthographic = true;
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
            var layout = sequence.levels[0];

            var balloon = new GameObject("Balloon");
            balloon.transform.position = Vector3.zero;
            var brb = balloon.AddComponent<Rigidbody>();
            brb.isKinematic = true;
            brb.interpolation = RigidbodyInterpolation.Interpolate;
            var bcol = balloon.AddComponent<SphereCollider>();
            bcol.isTrigger = true;
            bcol.radius = 0.55f;
            bcol.center = new Vector3(0f, 0.15f, 0f);
            var balloonComp = balloon.AddComponent<Balloon>();
            Wire(balloonComp, ("_body", brb));
            var sensor = balloon.AddComponent<BalloonSensor>();
            Wire(sensor, ("_balloon", balloonComp));
            Sprite(balloon.transform, "Visual", Spr(Art + "/Gameplay/balloon.png"), spriteMat, 0.42f, new Vector3(0f, -0.1f, -0.6f), 10);
            follow.Follow(balloon.transform.position);

            var vortexGo = new GameObject("BlackHole");
            vortexGo.transform.position = new Vector3(0f, 3.2f, 0f);
            float discR = OpaqueRadius(Art + "/Gameplay/black_hole.png");
            float ringR = OpaqueRadius(Art + "/FX/capture_ring.png");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(vortexGo.transform, false);
            var spin = Sprite(visual, "Spiral", Spr(Art + "/Gameplay/black_hole.png"), spriteMat, 1f, new Vector3(0, 0, RenderDepth.Hole), RenderOrder.Hole);
            var ring = Sprite(visual, "CaptureRing", Spr(Art + "/FX/capture_ring.png"), spriteMat, discR / ringR, new Vector3(0, 0, RenderDepth.HoleRim), RenderOrder.HoleRim);
            ring.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.9f);
            var vortex = vortexGo.AddComponent<VortexView>();
            vortex.Setup(visual, discR);
            spin.gameObject.AddComponent<VortexSpin>();
            visual.localScale = Vector3.one * (tuning.captureRadius / discR);

            var levelGo = new GameObject("Level");
            var levelRoot = levelGo.AddComponent<LevelRoot>();
            var finish = new GameObject("Finish");
            var fcol = finish.AddComponent<BoxCollider>();
            fcol.isTrigger = true;
            fcol.size = new Vector3(12f, 0.5f, 4f);
            var finishLine = finish.AddComponent<FinishLine>();
            Wire(finishLine, ("_trigger", fcol));
            Sprite(finish.transform, "Ribbon", Spr(Art + "/Environment/finish_ribbon.png"), spriteMat, 2.2f, new Vector3(0, 0, -0.3f), 5);
            levelRoot.Setup(finish.transform);
            PreviewFinish(layout, finish.transform);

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

            var contextGo = new GameObject("SceneContext");
            var installer = contextGo.AddComponent<GameplayInstaller>();
            var perf = new GameObject("PerfOverlay").AddComponent<PerfOverlay>();
            Wire(installer, ("_gameplayCamera", cam),
                ("_cameraFollow", follow), ("_balloon", balloonComp), ("_balloonSensor", sensor), ("_finishLine", finishLine),
                ("_vortexView", vortex), ("_levelRoot", levelRoot), ("_perfOverlay", perf));
            var context = contextGo.AddComponent<Zenject.SceneContext>();
            context.Installers = new Zenject.MonoInstaller[] { installer };
            AssetDatabase.SaveAssets();

            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildProjectContext(StaticDataAsset(tuning, sequence, generator));
            BuildBootstrapScene();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true),
            };
            EditorSceneManager.OpenScene(ScenePath);
        }

        static void PreviewFinish(LevelLayout layout, Transform finish)
        {
            float y = layout.startOffset;
            foreach (var e in layout.blocks) if (e.block) y += e.gapBefore + e.block.Length;
            finish.position = new Vector3(0f, y + layout.finishGap, 0f);
        }

        static StaticDataStorage StaticDataAsset(params StaticDataObject[] configs)
        {
            var settings = ConfigAsset<GameSettingsHolder>(ConfigDir + "/GameSettings.asset");
            var storage = ConfigAsset<StaticDataStorage>(ConfigDir + "/StaticData.asset");
            var datas = new System.Collections.Generic.List<StaticDataObject>(configs) { settings };
            storage.Setup(datas);
            EditorUtility.SetDirty(storage);
            AssetDatabase.SaveAssets();
            return storage;
        }

        static void BuildProjectContext(StaticDataStorage staticData)
        {
            Directory.CreateDirectory(Root + "/Resources");
            var root = new GameObject("ProjectContext");
            var juggler = root.AddComponent<Juggler>();
            root.AddComponent<AutoSaveHandler>();
            var installer = root.AddComponent<ServicesInstaller>();
            Wire(installer, ("_staticData", staticData), ("_juggler", juggler));
            root.AddComponent<Zenject.ProjectContext>().Installers = new Zenject.MonoInstaller[] { installer };
            PrefabUtility.SaveAsPrefabAsset(root, Root + "/Resources/ProjectContext.prefab");
            Object.DestroyImmediate(root);
        }

        static void BuildBootstrapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var contextGo = new GameObject("SceneContext");
            contextGo.AddComponent<Zenject.SceneContext>();
            new GameObject("GameBootstrapper").AddComponent<GameBootstrapper>();
            EditorSceneManager.SaveScene(scene, BootstrapScenePath);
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

            var inGame = Screen<InGameScreen>("InGameScreen", canvasGo.transform);
            var barBg = Rect("Progress", inGame.transform, new Vector2(0.15f, 1f), new Vector2(0.85f, 1f));
            barBg.pivot = new Vector2(0.5f, 1f);
            barBg.sizeDelta = new Vector2(0f, 22f);
            barBg.anchoredPosition = new Vector2(0f, -70f);
            var barImage = barBg.gameObject.AddComponent<Image>();
            barImage.color = new Color(0.1f, 0.07f, 0.16f, 0.55f);
            barImage.raycastTarget = false;
            var fill = Rect("Fill", barBg, Vector2.zero, new Vector2(0f, 1f));
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(0.96f, 0.47f, 0.42f);
            fillImage.raycastTarget = false;
            barBg.gameObject.AddComponent<ProgressBar>().Setup(fill);

            var win = Screen<WinScreen>("WinScreen", canvasGo.transform);
            ResultPanel(win.transform, "LEVEL COMPLETE", font);
            win.Setup(MakeButton(win.transform, "NextButton", "NEXT", 0.36f, new Color(0.42f, 0.78f, 0.66f), font));

            var lose = Screen<LoseScreen>("LoseScreen", canvasGo.transform);
            ResultPanel(lose.transform, "BALLOON POPPED", font);
            lose.Setup(MakeButton(lose.transform, "RetryButton", "RETRY", 0.36f, new Color(0.96f, 0.47f, 0.42f), font));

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
            levelLabel.gameObject.AddComponent<LevelNumberIndicator>().Setup(levelLabel);

            var main = Screen<MainScreen>("MainScreen", canvasGo.transform);
            var hint = Rect("StartHint", main.transform, new Vector2(0f, 0.12f), new Vector2(1f, 0.2f)).gameObject.AddComponent<Text>();
            hint.font = font;
            hint.text = "DRAG TO MOVE THE BLACK HOLE";
            hint.fontSize = 48;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.color = new Color(1f, 0.95f, 0.85f, 0.85f);
            hint.raycastTarget = false;
        }

        static T Screen<T>(string name, Transform parent) where T : ScreenBase
        {
            var rect = Rect(name, parent, Vector2.zero, Vector2.one);
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var screen = rect.gameObject.AddComponent<T>();
            screen.SetCanvasGroup(group);
            return screen;
        }

        static void ResultPanel(Transform screen, string title, Font font)
        {
            screen.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.05f, 0.14f, 0.6f);
            var text = Rect("Title", screen, new Vector2(0f, 0.55f), new Vector2(1f, 0.7f)).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = title;
            text.fontSize = 84;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.95f, 0.85f);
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
