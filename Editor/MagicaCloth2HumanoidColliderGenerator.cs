using System.Collections.Generic;
using MagicaCloth2;
using UnityEditor;
using UnityEngine;

namespace EasyMC2Helper.Editor
{
    /// <summary>Collider shape generated for a humanoid body part.</summary>
    public enum MagicaCloth2HumanoidColliderShape
    {
        Sphere = 0,
        Capsule = 1
    }

    /// <summary>
    /// Settings for <see cref="MagicaCloth2HumanoidColliderGenerator"/>. Radius multipliers are
    /// fractions of the bone segment length; MinimumRadius is an absolute floor in meters.
    /// </summary>
    public sealed class MagicaCloth2HumanoidColliderSettings
    {
        public bool IncludeFingers;
        public bool OverwriteExisting = true;
        public float CapsuleRadiusMultiplier = 0.12f;
        public float SphereRadiusMultiplier = 0.18f;
        public float LengthMultiplier = 1.0f;
        public float MinimumRadius = 0.015f;
        public MagicaCloth2HumanoidColliderShape TorsoShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape HeadShape = MagicaCloth2HumanoidColliderShape.Sphere;
        public MagicaCloth2HumanoidColliderShape UpperArmShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape LowerArmShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape HandShape = MagicaCloth2HumanoidColliderShape.Sphere;
        public MagicaCloth2HumanoidColliderShape UpperLegShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape LowerLegShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape FootShape = MagicaCloth2HumanoidColliderShape.Sphere;
        public MagicaCloth2HumanoidColliderShape FingerShape = MagicaCloth2HumanoidColliderShape.Capsule;
    }

    /// <summary>
    /// Generates MagicaCloth colliders on a humanoid skeleton: capsules between bone pairs,
    /// spheres on end bones. Generated objects are children of their bone, named with the
    /// MC2H_ prefix so later runs can find and update them.
    /// </summary>
    public static class MagicaCloth2HumanoidColliderGenerator
    {
        const string NamePrefix = "MC2H_";

        /// <summary>Creates or updates colliders for the animator's humanoid bones. Returns the touched colliders.</summary>
        public static List<ColliderComponent> Generate(
            Animator animator,
            MagicaCloth2HumanoidColliderSettings settings)
        {
            var createdOrUpdated = new List<ColliderComponent>();
            if (animator == null || !animator.isHuman)
                return createdOrUpdated;

            if (settings == null)
                settings = new MagicaCloth2HumanoidColliderSettings();

            AddSegment(animator, HumanBodyBones.Hips, HumanBodyBones.Spine, "Hips_Spine", settings.TorsoShape, settings, createdOrUpdated);
            AddSegment(animator, HumanBodyBones.Spine, FirstAvailable(animator, HumanBodyBones.Chest, HumanBodyBones.UpperChest), "Spine_Chest", settings.TorsoShape, settings, createdOrUpdated);
            AddSegment(animator, FirstAvailable(animator, HumanBodyBones.Chest, HumanBodyBones.UpperChest), HumanBodyBones.Neck, "Chest_Neck", settings.TorsoShape, settings, createdOrUpdated);
            AddBoneShape(animator, HumanBodyBones.Head, HumanBodyBones.Neck, "Head", settings.HeadShape, settings, createdOrUpdated);

            AddSegment(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "Left_UpperArm", settings.UpperArmShape, settings, createdOrUpdated);
            AddSegment(animator, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "Left_LowerArm", settings.LowerArmShape, settings, createdOrUpdated);
            AddBoneShape(animator, HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, "Left_Hand", settings.HandShape, settings, createdOrUpdated);
            AddSegment(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "Right_UpperArm", settings.UpperArmShape, settings, createdOrUpdated);
            AddSegment(animator, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "Right_LowerArm", settings.LowerArmShape, settings, createdOrUpdated);
            AddBoneShape(animator, HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, "Right_Hand", settings.HandShape, settings, createdOrUpdated);

            AddSegment(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "Left_UpperLeg", settings.UpperLegShape, settings, createdOrUpdated);
            AddSegment(animator, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "Left_LowerLeg", settings.LowerLegShape, settings, createdOrUpdated);
            AddBoneShape(animator, HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg, "Left_Foot", settings.FootShape, settings, createdOrUpdated);
            AddSegment(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, "Right_UpperLeg", settings.UpperLegShape, settings, createdOrUpdated);
            AddSegment(animator, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "Right_LowerLeg", settings.LowerLegShape, settings, createdOrUpdated);
            AddBoneShape(animator, HumanBodyBones.RightFoot, HumanBodyBones.RightLowerLeg, "Right_Foot", settings.FootShape, settings, createdOrUpdated);

            if (settings.IncludeFingers)
                AddFingerColliders(animator, settings, createdOrUpdated);

            return createdOrUpdated;
        }

