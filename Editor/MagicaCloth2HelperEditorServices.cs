using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MagicaCloth2;
using EasyMC2Helper;
using UnityEditor;
using UnityEngine;

namespace EasyMC2Helper.Editor
{
    /// <summary>MagicaCloth components, colliders, and renderers found under a character root.</summary>
    public sealed class MagicaCloth2ScanResult
    {
        public readonly List<MagicaCloth> Cloths = new List<MagicaCloth>();
        public readonly List<ColliderComponent> Colliders = new List<ColliderComponent>();
        public readonly List<Renderer> Renderers = new List<Renderer>();

        public void Clear()
        {
            Cloths.Clear();
            Colliders.Clear();
            Renderers.Clear();
        }
    }

    /// <summary>Collects all MagicaCloth-related components under a character root, inactive objects included.</summary>
    public static class MagicaCloth2Scanner
    {
        public static MagicaCloth2ScanResult Scan(Transform root)
        {
            var result = new MagicaCloth2ScanResult();
            if (root == null)
                return result;

            result.Cloths.AddRange(root.GetComponentsInChildren<MagicaCloth>(true));
            result.Colliders.AddRange(root.GetComponentsInChildren<ColliderComponent>(true));
            result.Renderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
            return result;
        }
    }

    /// <summary>
    /// Editor operations behind the helper window: binding map capture/restore, bulk reference
    /// assignment, prebuild management, and symmetry copy.
    /// </summary>
    public static class MagicaCloth2BindingMapEditorService
    {
        const string UndoCapture = "Capture Magica Cloth2 Binding Map";
        const string UndoRestore = "Restore Magica Cloth2 Binding Map";
        const string UndoCopySymmetry = "Copy Magica Cloth2 Collider To Symmetry Side";

