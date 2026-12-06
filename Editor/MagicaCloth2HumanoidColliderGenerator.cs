using System.Collections.Generic;
using System.Runtime.CompilerServices;
using MagicaCloth2;
using UnityEditor;
using UnityEngine;

[assembly: InternalsVisibleTo("EasyMC2Helper.Tests")]

namespace EasyMC2Helper.Editor
{
    /// <summary>Collider shape generated for a humanoid body part.</summary>
    public enum MagicaCloth2HumanoidColliderShape
    {
        Sphere = 0,
        Capsule = 1
    }

    /// <summary>
    /// Settings for <see cref="MagicaCloth2HumanoidColliderGenerator"/>. MinimumRadius is an absolute floor in meters.
    /// </summary>
    public sealed class MagicaCloth2HumanoidColliderSettings
    {
        public bool IncludeFingers;
        public bool OverwriteExisting = true;
        public float MinimumRadius = 0.015f;
        public MagicaCloth2HumanoidColliderShape TorsoShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape HeadShape = MagicaCloth2HumanoidColliderShape.Sphere;
        public MagicaCloth2HumanoidColliderShape UpperArmShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape LowerArmShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape HandShape = MagicaCloth2HumanoidColliderShape.Sphere;
        public MagicaCloth2HumanoidColliderShape UpperLegShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape LowerLegShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape FootShape = MagicaCloth2HumanoidColliderShape.Capsule;
        public MagicaCloth2HumanoidColliderShape FingerShape = MagicaCloth2HumanoidColliderShape.Capsule;
    }

    /// <summary>
    /// Generates MagicaCloth colliders on a humanoid skeleton, fitted to the enabled skinned meshes under the
    /// animator: capsules between bone pairs, spheres or capsules on end bones. Each collider wraps the vertices
    /// whose dominant skin weight is on its bone. A bone without such vertices gets a size proportional to its
    /// bone length. Generated objects are children of their bone, named with the MC2H_ prefix so later runs can
    /// find and update them. Sizes are in bone-local units because MagicaCloth scales them by the lossy scale.
    /// </summary>
    public static class MagicaCloth2HumanoidColliderGenerator
    {
        const string NamePrefix = "MC2H_";
        const string UndoName = "Generate Magica Cloth2 Humanoid Colliders";
        const int MinFitPoints = 8;
        const float DominantWeight = 0.5f;
        const float ExtentPercentile = 0.025f;
        const float RadiusPercentile = 0.9f;
        // A body axis replaces the bone axis only when it encloses the vertices in clearly less volume.
        internal const float BodyAxisVolumeRatio = 0.75f;
        const float FallbackCapsuleRadius = 0.12f;
        const float FallbackSphereRadius = 0.18f;
        const float FingerFallbackRadiusScale = 0.55f;
        const float Epsilon = 0.000001f;
        // Hair must not define head volume.
        static readonly string[] ExcludedMeshKeywords = { "hair" };

