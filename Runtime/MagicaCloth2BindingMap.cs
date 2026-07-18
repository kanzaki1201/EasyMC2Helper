using System;
using System.Collections.Generic;
using MagicaCloth2;
using UnityEngine;

namespace EasyMC2Helper
{
    /// <summary>
    /// Asset that snapshots a character's full MagicaCloth 2 setup — cloth components, colliders,
    /// and their references stored as root-relative transform paths — so the setup can be restored
    /// after prefab breaks, re-imports, or on a rebuilt character.
    /// </summary>
    [CreateAssetMenu(
        fileName = "MagicaCloth2BindingMap",
        menuName = "Easy MC2 Helper/Binding Map")]
    public sealed class MagicaCloth2BindingMap : ScriptableObject
    {
        [SerializeField, Tooltip("Name of the character root this map was captured from.")]
        string characterName;
        [SerializeField, Tooltip("Binding for the character root itself.")]
        TransformPathBinding characterBinding;
        [SerializeField, Tooltip("Captured MagicaCloth components and their references.")]
        List<MagicaCloth2ClothBinding> clothBindings = new List<MagicaCloth2ClothBinding>();
        [SerializeField, Tooltip("Captured MagicaCloth colliders and their shapes.")]
        List<MagicaCloth2ColliderBinding> colliderBindings = new List<MagicaCloth2ColliderBinding>();

        public string CharacterName => characterName;
        public TransformPathBinding CharacterBinding => characterBinding;
        public IReadOnlyList<MagicaCloth2ClothBinding> ClothBindings => clothBindings;
        public IReadOnlyList<MagicaCloth2ColliderBinding> ColliderBindings => colliderBindings;

        /// <summary>Replaces this map's content with the given components, stored relative to <paramref name="characterRoot"/>.</summary>
        public void Capture(Transform characterRoot, IEnumerable<MagicaCloth> cloths, IEnumerable<ColliderComponent> colliders)
        {
            if (characterRoot == null)
                throw new ArgumentNullException(nameof(characterRoot));

            characterName = characterRoot.name;
            characterBinding = TransformPathBinding.Create(characterRoot, characterRoot, typeof(Transform));

            clothBindings.Clear();
            if (cloths != null)
            {
                foreach (var cloth in cloths)
                {
                    if (cloth)
                        clothBindings.Add(MagicaCloth2ClothBinding.Capture(characterRoot, cloth));
                }
            }

            colliderBindings.Clear();
            if (colliders != null)
            {
                foreach (var collider in colliders)
                {
                    if (collider)
                        colliderBindings.Add(MagicaCloth2ColliderBinding.Capture(characterRoot, collider));
                }
            }
        }
    }

    /// <summary>
    /// Captured state of one MagicaCloth component: object state, cloth settings, simulation
    /// parameters (as MC2 preset JSON), and every reference (renderers, bones, colliders)
    /// stored as path bindings.
    /// </summary>
    [Serializable]
    public sealed class MagicaCloth2ClothBinding
    {
        [SerializeField] string displayName;
        [SerializeField] TransformPathBinding componentBinding;
        [SerializeField] TransformPathBinding parentBinding;
        [SerializeField] bool hasObjectState;
        [SerializeField] bool active;
        [SerializeField] Vector3 localPosition;
        [SerializeField] Vector3 localEulerAngles;
        [SerializeField] Vector3 localScale;
        [SerializeField] ClothProcess.ClothType clothType;
        [SerializeField] ReductionSettings reductionSetting;
        // MC2 preset JSON, parameter blocks only — see ExportParameterJson.
        [SerializeField] string parameterJson;
        [SerializeField] List<TransformPathBinding> sourceRendererBindings = new List<TransformPathBinding>();
        [SerializeField] List<TransformPathBinding> rootBoneBindings = new List<TransformPathBinding>();
        [SerializeField] List<TransformPathBinding> colliderBindings = new List<TransformPathBinding>();
        [SerializeField] List<TransformPathBinding> collisionBoneBindings = new List<TransformPathBinding>();
        [SerializeField] SelectionData selectionData;
        [SerializeField] bool preBuildEnabled;
        [SerializeField] string preBuildBuildId;
        [SerializeField] PreBuildScriptableObject preBuildScriptableObject;
        [SerializeField] UniquePreBuildData uniquePreBuildData;

