using System;
using System.Collections.Generic;
using UnityEngine;

namespace EasyMC2Helper
{
    /// <summary>How a <see cref="TransformPathBinding"/> resolved against a character hierarchy.</summary>
    public enum TransformPathResolveStatus
    {
        /// <summary>No object matches the captured path or name.</summary>
        Missing = 0,
        /// <summary>Found at the captured path with the expected component.</summary>
        Exact = 1,
        /// <summary>Path is gone; matched a single object by name and component type.</summary>
        Fallback = 2,
        /// <summary>Several objects match by name; caller must disambiguate.</summary>
        Ambiguous = 3
    }

    public readonly struct TransformPathResolveResult
    {
        public TransformPathResolveResult(
            TransformPathResolveStatus status,
            Transform transform,
            IReadOnlyList<Transform> candidates)
        {
            Status = status;
            Transform = transform;
            Candidates = candidates ?? Array.Empty<Transform>();
        }

        public TransformPathResolveStatus Status { get; }
        public Transform Transform { get; }
        public IReadOnlyList<Transform> Candidates { get; }
    }

    /// <summary>Creates and resolves root-relative transform paths for <see cref="TransformPathBinding"/>.</summary>
    public static class TransformPathBindingResolver
    {
        /// <summary>Slash-separated path from <paramref name="root"/> to <paramref name="target"/>; empty when they are the same.</summary>
        /// <exception cref="ArgumentException">Target is not a descendant of root.</exception>
        public static string GetRelativePath(Transform root, Transform target)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));
            if (target == null)
                throw new ArgumentNullException(nameof(target));
            if (root == target)
                return string.Empty;

            var segments = new Stack<string>();
            var current = target;
            while (current != null && current != root)
            {
                segments.Push(current.name);
                current = current.parent;
            }

            if (current != root)
                throw new ArgumentException("Target must be root or a descendant of root.", nameof(target));

            return string.Join("/", segments);
        }

        /// <summary>Exact path lookup first; on miss, falls back to a name + component-type search under the root.</summary>
        public static TransformPathResolveResult Resolve(Transform root, TransformPathBinding binding)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));
            if (binding == null)
                throw new ArgumentNullException(nameof(binding));

            var type = binding.GetComponentType();
            var exact = FindExact(root, binding.RelativePath);
            if (exact != null && HasComponentType(exact, type))
                return new TransformPathResolveResult(TransformPathResolveStatus.Exact, exact, Array.Empty<Transform>());

            var candidates = FindFallbackCandidates(root, binding.ObjectName, type);
            if (candidates.Count == 1)
                return new TransformPathResolveResult(TransformPathResolveStatus.Fallback, candidates[0], candidates);
            if (candidates.Count > 1)
                return new TransformPathResolveResult(TransformPathResolveStatus.Ambiguous, null, candidates);

            return new TransformPathResolveResult(TransformPathResolveStatus.Missing, null, Array.Empty<Transform>());
        }

        static Transform FindExact(Transform root, string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return root;

            return root.Find(relativePath);
        }

        static List<Transform> FindFallbackCandidates(Transform root, string objectName, Type componentType)
        {
            var candidates = new List<Transform>();
            if (string.IsNullOrEmpty(objectName))
                return candidates;

            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == objectName && HasComponentType(transform, componentType))
                    candidates.Add(transform);
            }

            return candidates;
        }

        static bool HasComponentType(Transform transform, Type componentType)
        {
            if (componentType == null || componentType == typeof(Transform))
                return true;

            return transform.GetComponent(componentType) != null;
        }
    }
}