        /// <summary>Creates or updates colliders for the animator's humanoid bones. Returns the touched colliders.</summary>
        public static List<ColliderComponent> Generate(
            Animator animator,
            MagicaCloth2HumanoidColliderSettings settings)
        {
            var output = new List<ColliderComponent>();
            if (animator == null || !animator.isHuman)
                return output;

            settings ??= new MagicaCloth2HumanoidColliderSettings();
            var run = new Run(animator, settings, output);
            var chest = run.FirstAvailable(HumanBodyBones.Chest, HumanBodyBones.UpperChest);

            // Torso ends meet the legs and neck, which are much thinner than a torso radius.
            run.Segment(HumanBodyBones.Hips, HumanBodyBones.Spine, "Hips_Spine", settings.TorsoShape, jointEnds: false);
            run.Segment(HumanBodyBones.Spine, chest, "Spine_Chest", settings.TorsoShape, jointEnds: false);
            run.Segment(chest, HumanBodyBones.Neck, "Chest_Neck", settings.TorsoShape, jointEnds: false);
            run.EndBone(HumanBodyBones.Head, HumanBodyBones.Neck, "Head", settings.HeadShape);

            run.Segment(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "Left_UpperArm", settings.UpperArmShape);
            run.Segment(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "Left_LowerArm", settings.LowerArmShape);
            run.EndBone(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, "Left_Hand", settings.HandShape);
            run.Segment(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "Right_UpperArm", settings.UpperArmShape);
            run.Segment(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "Right_LowerArm", settings.LowerArmShape);
            run.EndBone(HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, "Right_Hand", settings.HandShape);

            run.Segment(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "Left_UpperLeg", settings.UpperLegShape);
            run.Segment(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "Left_LowerLeg", settings.LowerLegShape);
            run.EndBone(HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg, "Left_Foot", settings.FootShape);
            run.Segment(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, "Right_UpperLeg", settings.UpperLegShape);
            run.Segment(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "Right_LowerLeg", settings.LowerLegShape);
            run.EndBone(HumanBodyBones.RightFoot, HumanBodyBones.RightLowerLeg, "Right_Foot", settings.FootShape);

            if (settings.IncludeFingers)
            {
                run.Finger(HumanBodyBones.LeftThumbProximal, "Left_Thumb");
                run.Finger(HumanBodyBones.LeftIndexProximal, "Left_Index");
                run.Finger(HumanBodyBones.LeftMiddleProximal, "Left_Middle");
                run.Finger(HumanBodyBones.LeftRingProximal, "Left_Ring");
                run.Finger(HumanBodyBones.LeftLittleProximal, "Left_Little");

                run.Finger(HumanBodyBones.RightThumbProximal, "Right_Thumb");
                run.Finger(HumanBodyBones.RightIndexProximal, "Right_Index");
                run.Finger(HumanBodyBones.RightMiddleProximal, "Right_Middle");
                run.Finger(HumanBodyBones.RightRingProximal, "Right_Ring");
                run.Finger(HumanBodyBones.RightLittleProximal, "Right_Little");
            }

            return output;
        }

        sealed class Run
        {
            readonly Animator animator;
            readonly MagicaCloth2HumanoidColliderSettings settings;
            readonly List<ColliderComponent> output;
            readonly Dictionary<Transform, List<Vector3>> skinPoints;

            public Run(Animator animator, MagicaCloth2HumanoidColliderSettings settings, List<ColliderComponent> output)
            {
                this.animator = animator;
                this.settings = settings;
                this.output = output;
                skinPoints = CollectSkinPoints(animator);
            }

            public HumanBodyBones FirstAvailable(HumanBodyBones first, HumanBodyBones second)
            {
                return animator.GetBoneTransform(first) ? first : second;
            }

            // HumanBodyBones lists each finger as proximal, intermediate, distal.
            public void Finger(HumanBodyBones proximal, string label)
            {
                Segment(proximal, proximal + 1, $"{label}_Proximal", settings.FingerShape, FingerFallbackRadiusScale);
                Segment(proximal + 1, proximal + 2, $"{label}_Intermediate", settings.FingerShape, FingerFallbackRadiusScale);
            }

            public void Segment(
                HumanBodyBones startBone,
                HumanBodyBones endBone,
                string label,
                MagicaCloth2HumanoidColliderShape shape,
                float fallbackRadiusScale = 1f,
                bool jointEnds = true)
            {
                var start = animator.GetBoneTransform(startBone);
                var end = animator.GetBoneTransform(endBone);
                if (start == null || end == null)
                    return;

                var toEnd = start.InverseTransformPoint(end.position);
                var boneLength = toEnd.magnitude;
                if (boneLength <= Epsilon)
                    return;

                var boneAxis = toEnd / boneLength;
                var points = PointsFor(start, end);
                if (shape == MagicaCloth2HumanoidColliderShape.Sphere)
                {
                    if (points.Count >= MinFitPoints)
                    {
                        FitSphere(points, out var center, out var radius);
                        ApplySphere(start, label, center, radius);
                    }
                    else
                    {
                        ApplySphere(start, label, boneAxis * (boneLength * 0.5f), boneLength * FallbackSphereRadius * fallbackRadiusScale);
                    }
                    return;
                }

                if (!TryFitCapsule(start, points, boneAxis, jointEnds, out var fit))
                {
                    var radius = boneLength * FallbackCapsuleRadius * fallbackRadiusScale;
                    fit = new CapsuleFit
                    {
                        Center = boneAxis * (boneLength * 0.5f),
                        Axis = boneAxis,
                        Length = boneLength,
                        LowRadius = radius,
                        HighRadius = radius
                    };
                }
                ApplyCapsule(start, label, fit);
            }