        public string DisplayName => displayName;
        public TransformPathBinding ComponentBinding => componentBinding;
        public TransformPathBinding ParentBinding => parentBinding;
        public bool HasObjectState => hasObjectState;
        public bool Active => active;
        public Vector3 LocalPosition => localPosition;
        public Vector3 LocalEulerAngles => localEulerAngles;
        public Vector3 LocalScale => localScale;
        public ClothProcess.ClothType ClothType => clothType;
        public ReductionSettings ReductionSetting => reductionSetting;
        public string ParameterJson => parameterJson;
        public IReadOnlyList<TransformPathBinding> SourceRendererBindings => sourceRendererBindings;
        public IReadOnlyList<TransformPathBinding> RootBoneBindings => rootBoneBindings;
        public IReadOnlyList<TransformPathBinding> ColliderBindings => colliderBindings;
        public IReadOnlyList<TransformPathBinding> CollisionBoneBindings => collisionBoneBindings;
        public SelectionData SelectionData => selectionData;
        public bool PreBuildEnabled => preBuildEnabled;
        public string PreBuildBuildId => preBuildBuildId;
        public PreBuildScriptableObject PreBuildScriptableObject => preBuildScriptableObject;
        public UniquePreBuildData UniquePreBuildData => uniquePreBuildData;

        public static MagicaCloth2ClothBinding Capture(Transform characterRoot, MagicaCloth cloth)
        {
            if (characterRoot == null)
                throw new ArgumentNullException(nameof(characterRoot));
            if (cloth == null)
                throw new ArgumentNullException(nameof(cloth));

            var data = cloth.SerializeData;
            var data2 = cloth.GetSerializeData2();
            var transform = cloth.transform;
            var binding = new MagicaCloth2ClothBinding
            {
                displayName = cloth.name,
                componentBinding = TransformPathBinding.Create(characterRoot, transform, typeof(MagicaCloth)),
                parentBinding = transform.parent ? TransformPathBinding.Create(characterRoot, transform.parent, typeof(Transform)) : null,
                hasObjectState = true,
                active = cloth.gameObject.activeSelf,
                localPosition = transform.localPosition,
                localEulerAngles = transform.localEulerAngles,
                localScale = transform.localScale,
                clothType = data.clothType,
                reductionSetting = data.reductionSetting?.Clone(),
                parameterJson = ExportParameterJson(data),
                selectionData = data2.selectionData?.Clone(),
                preBuildEnabled = data2.preBuildData?.enabled ?? false,
                preBuildBuildId = data2.preBuildData?.buildId,
                preBuildScriptableObject = data2.preBuildData?.preBuildScriptableObject,
                uniquePreBuildData = data2.preBuildData?.uniquePreBuildData
            };

            CaptureTransforms(characterRoot, data.sourceRenderers, typeof(Renderer), binding.sourceRendererBindings);
            CaptureTransforms(characterRoot, data.rootBones, typeof(Transform), binding.rootBoneBindings);
            CaptureTransforms(characterRoot, data.colliderCollisionConstraint.colliderList, typeof(ColliderComponent), binding.colliderBindings);
            CaptureTransforms(characterRoot, data.colliderCollisionConstraint.collisionBones, typeof(Transform), binding.collisionBoneBindings);

            return binding;
        }

        /// <summary>
        /// Exports the cloth's simulation parameters as MC2 preset JSON (same scope as MagicaCloth's
        /// own Save/Load preset). Exporting from a parameter-only copy keeps scene-object instanceID
        /// stubs out of the JSON, so re-capturing an unchanged setup produces identical bytes across
        /// editor sessions instead of dirtying the asset every click.
        /// </summary>
        static string ExportParameterJson(ClothSerializeData data)
        {
            var parameters = new ClothSerializeData();
            parameters.Import(data);
            // MC2's Import omits springConstraint; copy it so BoneSpring values are kept.
            parameters.springConstraint = data.springConstraint.Clone();
            return parameters.ExportJson();
        }

        static void CaptureTransforms<TComponent>(
            Transform characterRoot,
            IEnumerable<TComponent> components,
            Type componentType,
            List<TransformPathBinding> bindings)
            where TComponent : Component
        {
            bindings.Clear();
            if (components == null)
                return;

            foreach (var component in components)
            {
                if (component)
                {
                    // References outside the character hierarchy can't be path-bound; skip them.
                    try
                    {
                        bindings.Add(TransformPathBinding.Create(characterRoot, component.transform, componentType));
                    }
                    catch (ArgumentException)
                    {
                    }
                }
            }
        }
    }