        static void AddFingerColliders(
            Animator animator,
            MagicaCloth2HumanoidColliderSettings settings,
            List<ColliderComponent> output)
        {
            AddFinger(animator, HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal, "Left_Thumb", settings, output);
            AddFinger(animator, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal, "Left_Index", settings, output);
            AddFinger(animator, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal, "Left_Middle", settings, output);
            AddFinger(animator, HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal, "Left_Ring", settings, output);
            AddFinger(animator, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal, "Left_Little", settings, output);

            AddFinger(animator, HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal, "Right_Thumb", settings, output);
            AddFinger(animator, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal, "Right_Index", settings, output);
            AddFinger(animator, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal, "Right_Middle", settings, output);
            AddFinger(animator, HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal, "Right_Ring", settings, output);
            AddFinger(animator, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal, "Right_Little", settings, output);
        }

        static void AddFinger(
            Animator animator,
            HumanBodyBones proximal,
            HumanBodyBones intermediate,
            HumanBodyBones distal,
            string label,
            MagicaCloth2HumanoidColliderSettings settings,
            List<ColliderComponent> output)
        {
            AddSegment(animator, proximal, intermediate, $"{label}_Proximal", settings.FingerShape, settings, output, 0.55f);
            AddSegment(animator, intermediate, distal, $"{label}_Intermediate", settings.FingerShape, settings, output, 0.55f);
        }

        static void AddSegment(
            Animator animator,
            HumanBodyBones start,
            HumanBodyBones end,
            string label,
            MagicaCloth2HumanoidColliderShape shape,
            MagicaCloth2HumanoidColliderSettings settings,
            List<ColliderComponent> output,
            float radiusScale = 1.0f)
        {
            switch (shape)
            {
                case MagicaCloth2HumanoidColliderShape.Capsule:
                    AddCapsule(animator, start, end, label, settings, output, radiusScale);
                    break;
                case MagicaCloth2HumanoidColliderShape.Sphere:
                    AddSphereBetweenBones(animator, start, end, label, settings, output, radiusScale);
                    break;
            }
        }

        static void AddBoneShape(
            Animator animator,
            HumanBodyBones bone,
            HumanBodyBones referenceBone,
            string label,
            MagicaCloth2HumanoidColliderShape shape,
            MagicaCloth2HumanoidColliderSettings settings,
            List<ColliderComponent> output)
        {
            switch (shape)
            {
                case MagicaCloth2HumanoidColliderShape.Sphere:
                    AddSphere(animator, bone, referenceBone, label, settings, output);
                    break;
                case MagicaCloth2HumanoidColliderShape.Capsule:
                    AddCapsule(animator, bone, referenceBone, label, settings, output);
                    break;
            }
        }

        static void AddCapsule(
            Animator animator,
            HumanBodyBones startBone,
            HumanBodyBones endBone,
            string label,
            MagicaCloth2HumanoidColliderSettings settings,
            List<ColliderComponent> output,
            float radiusScale = 1.0f)
        {
            var start = animator.GetBoneTransform(startBone);
            var end = animator.GetBoneTransform(endBone);
            if (start == null || end == null)
                return;

            var delta = end.position - start.position;
            var length = delta.magnitude * Mathf.Max(0.01f, settings.LengthMultiplier);
            if (length <= 0.0001f)
                return;

            var capsule = EnsureCollider<MagicaCapsuleCollider>(start, $"{NamePrefix}{label}", settings);
            if (capsule == null)
                return;

            var transform = capsule.transform;
            Undo.RecordObject(transform, "Generate Magica Cloth2 Humanoid Colliders");
            Undo.RecordObject(capsule, "Generate Magica Cloth2 Humanoid Colliders");
            transform.position = Vector3.Lerp(start.position, end.position, 0.5f);
            transform.rotation = Quaternion.FromToRotation(Vector3.right, delta.normalized);
            transform.localScale = Vector3.one;

            var radius = Mathf.Max(settings.MinimumRadius, length * settings.CapsuleRadiusMultiplier * radiusScale);
            capsule.center = Vector3.zero;
            capsule.direction = MagicaCapsuleCollider.Direction.X;
            capsule.alignedOnCenter = true;
            capsule.reverseDirection = false;
            capsule.SetSize(radius, radius, length);
            capsule.DataValidate();
            EditorUtility.SetDirty(capsule);
            output.Add(capsule);
        }

