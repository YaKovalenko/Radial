using System.IO;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Destruction;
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
        static GameObject BallBracketObstacle(string name, int side, GameObject ball, Material wallMat)
        {
            var root = new GameObject(name);
            var obs = root.AddComponent<BallBracket>();
            const float inner = 1.7f, outer = 4.6f, slope = 10f;
            float len = outer - inner, mid = side * (inner + outer) * 0.5f;
            var floor = Wall(root.transform, "Floor", new Vector3(mid, 0f, 0f), new Vector3(len + 0.2f, 0.3f, 1f), wallMat);
            floor.transform.localRotation = Quaternion.Euler(0f, 0f, side * slope);
            Wall(root.transform, "Back", new Vector3(side * (outer + 0.15f), 1.2f, 0f), new Vector3(0.3f, 2.7f, 1f), wallMat);
            Wall(root.transform, "Top", new Vector3(side * (outer - 0.9f), 2.45f, 0f), new Vector3(2.1f, 0.3f, 1f), wallMat);
            float tan = Mathf.Tan(slope * Mathf.Deg2Rad);
            var balls = new Piece[3];
            for (int i = 0; i < balls.Length; i++)
            {
                float x = outer - 0.6f - (balls.Length - 1 - i) * 0.85f;
                float floorTop = 0.15f + tan * (x - (inner + outer) * 0.5f);
                var b = Place(ball, root.transform, new Vector3(side * x, floorTop + 0.43f, 0f));
                b.name = $"Ball_{i}";
                balls[i] = b.GetComponent<Piece>();
            }
            obs.Setup(balls, side);
            KeepTuning(obs, $"{ObsDir}/{name}.prefab", "_activationDistance", "_releaseInterval", "_pushDirection", "_pushAcceleration", "_maxPushSpeed");
            return Save(root, $"{ObsDir}/{name}.prefab");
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
            var balls = new Piece[3];
            for (int i = 0; i < balls.Length; i++)
            {
                var b = Place(ball, root.transform, new Vector3(centreX + (i - 1) * 0.85f, 0.175f + 0.41f, 0f));
                b.name = $"Ball_{i}";
                balls[i] = b.GetComponent<Piece>();
            }
            obs.Setup(balls);
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

        static GameObject SphereShelf(string name, int wall, GameObject beam, GameObject sphere)
        {
            var root = new GameObject(name);
            var obs = root.AddComponent<SphereOnSupports>();
            var supports = new System.Collections.Generic.List<Fragment>();
            for (int i = 0; i < 5; i++)
            {
                var b = Place(beam, root.transform, new Vector3(wall * (4f - i), 0f, 0f));
                b.name = $"Support_{i}";
                supports.AddRange(b.GetComponentsInChildren<Fragment>());
            }
            var s = Place(sphere, root.transform, new Vector3(wall * 3f, 0.175f + 0.65f, 0f));
            s.name = "Sphere";
            obs.Setup(s.GetComponent<Piece>(), supports.ToArray());
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

        static GameObject Blade(string name, int side, GameObject segment, Material hingeMat)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var blade = root.AddComponent<SwingingBlade>();
            blade.Setup(side, 0f, 3f);
            blade.SetBody(rb);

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
            so.FindProperty("_phaseDegrees").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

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
            obs.Setup(rb, s.GetComponent<Piece>(), rest, side);
            return Save(root, $"{ObsDir}/{name}.prefab");
        }

        static GameObject SlidingTeethWall(string name, int side, GameObject wedge, Material wallMat, float[] ys)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var wall = root.AddComponent<SlidingWall>();
            wall.Setup(side, 1.7f, 3.2f, 0f);
            wall.SetBody(rb);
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
            so.FindProperty("_phaseDegrees").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Wall(Transform parent, string name, Vector3 centre, Vector3 size, Material mat)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name;
            w.transform.SetParent(parent, false);
            w.transform.localPosition = centre;
            w.transform.localScale = size;
            Flatten(w, false, mat.GetColor("_BaseColor"), RenderOrder.Walls);
            return w;
        }

        static GameObject BallVault(GameObject plug, GameObject ball, Material wallMat)
        {
            var root = new GameObject("Obs_BallVault");
            var obs = root.AddComponent<BallContainer>();
            const float gap = 0.85f;
            for (int s = -1; s <= 1; s += 2)
            {
                var floor = Wall(root.transform, s < 0 ? "Floor_L" : "Floor_R", new Vector3(s * (gap + 1.85f), 0.25f, 0f), new Vector3(3.7f, 0.4f, 1f), wallMat);
                floor.transform.localRotation = Quaternion.Euler(0f, 0f, s * 8f);
                Wall(root.transform, s < 0 ? "Side_L" : "Side_R", new Vector3(s * 4.55f, 2.2f, 0f), new Vector3(0.5f, 4f, 1f), wallMat);
                Wall(root.transform, s < 0 ? "Lip_L" : "Lip_R", new Vector3(s * 3.75f, 4.0f, 0f), new Vector3(1.6f, 0.4f, 1f), wallMat);
            }
            for (int s = -1; s <= 1; s += 2)
                Place(plug, root.transform, new Vector3(s * 0.425f, 0.1f, 0f)).name = s < 0 ? "Plug_L" : "Plug_R";
            var balls = new Piece[6];
            for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (gap + 0.45f + i * 0.85f);
                float floorTop = 0.45f + Mathf.Tan(8f * Mathf.Deg2Rad) * (Mathf.Abs(x) - gap - 1.85f);
                var b = Place(ball, root.transform, new Vector3(x, floorTop + 0.42f, 0f));
                b.name = $"Ball_{(s < 0 ? "L" : "R")}{i}";
                balls[i * 2 + (s < 0 ? 0 : 1)] = b.GetComponent<Piece>();
            }
            obs.Setup(balls);
            return Save(root, $"{ObsDir}/Obs_BallVault.prefab");
        }

        static GameObject Spinner(GameObject beam, GameObject tile)
        {
            var root = new GameObject("Obs_Spinner");
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            root.AddComponent<RotatingCluster>().SetBody(rb);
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
            so.FindProperty("_angularSpeed").floatValue = speed;
            so.FindProperty("_phaseDegrees").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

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
    }
}