        static readonly (HumanBodyBones Left, HumanBodyBones Right)[] HumanMirrorBonePairs =
        {
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg),
            (HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot),
            (HumanBodyBones.LeftToes, HumanBodyBones.RightToes),
            (HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder),
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm),
            (HumanBodyBones.LeftHand, HumanBodyBones.RightHand),
            (HumanBodyBones.LeftEye, HumanBodyBones.RightEye),
            (HumanBodyBones.LeftThumbProximal, HumanBodyBones.RightThumbProximal),
            (HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.RightThumbIntermediate),
            (HumanBodyBones.LeftThumbDistal, HumanBodyBones.RightThumbDistal),
            (HumanBodyBones.LeftIndexProximal, HumanBodyBones.RightIndexProximal),
            (HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.RightIndexIntermediate),
            (HumanBodyBones.LeftIndexDistal, HumanBodyBones.RightIndexDistal),
            (HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal),
            (HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.RightMiddleIntermediate),
            (HumanBodyBones.LeftMiddleDistal, HumanBodyBones.RightMiddleDistal),
            (HumanBodyBones.LeftRingProximal, HumanBodyBones.RightRingProximal),
            (HumanBodyBones.LeftRingIntermediate, HumanBodyBones.RightRingIntermediate),
            (HumanBodyBones.LeftRingDistal, HumanBodyBones.RightRingDistal),
            (HumanBodyBones.LeftLittleProximal, HumanBodyBones.RightLittleProximal),
            (HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.RightLittleIntermediate),
            (HumanBodyBones.LeftLittleDistal, HumanBodyBones.RightLittleDistal)
        };

        public static MagicaCloth2BindingMap CreateMapAsset(Transform characterRoot)
        {
            if (characterRoot == null)
                return null;

            var folder = GetDefaultAssetFolder(characterRoot);
            var assetName = $"{SanitizeFileName(characterRoot.name)}_MagicaCloth2BindingMap.asset";
            var assetPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, assetName).Replace("\\", "/"));
            var map = ScriptableObject.CreateInstance<MagicaCloth2BindingMap>();
            AssetDatabase.CreateAsset(map, assetPath);
            AssetDatabase.SaveAssets();
            CaptureIntoMap(map, characterRoot);
            Selection.activeObject = map;
            return map;
        }

        public static void CaptureIntoMap(MagicaCloth2BindingMap map, Transform characterRoot)
        {
            if (map == null || characterRoot == null)
                return;

            var scan = MagicaCloth2Scanner.Scan(characterRoot);
            Undo.RecordObject(map, UndoCapture);
            map.Capture(characterRoot, scan.Cloths, scan.Colliders);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Applies a captured map to the character. Colliders are restored before cloth bindings
        /// so freshly re-created colliders can be looked up by managed name when repairing cloth
        /// collision lists.
        /// </summary>
        public static void RestoreFromMap(MagicaCloth2BindingMap map, Transform characterRoot)
        {
            if (map == null || characterRoot == null)
                return;

            var restoredCloths = new List<KeyValuePair<MagicaCloth2ClothBinding, MagicaCloth>>();
            foreach (var clothBinding in map.ClothBindings)
            {
                var cloth = ResolveOrCreateCloth(characterRoot, clothBinding);
                if (cloth != null)
                    restoredCloths.Add(new KeyValuePair<MagicaCloth2ClothBinding, MagicaCloth>(clothBinding, cloth));
            }

            var colliderLookup = new Dictionary<string, ColliderComponent>();
            foreach (var colliderBinding in map.ColliderBindings)
            {
                var collider = ResolveOrCreateCollider(characterRoot, colliderBinding);
                if (collider == null)
                    continue;

                ApplyColliderBinding(characterRoot, collider, colliderBinding);
                if (!string.IsNullOrEmpty(colliderBinding.ManagedId))
                    colliderLookup[colliderBinding.ManagedId] = collider;
            }

            foreach (var restoredCloth in restoredCloths)
                ApplyClothBinding(characterRoot, restoredCloth.Value, restoredCloth.Key, colliderLookup);

            AssetDatabase.SaveAssets();
        }

        public static bool TryResolveComponent<TComponent>(
            Transform characterRoot,
            TransformPathBinding binding,
            out TComponent component)
            where TComponent : Component
        {
            component = null;
            if (characterRoot == null || binding == null)
                return false;

            var result = TransformPathBindingResolver.Resolve(characterRoot, binding);
            if (result.Status != TransformPathResolveStatus.Exact &&
                result.Status != TransformPathResolveStatus.Fallback)
                return false;

            component = result.Transform ? result.Transform.GetComponent<TComponent>() : null;
            return component != null;
        }

        public static TransformPathResolveResult Resolve(Transform characterRoot, TransformPathBinding binding)
        {
            if (characterRoot == null || binding == null)
                return new TransformPathResolveResult(TransformPathResolveStatus.Missing, null, Array.Empty<Transform>());

            return TransformPathBindingResolver.Resolve(characterRoot, binding);
        }

        public static void AssignAllColliders(MagicaCloth cloth, IEnumerable<ColliderComponent> colliders)
        {
            if (cloth == null)
                return;

            Undo.RecordObject(cloth, "Assign Magica Cloth2 Colliders");
            var list = cloth.SerializeData.colliderCollisionConstraint.colliderList;
            list.Clear();
            list.AddRange(colliders.Where(collider => collider != null));
            cloth.SetParameterChange();
            EditorUtility.SetDirty(cloth);
        }

        public static void AssignRenderers(MagicaCloth cloth, IEnumerable<Renderer> renderers)
        {
            if (cloth == null)
                return;

            Undo.RecordObject(cloth, "Assign Magica Cloth2 Renderers");
            var list = cloth.SerializeData.sourceRenderers;
            list.Clear();
            list.AddRange(renderers.Where(renderer => renderer != null));
            cloth.SetParameterChange();
            EditorUtility.SetDirty(cloth);
        }

        public static void AssignHumanoidBones(MagicaCloth cloth, Animator animator)
        {
            if (cloth == null || animator == null || !animator.isHuman)
                return;

            Undo.RecordObject(cloth, "Assign Magica Cloth2 Humanoid Bones");
            var bones = cloth.SerializeData.rootBones;
            bones.Clear();
            AddBone(animator, bones, HumanBodyBones.Hips);
            AddBone(animator, bones, HumanBodyBones.Spine);
            AddBone(animator, bones, HumanBodyBones.Chest);
            AddBone(animator, bones, HumanBodyBones.UpperChest);
            AddBone(animator, bones, HumanBodyBones.LeftUpperLeg);
            AddBone(animator, bones, HumanBodyBones.RightUpperLeg);
            AddBone(animator, bones, HumanBodyBones.LeftUpperArm);
            AddBone(animator, bones, HumanBodyBones.RightUpperArm);
            cloth.SetParameterChange();
            EditorUtility.SetDirty(cloth);
        }

        public static void SetPreBuildEnabled(MagicaCloth cloth, bool enabled)
        {
            if (cloth == null)
                return;

            Undo.RecordObject(cloth, "Toggle Magica Cloth2 Prebuild");
            cloth.GetSerializeData2().preBuildData.enabled = enabled;
            EditorUtility.SetDirty(cloth);
        }

        public static ResultCode CreatePreBuild(MagicaCloth cloth, MagicaCloth2BindingMap map)
        {
            if (cloth == null)
                return new ResultCode(Define.Result.CreateCloth_InvalidCloth);

            EnsurePreBuildAsset(cloth, map);
            var result = PreBuildDataCreation.CreatePreBuildData(cloth, false);
            EditorUtility.SetDirty(cloth);
            AssetDatabase.SaveAssets();
            return result;
        }

        public static bool CopyColliderValuesToSymmetrySide(
            Transform characterRoot,
            Animator animator,
            ColliderComponent source,
            out ColliderComponent target,
            out string message)
        {
            target = null;
            if (characterRoot == null)
            {
                message = "Assign a character first.";
                return false;
            }

            if (source == null)
            {
                message = "Source collider is missing.";
                return false;
            }

            var targetParent = FindSymmetryParent(characterRoot, animator, source);
            if (targetParent == null)
            {
                message = "Could not find a mirrored parent transform.";
                return false;
            }

            var targetName = SwapSideName(source.name);
            target = FindSymmetryCollider(characterRoot, targetParent, source, targetName);
            var created = false;
            if (target == null)
            {
                target = CreateSymmetryCollider(targetParent, source, targetName);
                created = target != null;
            }

            if (target == null)
            {
                message = "Could not find or create a mirrored collider.";
                return false;
            }

            CopyColliderValues(source, target, characterRoot, animator);
            message = created ? $"Created {target.name}." : $"Updated {target.name}.";
            return true;
        }

        static MagicaCloth ResolveOrCreateCloth(
            Transform characterRoot,
            MagicaCloth2ClothBinding binding)
        {
            if (TryResolveComponent(characterRoot, binding.ComponentBinding, out MagicaCloth cloth))
                return cloth;

            var componentTransform = ResolveExactTransform(characterRoot, binding.ComponentBinding);
            if (componentTransform)
                return EnsureClothComponent(componentTransform.gameObject);

            componentTransform = ResolveOrCreateTransformPath(characterRoot, binding.ComponentBinding);
            if (componentTransform)
                return EnsureClothComponent(componentTransform.gameObject);

            var parent = ResolveParentTransform(characterRoot, binding.ParentBinding, binding.ComponentBinding);
            if (parent == null)
                return null;

            var objectName = GetBindingObjectName(binding.DisplayName, binding.ComponentBinding);
            var child = parent.Find(objectName);
            GameObject go;
            if (child)
            {
                go = child.gameObject;
            }
            else
            {
                go = new GameObject(objectName);
                Undo.RegisterCreatedObjectUndo(go, UndoRestore);
                go.transform.SetParent(parent, false);
            }

            return EnsureClothComponent(go);
        }

        static MagicaCloth EnsureClothComponent(GameObject go)
        {
            var cloth = go.GetComponent<MagicaCloth>();
            return cloth ? cloth : Undo.AddComponent<MagicaCloth>(go);
        }

        static void ApplyClothBinding(
            Transform characterRoot,
            MagicaCloth cloth,
            MagicaCloth2ClothBinding binding,
            IReadOnlyDictionary<string, ColliderComponent> colliderLookup)
        {
            Undo.RecordObject(cloth.gameObject, UndoRestore);
            Undo.RecordObject(cloth.transform, UndoRestore);
            Undo.RecordObject(cloth, UndoRestore);

            if (binding.HasObjectState)
            {
                cloth.gameObject.SetActive(binding.Active);
                cloth.transform.localPosition = binding.LocalPosition;
                cloth.transform.localEulerAngles = binding.LocalEulerAngles;
                cloth.transform.localScale = binding.LocalScale == Vector3.zero ? Vector3.one : binding.LocalScale;
            }

            var data = cloth.SerializeData;
            var data2 = cloth.GetSerializeData2();

            // MC2 preset pathway: restores simulation parameters (gravity, damping, constraints,
            // wind, spring) and validates them. Its import keeps reference/setup fields untouched;
            // those are rebuilt from bindings below.
            if (!string.IsNullOrEmpty(binding.ParameterJson))
                data.ImportJson(binding.ParameterJson);

            data.clothType = binding.ClothType;
            data.reductionSetting = binding.ReductionSetting?.Clone() ?? new ReductionSettings();
            data.sourceRenderers.Clear();
            data.sourceRenderers.AddRange(ResolveComponents<Renderer>(characterRoot, binding.SourceRendererBindings));
            data.rootBones.Clear();
            data.rootBones.AddRange(ResolveComponents<Transform>(characterRoot, binding.RootBoneBindings));
            data.colliderCollisionConstraint.colliderList.Clear();
            data.colliderCollisionConstraint.colliderList.AddRange(
                ResolveColliders(characterRoot, binding.ColliderBindings, colliderLookup));
            data.colliderCollisionConstraint.collisionBones.Clear();
            data.colliderCollisionConstraint.collisionBones.AddRange(
                ResolveComponents<Transform>(characterRoot, binding.CollisionBoneBindings));

            data2.selectionData = binding.SelectionData?.Clone() ?? new SelectionData();
            data2.preBuildData.enabled = binding.PreBuildEnabled;
            data2.preBuildData.buildId = binding.PreBuildBuildId;
            data2.preBuildData.preBuildScriptableObject = binding.PreBuildScriptableObject;
            data2.preBuildData.uniquePreBuildData = binding.UniquePreBuildData;

            cloth.SetParameterChange();
            EditorUtility.SetDirty(cloth.gameObject);
            EditorUtility.SetDirty(cloth.transform);
            EditorUtility.SetDirty(cloth);
        }

        static IEnumerable<TComponent> ResolveComponents<TComponent>(
            Transform characterRoot,
            IReadOnlyList<TransformPathBinding> bindings)
            where TComponent : Component
        {
            foreach (var binding in bindings)
            {
                if (TryResolveComponent(characterRoot, binding, out TComponent component))
                    yield return component;
            }
        }

        static IEnumerable<ColliderComponent> ResolveColliders(
            Transform characterRoot,
            IReadOnlyList<TransformPathBinding> bindings,
            IReadOnlyDictionary<string, ColliderComponent> colliderLookup)
        {
            foreach (var binding in bindings)
            {
                if (TryResolveComponent(characterRoot, binding, out ColliderComponent collider))
                {
                    yield return collider;
                    continue;
                }

                if (!string.IsNullOrEmpty(binding.ObjectName) &&
                    colliderLookup.TryGetValue(binding.ObjectName, out collider) &&
                    collider)
                {
                    yield return collider;
                }
            }
        }

        static ColliderComponent ResolveOrCreateCollider(
            Transform characterRoot,
            MagicaCloth2ColliderBinding binding)
        {
            if (TryResolveComponent(characterRoot, binding.ComponentBinding, out ColliderComponent collider))
                return collider;

            var type = binding.GetColliderType();
            if (!typeof(ColliderComponent).IsAssignableFrom(type) || type.IsAbstract)
                type = typeof(MagicaCapsuleCollider);

            var componentTransform = ResolveExactTransform(characterRoot, binding.ComponentBinding);
            if (componentTransform)
                return EnsureColliderComponent(componentTransform.gameObject, type);

            var parent = ResolveParentTransform(characterRoot, binding.ParentBinding, binding.ComponentBinding);
            if (parent == null)
                return null;

            var objectName = string.IsNullOrEmpty(binding.ManagedId) ? binding.DisplayName : binding.ManagedId;
            var child = parent.Find(objectName);
            GameObject go;
            if (child)
            {
                go = child.gameObject;
            }
            else
            {
                go = new GameObject(objectName);
                Undo.RegisterCreatedObjectUndo(go, UndoRestore);
                go.transform.SetParent(parent, false);
            }

            return EnsureColliderComponent(go, type);
        }

        static ColliderComponent EnsureColliderComponent(GameObject go, Type type)
        {
            var collider = go.GetComponent(type) as ColliderComponent;
            return collider ? collider : Undo.AddComponent(go, type) as ColliderComponent;
        }

        static Transform ResolveExactTransform(Transform characterRoot, TransformPathBinding binding)
        {
            if (characterRoot == null || binding == null)
                return null;

            return string.IsNullOrEmpty(binding.RelativePath)
                ? characterRoot
                : characterRoot.Find(binding.RelativePath);
        }

        static Transform ResolveOrCreateTransformPath(Transform characterRoot, TransformPathBinding binding)
        {
            if (characterRoot == null || binding == null)
                return null;

            if (string.IsNullOrEmpty(binding.RelativePath))
                return characterRoot;

            var current = characterRoot;
            var segments = binding.RelativePath.Split('/');
            foreach (var segment in segments)
            {
                if (string.IsNullOrEmpty(segment))
                    continue;

                var child = current.Find(segment);
                if (child == null)
                {
                    var go = new GameObject(segment);
                    Undo.RegisterCreatedObjectUndo(go, UndoRestore);
                    go.transform.SetParent(current, false);
                    child = go.transform;
                }

                current = child;
            }

            return current;
        }

        static Transform ResolveParentTransform(
            Transform characterRoot,
            TransformPathBinding parentBinding,
            TransformPathBinding componentBinding)
        {
            var parentResult = Resolve(characterRoot, parentBinding);
            if ((parentResult.Status == TransformPathResolveStatus.Exact ||
                parentResult.Status == TransformPathResolveStatus.Fallback) &&
                parentResult.Transform)
            {
                return parentResult.Transform;
            }

            if (characterRoot == null || componentBinding == null)
                return null;

            var path = componentBinding.RelativePath;
            if (string.IsNullOrEmpty(path))
                return characterRoot;

            var slash = path.LastIndexOf('/');
            if (slash < 0)
                return characterRoot;

            var parentPath = path.Substring(0, slash);
            return string.IsNullOrEmpty(parentPath) ? characterRoot : characterRoot.Find(parentPath);
        }

        static string GetBindingObjectName(string displayName, TransformPathBinding binding)
        {
            if (binding != null && !string.IsNullOrEmpty(binding.ObjectName))
                return binding.ObjectName;

            return string.IsNullOrEmpty(displayName) ? "MagicaCloth" : displayName;
        }

        static void ApplyColliderBinding(
            Transform characterRoot,
            ColliderComponent collider,
            MagicaCloth2ColliderBinding binding)
        {
            Undo.RecordObject(collider.gameObject, UndoRestore);
            Undo.RecordObject(collider.transform, UndoRestore);
            Undo.RecordObject(collider, UndoRestore);

            collider.gameObject.SetActive(binding.Active);
            collider.transform.localPosition = binding.LocalPosition;
            collider.transform.localEulerAngles = binding.LocalEulerAngles;
            collider.transform.localScale = binding.LocalScale == Vector3.zero ? Vector3.one : binding.LocalScale;
            collider.center = binding.Center;
            collider.SetSize(binding.Size);
            collider.symmetryMode = binding.SymmetryMode;
            collider.symmetryTarget = Resolve(characterRoot, binding.SymmetryTargetBinding).Transform;

            if (collider is MagicaCapsuleCollider capsule)
            {
                capsule.direction = binding.CapsuleDirection;
                capsule.reverseDirection = binding.CapsuleReverseDirection;
                capsule.radiusSeparation = binding.CapsuleRadiusSeparation;
                capsule.alignedOnCenter = binding.CapsuleAlignedOnCenter;
            }

            collider.DataValidate();
            EditorUtility.SetDirty(collider);
        }

        static void EnsurePreBuildAsset(MagicaCloth cloth, MagicaCloth2BindingMap map)
        {
            var preBuildData = cloth.GetSerializeData2().preBuildData;
            if (string.IsNullOrEmpty(preBuildData.buildId))
                preBuildData.buildId = PreBuildSerializeData.GenerateBuildID();

            if (preBuildData.preBuildScriptableObject != null)
                return;

            var folder = GetDefaultAssetFolder(cloth.transform);
            var mapPath = map ? AssetDatabase.GetAssetPath(map) : null;
            if (!string.IsNullOrEmpty(mapPath))
                folder = Path.GetDirectoryName(mapPath)?.Replace("\\", "/") ?? folder;

            var path = AssetDatabase.GenerateUniqueAssetPath(
                Path.Combine(folder, $"MagicaPreBuild_{cloth.name}_{preBuildData.buildId}.asset").Replace("\\", "/"));
            var asset = ScriptableObject.CreateInstance<PreBuildScriptableObject>();
            AssetDatabase.CreateAsset(asset, path);
            preBuildData.preBuildScriptableObject = asset;
        }

        static string GetDefaultAssetFolder(Transform transform)
        {
            var folder = "Assets";
            var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
            var path = source ? AssetDatabase.GetAssetPath(source) : AssetDatabase.GetAssetPath(transform.gameObject);
            if (!string.IsNullOrEmpty(path))
            {
                if (AssetDatabase.IsValidFolder(path))
                    folder = path;
                else
                    folder = Path.GetDirectoryName(path)?.Replace("\\", "/") ?? folder;
            }

            return folder;
        }

        static string SanitizeFileName(string value)
        {
            foreach (var invalid in Path.GetInvalidFileNameChars())
                value = value.Replace(invalid, '_');

            return string.IsNullOrEmpty(value) ? "Character" : value;
        }

        static void AddBone(Animator animator, ICollection<Transform> bones, HumanBodyBones bone)
        {
            var transform = animator.GetBoneTransform(bone);
            if (transform != null && !bones.Contains(transform))
                bones.Add(transform);
        }

        static ColliderComponent FindSymmetryCollider(
            Transform characterRoot,
            Transform targetParent,
            ColliderComponent source,
            string targetName)
        {
            var sourceType = source.GetType();
            var direct = targetParent.Find(targetName);
            if (direct)
            {
                var directCollider = direct.GetComponent(sourceType) as ColliderComponent;
                if (directCollider)
                    return directCollider;
            }

            direct = targetParent.Find(source.name);
            if (direct)
            {
                var directCollider = direct.GetComponent(sourceType) as ColliderComponent;
                if (directCollider)
                    return directCollider;
            }

            foreach (var candidate in targetParent.GetComponentsInChildren<ColliderComponent>(true))
            {
                if (candidate && candidate.GetType() == sourceType &&
                    (candidate.name == targetName || candidate.name == source.name))
                    return candidate;
            }

            foreach (var candidate in characterRoot.GetComponentsInChildren<ColliderComponent>(true))
            {
                if (candidate && candidate.GetType() == sourceType && candidate.name == targetName)
                    return candidate;
            }

            return null;
        }

        static ColliderComponent CreateSymmetryCollider(
            Transform targetParent,
            ColliderComponent source,
            string targetName)
        {
            var go = new GameObject(string.IsNullOrEmpty(targetName) ? source.name : targetName);
            Undo.RegisterCreatedObjectUndo(go, UndoCopySymmetry);
            go.transform.SetParent(targetParent, false);
            go.transform.localPosition = source.transform.localPosition;
            go.transform.localRotation = source.transform.localRotation;
            go.transform.localScale = source.transform.localScale;
            return Undo.AddComponent(go, source.GetType()) as ColliderComponent;
        }

        static void CopyColliderValues(
            ColliderComponent source,
            ColliderComponent target,
            Transform characterRoot,
            Animator animator)
        {
            Undo.RecordObject(target.gameObject, UndoCopySymmetry);
            Undo.RecordObject(target.transform, UndoCopySymmetry);
            Undo.RecordObject(target, UndoCopySymmetry);

            target.gameObject.SetActive(source.gameObject.activeSelf);
            target.transform.localPosition = source.transform.localPosition;
            target.transform.localRotation = source.transform.localRotation;
            target.transform.localScale = source.transform.localScale;

            target.center = source.center;
            target.SetSize(source.GetSize());
            target.symmetryMode = source.symmetryMode;
            target.symmetryTarget = FindMirrorTransform(characterRoot, animator, source.symmetryTarget);

            if (source is MagicaCapsuleCollider sourceCapsule &&
                target is MagicaCapsuleCollider targetCapsule)
            {
                targetCapsule.direction = sourceCapsule.direction;
                targetCapsule.reverseDirection = sourceCapsule.reverseDirection;
                targetCapsule.radiusSeparation = sourceCapsule.radiusSeparation;
                targetCapsule.alignedOnCenter = sourceCapsule.alignedOnCenter;
            }

            target.DataValidate();
            EditorUtility.SetDirty(target);
        }

        static Transform FindSymmetryParent(
            Transform characterRoot,
            Animator animator,
            ColliderComponent source)
        {
            if (source.symmetryTarget)
                return source.symmetryTarget;

            var parent = source.transform.parent;
            var mirrored = FindMirrorTransform(characterRoot, animator, parent);
            if (mirrored)
                return mirrored;

            return FindMirrorTransform(characterRoot, animator, source.transform);
        }

        static Transform FindMirrorTransform(Transform characterRoot, Animator animator, Transform source)
        {
            if (source == null)
                return null;

            if (animator && animator.isHuman)
            {
                var humanoidMirror = FindMirrorHumanoidTransform(animator, source);
                if (humanoidMirror)
                    return humanoidMirror;
            }

            if (characterRoot == null)
                return null;

            try
            {
                var path = TransformPathBindingResolver.GetRelativePath(characterRoot, source);
                var mirroredPath = SwapSideName(path);
                if (mirroredPath != path)
                    return string.IsNullOrEmpty(mirroredPath) ? characterRoot : characterRoot.Find(mirroredPath);
            }
            catch (ArgumentException)
            {
            }

            return null;
        }

        static Transform FindMirrorHumanoidTransform(Animator animator, Transform source)
        {
            Transform best = null;
            var bestDistance = int.MaxValue;

            foreach (var pair in HumanMirrorBonePairs)
            {
                TryUseMirrorBone(animator, source, pair.Left, pair.Right, ref best, ref bestDistance);
                TryUseMirrorBone(animator, source, pair.Right, pair.Left, ref best, ref bestDistance);
            }

            return best;
        }

        static void TryUseMirrorBone(
            Animator animator,
            Transform source,
            HumanBodyBones sourceBone,
            HumanBodyBones targetBone,
            ref Transform best,
            ref int bestDistance)
        {
            var sourceBoneTransform = animator.GetBoneTransform(sourceBone);
            var targetBoneTransform = animator.GetBoneTransform(targetBone);
            if (sourceBoneTransform == null || targetBoneTransform == null)
                return;

            var distance = GetAncestorDistance(source, sourceBoneTransform);
            if (distance < 0 || distance >= bestDistance)
                return;

            best = targetBoneTransform;
            bestDistance = distance;
        }

        static int GetAncestorDistance(Transform source, Transform ancestor)
        {
            var distance = 0;
            var current = source;
            while (current != null)
            {
                if (current == ancestor)
                    return distance;

                current = current.parent;
                distance++;
            }

            return -1;
        }

        // Mirrors a name by the first side marker that matches (Left/Right, _L_/_R_, .L/.R, ...).
        // Only one pair is applied; names carrying both side markers are not supported.
        static string SwapSideName(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;

            var replacements = new[]
            {
                ("Left", "Right"),
                ("Right", "Left"),
                ("left", "right"),
                ("right", "left"),
                ("_L_", "_R_"),
                ("_R_", "_L_"),
                ("_L.", "_R."),
                ("_R.", "_L."),
                (".L", ".R"),
                (".R", ".L"),
                ("-L-", "-R-"),
                ("-R-", "-L-")
            };

            foreach (var replacement in replacements)
            {
                if (value.Contains(replacement.Item1))
                    return value.Replace(replacement.Item1, replacement.Item2);
            }

            return value;
        }
    }
}