        static void AddSphereBetweenBones(
            Animator animator,
            HumanBodyBones startBone,
            HumanBodyBones endBone,
            string label,
            MagicaCloth2HumanoidColliderSettings settings,
            List<ColliderComponent> output,
            float radiusScale = 1.0f)
        {
            var start = animator.GetBoneTransform(startBone);
            var end = animator.GetBoneTransform(endBone);
            if (start == null || end == null)
                return;

            var length = Vector3.Distance(start.position, end.position) * Mathf.Max(0.01f, settings.LengthMultiplier);
            var sphere = EnsureCollider<MagicaSphereCollider>(start, $"{NamePrefix}{label}", settings);
            if (sphere == null)
                return;

            Undo.RecordObject(sphere.transform, "Generate Magica Cloth2 Humanoid Colliders");
            Undo.RecordObject(sphere, "Generate Magica Cloth2 Humanoid Colliders");
            sphere.transform.position = Vector3.Lerp(start.position, end.position, 0.5f);
            sphere.transform.rotation = Quaternion.identity;
            sphere.transform.localScale = Vector3.one;
            sphere.center = Vector3.zero;
            sphere.SetSize(Mathf.Max(settings.MinimumRadius, length * settings.SphereRadiusMultiplier * radiusScale));
            sphere.DataValidate();
            EditorUtility.SetDirty(sphere);
            output.Add(sphere);
        }

        static void AddSphere(
            Animator animator,
            HumanBodyBones bone,
            HumanBodyBones referenceBone,
            string label,
            MagicaCloth2HumanoidColliderSettings settings,
            List<ColliderComponent> output)
        {
            var transform = animator.GetBoneTransform(bone);
            if (transform == null)
                return;

            var reference = animator.GetBoneTransform(referenceBone);
            var distance = reference ? Vector3.Distance(transform.position, reference.position) : 0.1f;
            var sphere = EnsureCollider<MagicaSphereCollider>(transform, $"{NamePrefix}{label}", settings);
            if (sphere == null)
                return;

            Undo.RecordObject(sphere.transform, "Generate Magica Cloth2 Humanoid Colliders");
            Undo.RecordObject(sphere, "Generate Magica Cloth2 Humanoid Colliders");
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localRotation = Quaternion.identity;
            sphere.transform.localScale = Vector3.one;
            sphere.center = Vector3.zero;
            sphere.SetSize(Mathf.Max(settings.MinimumRadius, distance * settings.SphereRadiusMultiplier));
            sphere.DataValidate();
            EditorUtility.SetDirty(sphere);
            output.Add(sphere);
        }

        // Finds or creates the MC2H_ child holder. Returns null when the holder exists and
        // OverwriteExisting is off. A holder carrying a different collider type gets that
        // component destroyed so the shape switch sticks.
        static TCollider EnsureCollider<TCollider>(
            Transform parent,
            string name,
            MagicaCloth2HumanoidColliderSettings settings)
            where TCollider : ColliderComponent
        {
            var child = parent.Find(name);
            if (child != null && !settings.OverwriteExisting)
                return null;

            GameObject go;
            if (child == null)
            {
                go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, "Generate Magica Cloth2 Humanoid Colliders");
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = child.gameObject;
                Undo.RecordObject(go, "Generate Magica Cloth2 Humanoid Colliders");
            }

            var collider = go.GetComponent<TCollider>();
            foreach (var other in go.GetComponents<ColliderComponent>())
            {
                if (!(other is TCollider))
                    Undo.DestroyObjectImmediate(other);
            }

            if (collider == null)
                collider = Undo.AddComponent<TCollider>(go);

            return collider;
        }

        static HumanBodyBones FirstAvailable(Animator animator, HumanBodyBones first, HumanBodyBones second)
        {
            return animator.GetBoneTransform(first) ? first : second;
        }
    }
}
