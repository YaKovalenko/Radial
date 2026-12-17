using UnityEngine;
using UnityEngine.Rendering;
using Zenject;

namespace Radial
{
    /// <summary>
    /// Breaks captured pieces into small chips that swirl into the hole. No GameObject per chip: the chips are plain
    /// structs in a fixed array and are all drawn by ONE mesh (one renderer, one draw call), rewritten each frame from
    /// buffers allocated once. Nothing is allocated per capture or per frame, and when no chip is alive the update
    /// does nothing. Chips are visuals only: the captured fragment is already harmless.
    /// Memory: capacity * 4 vertices (position + uv + colour) ≈ 50 KB for 512 chips.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class DebrisSwarm : MonoBehaviour
    {
        [Tooltip("Most chips alive at once. A whole 9x2 tile wall eaten in one swipe is 162 chips.")]
        [Min(16)] [SerializeField] int capacity = 512;
        [Tooltip("Approximate chip size, world units: a 0.9 tile breaks into 3x3 chips.")]
        [SerializeField] float chipSize = 0.3f;
        [Tooltip("Most chips along one side of a piece.")]
        [SerializeField] int maxPerSide = 4;
        [SerializeField] float depth = -1.2f; // in front of the hole sprite

        struct Chip
        {
            public bool active;
            public Vector3 offset;   // from the hole centre at the moment of the burst
            public Vector2 pos;      // current centre
            public float age, delay, duration, angle, spin, size, scale;
            public Color32 color;
        }

        Chip[] _chips;
        Vector3[] _vertices;
        Color32[] _colors;
        Mesh _mesh;
        MeshRenderer _renderer;
        int _cursor, _activeCount;
        bool _dirty;
        Transform _hole;
        GameplayTuning _tuning;

        public int ActiveCount => _activeCount;
        public int Capacity => capacity;

        [Inject]
        public void Construct(VortexView hole, GameplayTuning tuning)
        {
            _hole = hole.transform;
            _tuning = tuning;
        }

        void Awake()
        {
            _chips = new Chip[capacity];
            _vertices = new Vector3[capacity * 4];
            _colors = new Color32[capacity * 4];
            var uvs = new Vector2[capacity * 4];
            var tris = new int[capacity * 6];
            for (int i = 0; i < capacity; i++)
            {
                int v = i * 4, t = i * 6;
                uvs[v] = new Vector2(0f, 0f); uvs[v + 1] = new Vector2(0f, 1f);
                uvs[v + 2] = new Vector2(1f, 1f); uvs[v + 3] = new Vector2(1f, 0f);
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            _mesh = new Mesh { name = "DebrisChips" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices; // all quads collapsed to a point until used
            _mesh.uv = uvs;
            _mesh.colors32 = _colors;
            _mesh.triangles = tris;
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f)); // never culled; drawn only when chips exist
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = GetComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void OnDestroy()
        {
            if (_mesh) Destroy(_mesh);
        }

        /// <summary>Hide the captured piece and replace it by chips covering its silhouette.</summary>
        public void Burst(Fragment f)
        {
            var view = f.View;
            if (!view || _chips == null) return;
            view.enabled = false;
            Transform vt = view.transform;
            Vector3 scale = vt.lossyScale;
            bool round = f.IsRound;
            int nx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(scale.x) / chipSize), 1, maxPerSide);
            int ny = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(scale.y) / chipSize), 1, maxPerSide);
            float cell = Mathf.Min(Mathf.Abs(scale.x) / nx, Mathf.Abs(scale.y) / ny);
            Color32 color = view.color;
            float angle = vt.eulerAngles.z;
            Vector3 hole = _hole.position;
            for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                var local = new Vector3((ix + 0.5f) / nx - 0.5f, (iy + 0.5f) / ny - 0.5f, 0f);
                if (round && local.sqrMagnitude > 0.25f) continue; // only chips inside the circle
                int i = Take();
                if (i < 0) return; // pool full: the rest of this piece vanishes with it
                Vector3 p = vt.TransformPoint(local);
                float h = Hash(i, ix * 7 + iy * 13);
                ref var c = ref _chips[i];
                c.active = true;
                c.offset = new Vector3(p.x - hole.x, p.y - hole.y, 0f);
                c.pos = new Vector2(p.x, p.y);
                c.age = 0f;
                c.delay = 0.12f * _tuning.swallowDuration * h;   // pieces do not move as one block
                c.duration = _tuning.swallowDuration * (0.8f + 0.4f * h);
                c.angle = angle;
                c.spin = (h - 0.5f) * 900f;
                c.size = cell * 0.82f;                            // gaps between chips read as broken
                c.scale = 1f;
                c.color = color;
                _activeCount++;
                _dirty = true;
            }
        }

        int Take()
        {
            for (int n = 0; n < capacity; n++)
            {
                int i = _cursor;
                _cursor = (_cursor + 1) % capacity;
                if (!_chips[i].active) return i;
            }
            return -1;
        }

        static float Hash(int a, int b)
        {
            uint x = (uint)(a * 73856093) ^ (uint)(b * 19349663);
            x ^= x >> 13; x *= 0x5bd1e995; x ^= x >> 15;
            return (x & 0xFFFF) / 65535f;
        }

        void LateUpdate()
        {
            if (_activeCount == 0 && !_dirty) return;
            float dt = Time.deltaTime;
            Vector3 hole = _hole.position;
            for (int i = 0; i < capacity; i++)
            {
                ref var c = ref _chips[i];
                if (!c.active) continue;
                c.age += dt;
                float a = Mathf.Max(0f, c.age - c.delay);
                float t = Mathf.Clamp01(a / c.duration);
                // same pull as a whole piece: exponential approach, forced to the centre at the end, with a swirl
                float pull = Mathf.Exp(-_tuning.pullSpeed * a) * (1f - t);
                Vector3 o = Quaternion.Euler(0f, 0f, -_tuning.swirlSpeed * a) * c.offset * pull;
                c.pos = new Vector2(hole.x + o.x, hole.y + o.y);
                c.angle += c.spin * dt;
                c.scale = 1f - t;
                if (t >= 1f) { c.active = false; _activeCount--; }
            }
            WriteMesh();
        }

        void WriteMesh()
        {
            for (int i = 0; i < capacity; i++)
            {
                ref var c = ref _chips[i];
                int v = i * 4;
                if (!c.active)
                {
                    _vertices[v] = _vertices[v + 1] = _vertices[v + 2] = _vertices[v + 3] = Vector3.zero;
                    continue;
                }
                float half = c.size * c.scale * 0.5f;
                float rad = c.angle * Mathf.Deg2Rad;
                float cs = Mathf.Cos(rad) * half, sn = Mathf.Sin(rad) * half;
                // corners (-1,-1) (-1,1) (1,1) (1,-1) rotated
                _vertices[v] = new Vector3(c.pos.x - cs + sn, c.pos.y - sn - cs, depth);
                _vertices[v + 1] = new Vector3(c.pos.x - cs - sn, c.pos.y - sn + cs, depth);
                _vertices[v + 2] = new Vector3(c.pos.x + cs - sn, c.pos.y + sn + cs, depth);
                _vertices[v + 3] = new Vector3(c.pos.x + cs + sn, c.pos.y + sn - cs, depth);
                _colors[v] = _colors[v + 1] = _colors[v + 2] = _colors[v + 3] = c.color;
            }
            _mesh.SetVertices(_vertices, 0, _vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            _mesh.SetColors(_colors, 0, _colors.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            _renderer.enabled = _activeCount > 0;
            _dirty = false;
        }

        /// <summary>Remove every chip (Retry).</summary>
        public void Clear()
        {
            if (_chips == null) return;
            for (int i = 0; i < capacity; i++) _chips[i].active = false;
            _activeCount = 0;
            WriteMesh();
        }

        /// <summary>Does any visible chip overlap these bounds (XY)? Diagnostics and tests.</summary>
        public bool AnyChipOverlaps(Bounds b)
        {
            if (_chips == null) return false;
            for (int i = 0; i < capacity; i++)
            {
                ref var c = ref _chips[i];
                if (!c.active) continue;
                float half = c.size * c.scale * 0.71f;
                if (c.pos.x + half >= b.min.x && c.pos.x - half <= b.max.x && c.pos.y + half >= b.min.y && c.pos.y - half <= b.max.y) return true;
            }
            return false;
        }
    }
}