            public void EndBone(
                HumanBodyBones boneId,
                HumanBodyBones referenceId,
                string label,
                MagicaCloth2HumanoidColliderShape shape)
            {
                var bone = animator.GetBoneTransform(boneId);
                if (bone == null)
                    return;

                var reference = animator.GetBoneTransform(referenceId);
                var fromReference = reference ? -bone.InverseTransformPoint(reference.position) : Vector3.zero;
                var referenceLength = fromReference.magnitude;
                var outward = referenceLength > Epsilon
                    ? fromReference / referenceLength
                    : bone.InverseTransformDirection(animator.transform.up);
                if (referenceLength <= Epsilon)
                    referenceLength = 0.1f / LocalScale(bone);

                var points = PointsFor(bone, null);
                var fallbackRadius = referenceLength * FallbackSphereRadius;
                if (shape == MagicaCloth2HumanoidColliderShape.Sphere)
                {
                    if (points.Count >= MinFitPoints)
                    {
                        FitSphere(points, out var center, out var radius);
                        ApplySphere(bone, label, center, radius);
                    }
                    else
                    {
                        ApplySphere(bone, label, Vector3.zero, fallbackRadius);
                    }
                    return;
                }

                if (!TryFitCapsule(bone, points, outward, false, out var fit))
                {
                    fit = new CapsuleFit
                    {
                        Center = Vector3.zero,
                        Axis = outward,
                        Length = fallbackRadius * 2f,
                        LowRadius = fallbackRadius,
                        HighRadius = fallbackRadius
                    };
                }
                ApplyCapsule(bone, label, fit);
            }

            // Fits along the given axis, then along the body's right, up and forward axes, and keeps the
            // smallest capsule. jointEnds puts the end sphere centers on the vertex extent, so capsules of
            // neighboring bones overlap at the joint instead of tapering to a notch.
            bool TryFitCapsule(Transform owner, List<Vector3> points, Vector3 axis, bool jointEnds, out CapsuleFit best)
            {
                best = default;
                if (points.Count < MinFitPoints)
                    return false;

                best = FitCapsule(points, axis);
                var bestVolume = best.Volume * BodyAxisVolumeRatio;
                var body = animator.transform;
                foreach (var bodyAxis in new[] { body.right, body.up, body.forward })
                {
                    var fit = FitCapsule(points, owner.InverseTransformDirection(bodyAxis));
                    if (fit.Volume < bestVolume)
                    {
                        best = fit;
                        bestVolume = fit.Volume;
                        jointEnds = false;
                    }
                }

                if (jointEnds)
                {
                    best.Center += best.Axis * ((best.HighRadius - best.LowRadius) * 0.5f);
                    best.Length += best.LowRadius + best.HighRadius;
                }
                return true;
            }

            // Skin points of the owner bone plus any humanoid bone between it and the segment end
            // (UpperChest inside the Chest_Neck segment), in owner-local space.
            List<Vector3> PointsFor(Transform owner, Transform end)
            {
                var result = new List<Vector3>();
                AddPoints(owner, owner, result);
                if (end != null && end.IsChildOf(owner))
                {
                    for (var bone = end.parent; bone != owner; bone = bone.parent)
                        AddPoints(bone, owner, result);
                }
                return result;
            }

            void AddPoints(Transform bone, Transform owner, List<Vector3> result)
            {
                if (!skinPoints.TryGetValue(bone, out var points))
                    return;

                if (bone == owner)
                {
                    result.AddRange(points);
                    return;
                }

                var toOwner = owner.worldToLocalMatrix * bone.localToWorldMatrix;
                foreach (var point in points)
                    result.Add(toOwner.MultiplyPoint3x4(point));
            }

            void ApplyCapsule(Transform parent, string label, CapsuleFit fit)
            {
                var capsule = EnsureCollider<MagicaCapsuleCollider>(parent, $"{NamePrefix}{label}");
                if (capsule == null)
                    return;

                var minRadius = settings.MinimumRadius / LocalScale(parent);
                var transform = capsule.transform;
                Undo.RecordObject(transform, UndoName);
                Undo.RecordObject(capsule, UndoName);
                transform.localPosition = fit.Center;
                transform.localRotation = Quaternion.FromToRotation(Vector3.right, fit.Axis);
                transform.localScale = Vector3.one;
                capsule.center = Vector3.zero;
                capsule.direction = MagicaCapsuleCollider.Direction.X;
                capsule.alignedOnCenter = true;
                capsule.reverseDirection = false;
                // MagicaCloth puts the start radius on the +X end.
                capsule.SetSize(Mathf.Max(minRadius, fit.HighRadius), Mathf.Max(minRadius, fit.LowRadius), fit.Length);
                capsule.DataValidate();
                EditorUtility.SetDirty(capsule);
                output.Add(capsule);
            }