    /// <summary>
    /// Captured state of one MagicaCloth collider: transform, shape values, symmetry settings,
    /// and whether it was generated by this tool (MC2H_ name prefix).
    /// </summary>
    [Serializable]
    public sealed class MagicaCloth2ColliderBinding
    {
        [SerializeField] string displayName;
        [SerializeField] TransformPathBinding componentBinding;
        [SerializeField] TransformPathBinding parentBinding;
        [SerializeField] string colliderTypeName;
        [SerializeField] bool managedGenerated;
        [SerializeField] string managedId;
        [SerializeField] bool active;
        [SerializeField] Vector3 localPosition;
        [SerializeField] Vector3 localEulerAngles;
        [SerializeField] Vector3 localScale;
        [SerializeField] Vector3 center;
        [SerializeField] Vector3 size;
        [SerializeField] ColliderSymmetryMode symmetryMode;
        [SerializeField] TransformPathBinding symmetryTargetBinding;
        [SerializeField] MagicaCapsuleCollider.Direction capsuleDirection;
        [SerializeField] bool capsuleReverseDirection;
        [SerializeField] bool capsuleRadiusSeparation;
        [SerializeField] bool capsuleAlignedOnCenter;

        public string DisplayName => displayName;
        public TransformPathBinding ComponentBinding => componentBinding;
        public TransformPathBinding ParentBinding => parentBinding;
        public string ColliderTypeName => colliderTypeName;
        public bool ManagedGenerated => managedGenerated;
        public string ManagedId => managedId;
        public bool Active => active;
        public Vector3 LocalPosition => localPosition;
        public Vector3 LocalEulerAngles => localEulerAngles;
        public Vector3 LocalScale => localScale;
        public Vector3 Center => center;
        public Vector3 Size => size;
        public ColliderSymmetryMode SymmetryMode => symmetryMode;
        public TransformPathBinding SymmetryTargetBinding => symmetryTargetBinding;
        public MagicaCapsuleCollider.Direction CapsuleDirection => capsuleDirection;
        public bool CapsuleReverseDirection => capsuleReverseDirection;
        public bool CapsuleRadiusSeparation => capsuleRadiusSeparation;
        public bool CapsuleAlignedOnCenter => capsuleAlignedOnCenter;

        public static MagicaCloth2ColliderBinding Capture(Transform characterRoot, ColliderComponent collider)
        {
            if (characterRoot == null)
                throw new ArgumentNullException(nameof(characterRoot));
            if (collider == null)
                throw new ArgumentNullException(nameof(collider));

            var transform = collider.transform;
            var binding = new MagicaCloth2ColliderBinding
            {
                displayName = collider.name,
                componentBinding = TransformPathBinding.Create(characterRoot, transform, collider.GetType()),
                parentBinding = transform.parent ? TransformPathBinding.Create(characterRoot, transform.parent, typeof(Transform)) : null,
                colliderTypeName = collider.GetType().AssemblyQualifiedName,
                // MC2H_ prefix marks colliders generated by the humanoid collider generator.
                managedGenerated = transform.name.StartsWith("MC2H_", StringComparison.Ordinal),
                managedId = transform.name,
                active = collider.gameObject.activeSelf,
                localPosition = transform.localPosition,
                localEulerAngles = transform.localEulerAngles,
                localScale = transform.localScale,
                center = collider.center,
                size = collider.GetSize(),
                symmetryMode = collider.symmetryMode
            };

            if (collider.symmetryTarget)
            {
                try
                {
                    binding.symmetryTargetBinding = TransformPathBinding.Create(
                        characterRoot,
                        collider.symmetryTarget,
                        typeof(Transform));
                }
                catch (ArgumentException)
                {
                }
            }

            if (collider is MagicaCapsuleCollider capsule)
            {
                binding.capsuleDirection = capsule.direction;
                binding.capsuleReverseDirection = capsule.reverseDirection;
                binding.capsuleRadiusSeparation = capsule.radiusSeparation;
                binding.capsuleAlignedOnCenter = capsule.alignedOnCenter;
            }

            return binding;
        }

        public Type GetColliderType()
        {
            if (string.IsNullOrEmpty(colliderTypeName))
                return typeof(ColliderComponent);

            return Type.GetType(colliderTypeName) ?? typeof(ColliderComponent);
        }
    }
}
