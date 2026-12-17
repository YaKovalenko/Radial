using System.Collections.Generic;
using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Vortex;
using UnityEngine;
using Radial.Radial.Scripts.Infrastructure.Services.Updater;

namespace Radial.Radial.Scripts.Destruction
{
    public class SwallowAnimator : IUpdatable
    {
        private struct Swallow
        {
            public Fragment Cell;
            public Vector3 Offset;
            public float Age;
        }

        private readonly List<Swallow> _active = new List<Swallow>(2048);
        private readonly GameplayTuning _tuning;
        private readonly VortexView _hole;

        public SwallowAnimator(GameplayTuning tuning, VortexView hole)
        {
            _tuning = tuning;
            _hole = hole;
        }

        public int ActiveCount => _active.Count;

        public void Begin(Fragment cell)
        {
            cell.View.enabled = true;
            cell.View.sortingOrder = RenderOrder.Swallowed;
            var position = cell.transform.position;
            cell.transform.position = new Vector3(position.x, position.y, RenderDepth.Swallowed);
            var offset = position - _hole.Position;
            offset.z = 0f;
            _active.Add(new Swallow { Cell = cell, Offset = offset });
        }

        public void OnUpdate()
        {
            float deltaTime = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
                if (Advance(i, deltaTime)) RemoveAt(i);
        }

        public void Clear() => _active.Clear();

        private bool Advance(int index, float deltaTime)
        {
            var swallow = _active[index];
            swallow.Age += deltaTime;
            _active[index] = swallow;
            float t = Mathf.Clamp01(swallow.Age / _tuning.swallowDuration);
            swallow.Cell.SwallowProgress = t;
            Place(swallow, t, deltaTime);
            if (t < 1f) return false;
            swallow.Cell.gameObject.SetActive(false);
            return true;
        }

        private void Place(Swallow swallow, float t, float deltaTime)
        {
            float pull = Mathf.Exp(-_tuning.pullSpeed * swallow.Age) * (1f - t);
            var offset = Quaternion.Euler(0f, 0f, -_tuning.swirlSpeed * swallow.Age) * swallow.Offset * pull;
            var centre = _hole.Position;
            var cell = swallow.Cell.transform;
            cell.position = new Vector3(centre.x + offset.x, centre.y + offset.y, RenderDepth.Swallowed);
            cell.Rotate(0f, 0f, -_tuning.swirlSpeed * deltaTime, Space.World);
            float shrink = 1f - t;
            cell.localScale = swallow.Cell.BaseScale * (shrink * (0.35f + 0.65f * shrink));
        }

        private void RemoveAt(int index)
        {
            int last = _active.Count - 1;
            _active[index] = _active[last];
            _active.RemoveAt(last);
        }
    }
}
