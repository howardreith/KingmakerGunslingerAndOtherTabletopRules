using System.Collections.Generic;
using UnityEngine;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// The body renderer a strike pose aims at: enabled, skinned, at least 100 vertices and 8 bones, the most bones first and the
    /// larger bounds between equals. The renderers are walked on every call, so an equipment change, a hidden part or a replaced
    /// view counts at once. Only the bone counts are remembered, for a few frames and for the current target only: reading one
    /// copies the whole bone array. The game gives a rebuilt body a new mesh with its new bones, and another mesh, or the same one
    /// filled anew, is read again at once. New bones under the same mesh are noticed when the count is due again.
    /// </summary>
    internal sealed class StrikeTargetRenderer
    {
        private struct BoneCount
        {
            internal SkinnedMeshRenderer Renderer;
            internal Mesh Mesh;
            internal int Vertices, Bones, ReadAt;
        }

        internal const int FramesPerCount = 10;

        private readonly List<SkinnedMeshRenderer> _walk = new List<SkinnedMeshRenderer>();
        private readonly List<BoneCount> _counts = new List<BoneCount>();
        private Component _view;

        internal SkinnedMeshRenderer Find(Component view)
        {
            if (!ReferenceEquals(_view, view)) Clear();
            if (view == null) return null;
            _view = view;
            view.GetComponentsInChildren(true, _walk);
            SkinnedMeshRenderer best = null;
            int bestBones = 0;
            float bestSize = 0f;
            for (int index = 0; index < _walk.Count; index++)
            {
                SkinnedMeshRenderer candidate = _walk[index];
                if (candidate == null || !candidate.enabled) continue;
                Mesh mesh = candidate.sharedMesh;
                int vertices = mesh == null ? 0 : mesh.vertexCount;
                if (vertices < 100) continue;
                int bones = Bones(candidate, mesh, vertices);
                if (bones < 8 || bones < bestBones) continue;
                float size = candidate.bounds.size.sqrMagnitude;
                if (bones == bestBones && !(size > bestSize)) continue;
                best = candidate;
                bestBones = bones;
                bestSize = size;
            }
            _walk.Clear();
            return best;
        }

        /// <summary>Whether anything of a target is still held. For the observers.</summary>
        internal bool HoldsAnything { get { return !ReferenceEquals(_view, null) || _walk.Count != 0 || _counts.Count != 0; } }

        /// <summary>Forgets the target, so that a finished strike keeps no part of another creature.</summary>
        internal void Clear()
        {
            _view = null;
            _walk.Clear();
            _counts.Clear();
        }

        private int Bones(SkinnedMeshRenderer renderer, Mesh mesh, int vertices)
        {
            for (int index = 0; index < _counts.Count; index++)
            {
                if (!ReferenceEquals(_counts[index].Renderer, renderer)) continue;
                if (ReferenceEquals(_counts[index].Mesh, mesh) && _counts[index].Vertices == vertices &&
                    Time.frameCount - _counts[index].ReadAt < FramesPerCount)
                    return _counts[index].Bones;
                _counts.RemoveAt(index);
                break;
            }
            Transform[] bones = renderer.bones;
            int count = bones == null ? 0 : bones.Length;
            _counts.Add(new BoneCount { Renderer = renderer, Mesh = mesh, Vertices = vertices, Bones = count, ReadAt = Time.frameCount });
            return count;
        }
    }
}