            void ApplySphere(Transform parent, string label, Vector3 center, float radius)
            {
                var sphere = EnsureCollider<MagicaSphereCollider>(parent, $"{NamePrefix}{label}");
                if (sphere == null)
                    return;

                Undo.RecordObject(sphere.transform, UndoName);
                Undo.RecordObject(sphere, UndoName);
                sphere.transform.localPosition = center;
                sphere.transform.localRotation = Quaternion.identity;
                sphere.transform.localScale = Vector3.one;
                sphere.center = Vector3.zero;
                sphere.SetSize(Mathf.Max(settings.MinimumRadius / LocalScale(parent), radius));
                sphere.DataValidate();
                EditorUtility.SetDirty(sphere);
                output.Add(sphere);
            }

            // Finds or creates the MC2H_ child holder. Returns null when the holder exists and
            // OverwriteExisting is off. A holder carrying a different collider type gets that
            // component destroyed so the shape switch sticks.
            TCollider EnsureCollider<TCollider>(Transform parent, string name)
                where TCollider : ColliderComponent
            {
                var child = parent.Find(name);
                if (child != null && !settings.OverwriteExisting)
                    return null;

                GameObject go;
                if (child == null)
                {
                    go = new GameObject(name);
                    Undo.RegisterCreatedObjectUndo(go, UndoName);
                    go.transform.SetParent(parent, false);
                }
                else
                {
                    go = child.gameObject;
                    Undo.RecordObject(go, UndoName);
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
        }

        // Bone-local positions of skin vertices, keyed by the humanoid bone that carries their dominant
        // weight. Skips disabled renderers, MeshCloth source meshes and hair meshes. Vertices dominated by
        // non-humanoid bones (twist, sleeve, skirt chains) are dropped, so cloth bones never inflate the body.
        static Dictionary<Transform, List<Vector3>> CollectSkinPoints(Animator animator)
        {
            var points = new Dictionary<Transform, List<Vector3>>();
            for (var bone = HumanBodyBones.Hips; bone < HumanBodyBones.LastBone; bone++)
            {
                var transform = animator.GetBoneTransform(bone);
                if (transform != null && !points.ContainsKey(transform))
                    points.Add(transform, new List<Vector3>());
            }

            var clothMeshes = new HashSet<Renderer>();
            foreach (var cloth in animator.GetComponentsInChildren<MagicaCloth>(true))
            {
                if (cloth.SerializeData.clothType == ClothProcess.ClothType.MeshCloth)
                    clothMeshes.UnionWith(cloth.SerializeData.sourceRenderers);
            }

            foreach (var renderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = renderer.sharedMesh;
                if (!renderer.enabled || mesh == null || clothMeshes.Contains(renderer) ||
                    HasExcludedKeyword(renderer.name) || HasExcludedKeyword(mesh.name))
                    continue;

                var bones = renderer.bones;
                var bindposes = mesh.bindposes;
                var vertices = mesh.vertices;
                var weights = mesh.boneWeights;
                if (bones.Length != bindposes.Length || weights.Length != vertices.Length)
                    continue;

                for (var i = 0; i < vertices.Length; i++)
                {
                    var boneIndex = DominantBoneIndex(weights[i]);
                    if (boneIndex < 0 || boneIndex >= bones.Length || bones[boneIndex] == null ||
                        !points.TryGetValue(bones[boneIndex], out var list))
                        continue;

                    list.Add(bindposes[boneIndex].MultiplyPoint3x4(vertices[i]));
                }
            }

            return points;
        }

        static int DominantBoneIndex(BoneWeight weight)
        {
            var index = weight.boneIndex0;
            var value = weight.weight0;
            if (weight.weight1 > value) { index = weight.boneIndex1; value = weight.weight1; }
            if (weight.weight2 > value) { index = weight.boneIndex2; value = weight.weight2; }
            if (weight.weight3 > value) { index = weight.boneIndex3; value = weight.weight3; }
            return value >= DominantWeight ? index : -1;
        }

        static bool HasExcludedKeyword(string name)
        {
            foreach (var keyword in ExcludedMeshKeywords)
            {
                if (name.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        static float LocalScale(Transform transform)
        {
            var scale = Mathf.Abs(transform.lossyScale.x);
            return scale > Epsilon ? scale : 1f;
        }

        internal struct CapsuleFit
        {
            public Vector3 Center;
            public Vector3 Axis;
            /// <summary>Tip to tip along Axis, as MagicaCloth measures capsule length.</summary>
            public float Length;
            /// <summary>Radius at the -Axis end.</summary>
            public float LowRadius;
            /// <summary>Radius at the +Axis end.</summary>
            public float HighRadius;

            public float Volume
            {
                get
                {
                    var radius = Mathf.Max(LowRadius, HighRadius);
                    return Mathf.PI * radius * radius * (Mathf.Max(0f, Length - 2f * radius) + radius * 4f / 3f);
                }
            }
        }

        // Length spans the 2.5-97.5 percentile of the points along the axis. The center sits mid-range in
        // the cross-section, so a bone near the back of the torso still yields a centered capsule. Radii are
        // the 90th percentile distance from the capsule line, measured per end third for a taper.
        internal static CapsuleFit FitCapsule(List<Vector3> points, Vector3 axis)
        {
            axis = axis.normalized;
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var front = Vector3.Cross(axis, side);
            var along = new List<float>(points.Count);
            var acrossSide = new List<float>(points.Count);
            var acrossFront = new List<float>(points.Count);
            foreach (var point in points)
            {
                along.Add(Vector3.Dot(point, axis));
                acrossSide.Add(Vector3.Dot(point, side));
                acrossFront.Add(Vector3.Dot(point, front));
            }

            PercentileRange(along, out var alongMin, out var alongMax);
            PercentileRange(acrossSide, out var sideMin, out var sideMax);
            PercentileRange(acrossFront, out var frontMin, out var frontMax);
            var sideCenter = (sideMin + sideMax) * 0.5f;
            var frontCenter = (frontMin + frontMax) * 0.5f;

            var third = (alongMax - alongMin) / 3f;
            var radial = new List<float>(points.Count);
            var lowRadial = new List<float>();
            var highRadial = new List<float>();
            for (var i = 0; i < points.Count; i++)
            {
                var distance = new Vector2(acrossSide[i] - sideCenter, acrossFront[i] - frontCenter).magnitude;
                radial.Add(distance);
                if (along[i] <= alongMin + third)
                    lowRadial.Add(distance);
                if (along[i] >= alongMax - third)
                    highRadial.Add(distance);
            }

            var radius = Percentile(radial, RadiusPercentile);
            return new CapsuleFit
            {
                Center = axis * ((alongMin + alongMax) * 0.5f) + side * sideCenter + front * frontCenter,
                Axis = axis,
                Length = alongMax - alongMin,
                LowRadius = lowRadial.Count >= MinFitPoints ? Percentile(lowRadial, RadiusPercentile) : radius,
                HighRadius = highRadial.Count >= MinFitPoints ? Percentile(highRadial, RadiusPercentile) : radius
            };
        }

        // Center is the middle of the 2.5-97.5 percentile box; radius is the 90th percentile distance from it.
        internal static void FitSphere(List<Vector3> points, out Vector3 center, out float radius)
        {
            var xs = new List<float>(points.Count);
            var ys = new List<float>(points.Count);
            var zs = new List<float>(points.Count);
            foreach (var point in points)
            {
                xs.Add(point.x);
                ys.Add(point.y);
                zs.Add(point.z);
            }

            PercentileRange(xs, out var xMin, out var xMax);
            PercentileRange(ys, out var yMin, out var yMax);
            PercentileRange(zs, out var zMin, out var zMax);
            center = new Vector3(xMin + xMax, yMin + yMax, zMin + zMax) * 0.5f;

            var distances = new List<float>(points.Count);
            foreach (var point in points)
                distances.Add(Vector3.Distance(point, center));
            radius = Percentile(distances, RadiusPercentile);
        }

        static void PercentileRange(List<float> values, out float min, out float max)
        {
            var sorted = new List<float>(values);
            min = Percentile(sorted, ExtentPercentile);
            max = Percentile(sorted, 1f - ExtentPercentile);
        }

        // Sorts values in place.
        static float Percentile(List<float> values, float percentile)
        {
            values.Sort();
            var scaled = percentile * (values.Count - 1);
            var lower = Mathf.FloorToInt(scaled);
            var upper = Mathf.Min(lower + 1, values.Count - 1);
            return Mathf.Lerp(values[lower], values[upper], scaled - lower);
        }
    }
}
