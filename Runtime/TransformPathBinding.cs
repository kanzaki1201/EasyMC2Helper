using System;
using UnityEngine;

namespace EasyMC2Helper
{
    /// <summary>
    /// Serializable reference to a transform inside a character hierarchy, stored as a
    /// root-relative path plus object name and expected component type. Survives prefab
    /// breaks because it never holds an object reference.
    /// </summary>
    [Serializable]
    public sealed class TransformPathBinding
    {
        [SerializeField, Tooltip("Path from the character root to the target, e.g. \"Armature/Hips/Spine\". Empty = the root itself.")]
        string relativePath;
        [SerializeField, Tooltip("Target object name, used as fallback when the path no longer resolves.")]
        string objectName;
        [SerializeField, Tooltip("Assembly-qualified component type expected on the target.")]
        string componentTypeName;

        public string RelativePath => relativePath;
        public string ObjectName => objectName;
        public string ComponentTypeName => componentTypeName;

        public static TransformPathBinding Create(Transform root, Transform target, Type componentType)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            return new TransformPathBinding
            {
                relativePath = TransformPathBindingResolver.GetRelativePath(root, target),
                objectName = target.name,
                componentTypeName = (componentType ?? typeof(Transform)).AssemblyQualifiedName
            };
        }

        public Type GetComponentType()
        {
            if (string.IsNullOrEmpty(componentTypeName))
                return typeof(Transform);

            return Type.GetType(componentTypeName) ?? typeof(Transform);
        }
    }
}
