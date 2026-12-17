using System.IO;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Destruction;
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
        static GameObject BoxPiecePrefab(string name, Vector3 size, Material mat, int nx, int ny)
        {
            var root = new GameObject(name);
            var cells = new Fragment[nx * ny];
            var color = mat.GetColor("_BaseColor");
            for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = $"Cell_{ix}_{iy}";
                c.transform.SetParent(root.transform, false);
                c.transform.localPosition = new Vector3(((ix + 0.5f) / nx - 0.5f) * size.x, ((iy + 0.5f) / ny - 0.5f) * size.y, 0f);
                c.transform.localScale = new Vector3(size.x / nx, size.y / ny, size.z);
                Object.DestroyImmediate(c.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(c.GetComponent<MeshFilter>());
                CellSprite(c.transform, Vector2.one, color);
                cells[iy * nx + ix] = c.AddComponent<Fragment>();
            }
            return FinishPiece(root, false, size, color, cells, $"{FragDir}/{name}.prefab");
        }

        static GameObject RoundPiecePrefab(string name, float diameter, float depth, Material mat, int grid, float minArea)
        {
            var root = new GameObject(name);
            var color = mat.GetColor("_BaseColor");
            var slick = SlickMaterial();
            var cells = new System.Collections.Generic.List<Fragment>();
            float r = diameter * 0.5f, step = diameter / grid;
            for (int iy = 0; iy < grid; iy++)
            for (int ix = 0; ix < grid; ix++)
            {
                float x0 = -r + ix * step, y0 = -r + iy * step;
                var poly = ClipSquareToDisc(x0, y0, step, r);
                if (poly.Count < 3) continue;
                float area = PolygonArea(poly);
                if (area < minArea * step * step) continue;
                Vector2 min = poly[0], max = poly[0];
                foreach (var p in poly) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                Vector2 centre = (min + max) * 0.5f, extent = max - min;

                var c = new GameObject($"Cell_{ix}_{iy}");
                c.transform.SetParent(root.transform, false);
                c.transform.localPosition = centre;
                var box = c.AddComponent<BoxCollider>();
                box.size = new Vector3(extent.x, extent.y, depth);
                box.sharedMaterial = slick;
                bool full = area > step * step * 0.999f;
                if (full) CellSprite(c.transform, extent, color);
                else CellMesh(c.transform, $"{name}_{ix}_{iy}", poly, centre, color);
                cells.Add(c.AddComponent<Fragment>());
            }
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.mass = 3f;
            rb.sleepThreshold = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            return FinishPiece(root, true, new Vector3(diameter, diameter, depth), color, cells.ToArray(), $"{FragDir}/{name}.prefab");
        }

        static GameObject FinishPiece(GameObject root, bool circle, Vector3 size, Color color, Fragment[] cells, string path)
        {
            var piece = root.AddComponent<Piece>();
            var w = new GameObject("Whole");
            w.transform.SetParent(root.transform, false);
            w.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = w.AddComponent<SpriteRenderer>();
            sr.sprite = circle ? s_circle : s_square;
            sr.sharedMaterial = s_spriteMat;
            sr.color = color;
            sr.sortingOrder = RenderOrder.Pieces;
            var whole = w.AddComponent<IntactView>();
            whole.Setup(sr);
            piece.Setup(cells, whole, Loose(root));
            foreach (var f in cells) SetupCell(f);
            return Save(root, path);
        }

        static LooseBody Loose(GameObject root)
        {
            var body = root.GetComponent<Rigidbody>();
            if (!body) return null;
            var loose = root.AddComponent<LooseBody>();
            loose.Setup(body);
            return loose;
        }

        static void SetupCell(Fragment cell)
        {
            var view = cell.GetComponentInChildren<Renderer>(true);
            view.enabled = false;
            cell.Setup(cell.GetComponent<Collider>(), view, false);
        }

        static void CellSprite(Transform cell, Vector2 size, Color color)
        {
            var v = new GameObject("View");
            v.transform.SetParent(cell, false);
            v.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = s_cell;
            sr.sharedMaterial = s_spriteMat;
            sr.color = color;
            sr.sortingOrder = RenderOrder.Pieces;
        }

        static void CellMesh(Transform cell, string meshName, System.Collections.Generic.List<Vector2> poly, Vector2 centre, Color color)
        {
            string path = $"{MeshDir}/{meshName}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear();
            mesh.name = meshName;
            var verts = new Vector3[poly.Count];
            var uvs = new Vector2[poly.Count];
            var cols = new Color[poly.Count];
            for (int i = 0; i < poly.Count; i++) { verts[i] = poly[i] - centre; uvs[i] = new Vector2(0.5f, 0.5f); cols[i] = color; }
            var tris = new int[(poly.Count - 2) * 3];
            for (int i = 0; i < poly.Count - 2; i++) { tris[i * 3] = 0; tris[i * 3 + 1] = i + 2; tris[i * 3 + 2] = i + 1; }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var v = new GameObject("View");
            v.transform.SetParent(cell, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = v.AddComponent<MeshRenderer>();
            mr.sharedMaterial = FlatMaterial(s_cell.texture);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = RenderOrder.Pieces;
        }

        static System.Collections.Generic.List<Vector2> ClipSquareToDisc(float x0, float y0, float s, float r)
        {
            var poly = new System.Collections.Generic.List<Vector2>
                { new Vector2(x0, y0), new Vector2(x0 + s, y0), new Vector2(x0 + s, y0 + s), new Vector2(x0, y0 + s) };
            const int sides = 64;
            for (int k = 0; k < sides && poly.Count > 0; k++)
            {
                float a = k * Mathf.PI * 2f / sides;
                var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var outPoly = new System.Collections.Generic.List<Vector2>();
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 p = poly[i], q = poly[(i + 1) % poly.Count];
                    float dp = Vector2.Dot(p, n) - r, dq = Vector2.Dot(q, n) - r;
                    if (dp <= 0f) outPoly.Add(p);
                    if ((dp < 0f && dq > 0f) || (dp > 0f && dq < 0f)) outPoly.Add(p + (q - p) * (dp / (dp - dq)));
                }
                poly = outPoly;
            }
            return poly;
        }

        static float PolygonArea(System.Collections.Generic.List<Vector2> poly)
        {
            float a = 0f;
            for (int i = 0; i < poly.Count; i++)
            {
                var p = poly[i]; var q = poly[(i + 1) % poly.Count];
                a += p.x * q.y - q.x * p.y;
            }
            return Mathf.Abs(a) * 0.5f;
        }
    }
}
