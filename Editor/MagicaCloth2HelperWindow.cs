using System.Collections.Generic;
using System.Linq;
using MagicaCloth2;
using EasyMC2Helper;
using UnityEditor;
using UnityEngine;

namespace EasyMC2Helper.Editor
{
    /// <summary>
    /// Main tool window (Tools > Easy MC2 Helper). Tabs: Overview, Bindings, Colliders, Cloth, Prebuild.
    /// </summary>
    public sealed class MagicaCloth2HelperWindow : EditorWindow
    {
        // Single source of truth for control labels and hover tooltips; the manual's UI Reference mirrors these.
        static class Content
        {
            public static readonly GUIContent HumanoidCharacter = new GUIContent(
                "Humanoid Character",
                "Character root to operate on. Collider generation, humanoid bone assignment, and symmetry copy need an Animator rigged as Humanoid.");
            public static readonly GUIContent BindingMap = new GUIContent(
                "Binding Map",
                "Asset that stores a captured cloth setup for this character: MagicaCloth components, colliders, references, reduction settings, and prebuild state.");
            public static readonly GUIContent NewMap = new GUIContent(
                "New",
                "Create a binding map asset for the assigned character and capture the current setup into it.");
            public static readonly GUIContent Scan = new GUIContent(
                "Scan",
                "Re-scan the character for MagicaCloth components, colliders, and renderers.");
            public static readonly GUIContent CaptureMap = new GUIContent(
                "Capture Map",
                "Save the character's current MagicaCloth components, colliders, references, and simulation parameters (same scope as MagicaCloth's own presets) into the binding map, replacing its previous content.");
            public static readonly GUIContent RestoreMap = new GUIContent(
                "Restore Map",
                "Apply the binding map to the character. Missing objects and components are re-created; references are repaired by relative path, falling back to unique object names. Saved simulation parameters overwrite the cloth's current values.");
            public static readonly GUIContent SelectAllColliders = new GUIContent(
                "Select All Colliders",
                "Select every MagicaCloth collider under the character in the Hierarchy.");

            public static readonly GUIContent SelectClothComponents = new GUIContent(
                "Select Cloth Components",
                "Select every MagicaCloth component under the character in the Hierarchy.");
            public static readonly GUIContent SelectColliders = new GUIContent(
                "Select Colliders",
                "Select every MagicaCloth collider under the character in the Hierarchy.");

            public static readonly GUIContent IncludeFingers = new GUIContent(
                "Include Fingers",
                "Also generate colliders for finger bones, two per finger. Useful when cloth should collide with hands.");
            public static readonly GUIContent OverwriteExisting = new GUIContent(
                "Overwrite Existing",
                "Regenerate colliders this tool created earlier (MC2H_ prefix), resetting their size and placement. Disable to only add missing colliders and keep manual tweaks.");
            public static readonly GUIContent CapsuleRadiusMultiplier = new GUIContent(
                "Capsule Radius",
                "Capsule radius as a fraction of the bone segment length.");
            public static readonly GUIContent SphereRadiusMultiplier = new GUIContent(
                "Sphere Radius",
                "Sphere radius as a fraction of the distance to the neighboring bone.");
            public static readonly GUIContent LengthMultiplier = new GUIContent(
                "Length",
                "Multiplier on the bone segment length used for capsule length.");
            public static readonly GUIContent MinimumRadius = new GUIContent(
                "Minimum Radius",
                "Lower bound for any generated collider radius, in meters. Prevents degenerate colliders on very short bones.");
            public static readonly GUIContent TorsoShape = new GUIContent(
                "Torso",
                "Collider shape for the hips-spine-chest segments.");
            public static readonly GUIContent HeadShape = new GUIContent(
                "Head",
                "Collider shape for the head bone.");
            public static readonly GUIContent UpperArmShape = new GUIContent(
                "Upper Arm",
                "Collider shape for the upper arm segments.");
            public static readonly GUIContent LowerArmShape = new GUIContent(
                "Lower Arm",
                "Collider shape for the lower arm segments.");
            public static readonly GUIContent HandShape = new GUIContent(
                "Hand",
                "Collider shape for the hand bones.");
            public static readonly GUIContent UpperLegShape = new GUIContent(
                "Upper Leg",
                "Collider shape for the upper leg segments.");
            public static readonly GUIContent LowerLegShape = new GUIContent(
                "Lower Leg",
                "Collider shape for the lower leg segments.");
            public static readonly GUIContent FootShape = new GUIContent(
                "Foot",
                "Collider shape for the foot bones.");
            public static readonly GUIContent FingerShape = new GUIContent(
                "Finger",
                "Collider shape for finger segments. Only used when Include Fingers is on.");
            public static readonly GUIContent CreateHumanoidColliders = new GUIContent(
                "Create / Update Humanoid Colliders",
                "Generate MC2H_ colliders on the humanoid skeleton using the settings above. Existing MC2H_ colliders are updated when Overwrite Existing is on.");

            public static readonly GUIContent Select = new GUIContent(
                "Select",
                "Highlight this object in the Hierarchy.");
            public static readonly GUIContent CopyToSymmetry = new GUIContent(
                "Copy To Symmetry",
                "Copy this collider's values to the mirrored collider on the other side of the body, creating it there if missing.");
            public static readonly GUIContent ColliderActive = new GUIContent(
                "Active",
                "Toggle the collider's GameObject active state.");
            public static readonly GUIContent LocalPosition = new GUIContent(
                "Local Position",
                "Collider transform position relative to its parent bone.");
            public static readonly GUIContent LocalRotation = new GUIContent(
                "Local Rotation",
                "Collider transform rotation relative to its parent bone, in euler angles.");
            public static readonly GUIContent LocalScale = new GUIContent(
                "Local Scale",
                "Collider transform scale. Scales the collider shape with the object.");
            public static readonly GUIContent SymmetryMode = new GUIContent(
                "Symmetry",
                "MagicaCloth 2 symmetry mode. While set, edits to this collider are mirrored onto the symmetry target.");
            public static readonly GUIContent SymmetryTarget = new GUIContent(
                "Symmetry Target",
                "Transform whose collider mirrors this one, usually the same bone on the other side of the body.");
            public static readonly GUIContent CapsuleDirection = new GUIContent(
                "Direction",
                "Local axis the capsule extends along.");
            public static readonly GUIContent SeparateRadii = new GUIContent(
                "Separate Radii",
                "Give the capsule's start and end caps independent radii, for limbs that taper.");
            public static readonly GUIContent StartRadius = new GUIContent(
                "Start Radius",
                "Radius of the capsule's start cap, in meters.");
            public static readonly GUIContent EndRadius = new GUIContent(
                "End Radius",
                "Radius of the capsule's end cap, in meters.");
            public static readonly GUIContent Radius = new GUIContent(
                "Radius",
                "Collider radius in meters.");
            public static readonly GUIContent CapsuleLength = new GUIContent(
                "Length",
                "Capsule length along its direction axis, in meters.");
            public static readonly GUIContent ReverseDirection = new GUIContent(
                "Reverse",
                "Flip which end of the capsule is the start cap.");
            public static readonly GUIContent AlignedCenter = new GUIContent(
                "Aligned Center",
                "Center the capsule on the transform instead of extending it from the transform.");
            public static readonly GUIContent GenericSize = new GUIContent(
                "Size",
                "Collider size vector; meaning depends on the collider type.");

            public static readonly GUIContent ClothType = new GUIContent(
                "Type",
                "MagicaCloth simulation type of this component (BoneCloth / BoneSpring / MeshCloth).");
            public static readonly GUIContent PreBuildToggle = new GUIContent(
                "Prebuild",
                "Use prebuilt cloth data instead of building it at runtime. Faster startup; recreate the prebuild data after changing cloth settings.");
            public static readonly GUIContent AssignAllRenderers = new GUIContent(
                "All Renderers",
                "Assign every renderer under the character as this cloth's source renderers, replacing the current list.");
            public static readonly GUIContent AssignSelectedRenderers = new GUIContent(
                "Selected Renderers",
                "Assign renderers found under the current Hierarchy selection, replacing the current list.");
            public static readonly GUIContent ClearRenderers = new GUIContent(
                "Clear Renderers",
                "Remove all source renderers from this cloth.");
            public static readonly GUIContent AssignHumanoidBones = new GUIContent(
                "Humanoid Bones",
                "Assign the standard humanoid root bones (hips, spine, chest, upper legs, upper arms), replacing the current list.");
            public static readonly GUIContent AssignSelectedBones = new GUIContent(
                "Selected Bones",
                "Assign the currently selected transforms as root bones, replacing the current list.");
            public static readonly GUIContent ClearBones = new GUIContent(
                "Clear Bones",
                "Remove all root bones from this cloth.");
            public static readonly GUIContent AssignAllColliders = new GUIContent(
                "All Colliders",
                "Assign every MagicaCloth collider under the character to this cloth's collision list, replacing the current list.");
            public static readonly GUIContent AssignSelectedColliders = new GUIContent(
                "Selected Colliders",
                "Assign colliders found under the current Hierarchy selection, replacing the current list.");
            public static readonly GUIContent ClearColliders = new GUIContent(
                "Clear Colliders",
                "Remove all colliders from this cloth's collision list.");

            public static readonly GUIContent CreatePrebuildAll = new GUIContent(
                "Create Prebuild Data For Enabled Components",
                "Build prebuild data for every cloth component that has prebuild enabled.");
            public static readonly GUIContent PreBuildEnable = new GUIContent(
                string.Empty,
                "Enable prebuild for this cloth component.");
            public static readonly GUIContent CreatePrebuild = new GUIContent(
                "Create",
                "Build prebuild data for this component now. Creates the prebuild asset next to the binding map when none is assigned yet.");

            public static readonly GUIContent StatusExact = new GUIContent(
                "Exact",
                "Found at the captured path.");
            public static readonly GUIContent StatusFallback = new GUIContent(
                "Fallback",
                "Captured path is gone; matched a unique object with the same name instead.");
            public static readonly GUIContent StatusAmbiguous = new GUIContent(
                "Ambiguous",
                "Several objects match the captured name. Resolve manually, then re-capture.");
            public static readonly GUIContent StatusMissing = new GUIContent(
                "Missing",
                "No object matches the captured path or name. Restore Map can re-create it.");
        }

        static readonly string[] Tabs =
        {
            "Overview",
            "Bindings",
            "Colliders",
            "Cloth",
            "Prebuild"
        };

        [SerializeField] GameObject characterObject;
        [SerializeField] MagicaCloth2BindingMap bindingMap;
        [SerializeField] int tab;
        [SerializeField] bool includeFingerColliders;
        [SerializeField] bool overwriteGeneratedColliders = true;
        [SerializeField] float capsuleRadiusMultiplier = 0.12f;
        [SerializeField] float sphereRadiusMultiplier = 0.18f;
        [SerializeField] float lengthMultiplier = 1.0f;
        [SerializeField] float minimumRadius = 0.015f;
        [SerializeField] MagicaCloth2HumanoidColliderShape torsoShape = MagicaCloth2HumanoidColliderShape.Capsule;
        [SerializeField] MagicaCloth2HumanoidColliderShape headShape = MagicaCloth2HumanoidColliderShape.Sphere;
        [SerializeField] MagicaCloth2HumanoidColliderShape upperArmShape = MagicaCloth2HumanoidColliderShape.Capsule;
        [SerializeField] MagicaCloth2HumanoidColliderShape lowerArmShape = MagicaCloth2HumanoidColliderShape.Capsule;
        [SerializeField] MagicaCloth2HumanoidColliderShape handShape = MagicaCloth2HumanoidColliderShape.Sphere;
        [SerializeField] MagicaCloth2HumanoidColliderShape upperLegShape = MagicaCloth2HumanoidColliderShape.Capsule;
        [SerializeField] MagicaCloth2HumanoidColliderShape lowerLegShape = MagicaCloth2HumanoidColliderShape.Capsule;
        [SerializeField] MagicaCloth2HumanoidColliderShape footShape = MagicaCloth2HumanoidColliderShape.Sphere;
        [SerializeField] MagicaCloth2HumanoidColliderShape fingerShape = MagicaCloth2HumanoidColliderShape.Capsule;
        [SerializeField] List<string> expandedBindingFoldouts = new List<string>();

        readonly MagicaCloth2ScanResult scan = new MagicaCloth2ScanResult();
        Vector2 scroll;

        Transform CharacterRoot => characterObject ? characterObject.transform : null;
        Animator CharacterAnimator => characterObject ? characterObject.GetComponentInChildren<Animator>(true) : null;

        [MenuItem("Tools/Easy MC2 Helper")]
        public static void Open()
        {
            GetWindow<MagicaCloth2HelperWindow>("Easy MC2 Helper");
        }

        void OnEnable()
        {
            RefreshScan();
        }

        void OnSelectionChange()
        {
            Repaint();
        }

        void OnGUI()
        {
            DrawHeader();

            using (new EditorGUI.DisabledScope(CharacterRoot == null))
            {
                tab = GUILayout.Toolbar(tab, Tabs);
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (CharacterRoot == null)
            {
                EditorGUILayout.HelpBox("Assign a humanoid character root to begin.", MessageType.Info);
            }
            else
            {
                switch (tab)
                {
                    case 0:
                        DrawOverviewTab();
                        break;
                    case 1:
                        DrawBindingsTab();
                        break;
                    case 2:
                        DrawCollidersTab();
                        break;
                    case 3:
                        DrawClothTab();
                        break;
                    case 4:
                        DrawPrebuildTab();
                        break;
                }
            }

            EditorGUILayout.EndScrollView();
        }

        void DrawHeader()
        {
            EditorGUI.BeginChangeCheck();
            characterObject = EditorGUILayout.ObjectField(Content.HumanoidCharacter, characterObject, typeof(GameObject), true) as GameObject;
            if (EditorGUI.EndChangeCheck())
                RefreshScan();

            using (new EditorGUILayout.HorizontalScope())
            {
                bindingMap = EditorGUILayout.ObjectField(Content.BindingMap, bindingMap, typeof(MagicaCloth2BindingMap), false) as MagicaCloth2BindingMap;

                using (new EditorGUI.DisabledScope(CharacterRoot == null))
                {
                    if (GUILayout.Button(Content.NewMap, GUILayout.Width(52)))
                        bindingMap = MagicaCloth2BindingMapEditorService.CreateMapAsset(CharacterRoot);
                    if (GUILayout.Button(Content.Scan, GUILayout.Width(52)))
                        RefreshScan();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(CharacterRoot == null || bindingMap == null))
                {
                    if (GUILayout.Button(Content.CaptureMap, GUILayout.Width(110)))
                    {
                        MagicaCloth2BindingMapEditorService.CaptureIntoMap(bindingMap, CharacterRoot);
                        RefreshScan();
                    }

                    if (GUILayout.Button(Content.RestoreMap, GUILayout.Width(110)))
                    {
                        MagicaCloth2BindingMapEditorService.RestoreFromMap(bindingMap, CharacterRoot);
                        RefreshScan();
                    }
                }

                using (new EditorGUI.DisabledScope(CharacterRoot == null))
                {
                    if (GUILayout.Button(Content.SelectAllColliders, GUILayout.Width(138)))
                    {
                        RefreshScan();
                        SelectAllColliders();
                    }
                }
            }

            var animator = CharacterAnimator;
            if (characterObject != null && (animator == null || !animator.isHuman))
                EditorGUILayout.HelpBox("The selected object does not contain a humanoid Animator.", MessageType.Warning);
        }

        void DrawOverviewTab()
        {
            RefreshScanIfEmpty();

            EditorGUILayout.LabelField("Character", CharacterRoot.name);
            EditorGUILayout.LabelField("Animator", CharacterAnimator ? CharacterAnimator.name : "None");
            EditorGUILayout.LabelField("Magica Cloth Components", scan.Cloths.Count.ToString());
            EditorGUILayout.LabelField("Magica Colliders", scan.Colliders.Count.ToString());
            EditorGUILayout.LabelField("Renderers", scan.Renderers.Count.ToString());

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(Content.SelectClothComponents))
                    Selection.objects = scan.Cloths.Where(cloth => cloth).Select(cloth => cloth.gameObject).ToArray();
                if (GUILayout.Button(Content.SelectColliders))
                    Selection.objects = scan.Colliders.Where(collider => collider).Select(collider => collider.gameObject).ToArray();
            }

            if (bindingMap != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Binding Map", bindingMap.name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Captured Character", bindingMap.CharacterName);
                EditorGUILayout.LabelField("Captured Cloth Components", bindingMap.ClothBindings.Count.ToString());
                EditorGUILayout.LabelField("Captured Colliders", bindingMap.ColliderBindings.Count.ToString());
            }
        }

        void DrawBindingsTab()
        {
            if (bindingMap == null)
            {
                EditorGUILayout.HelpBox("Create or assign a binding map first.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField($"Cloth Bindings ({bindingMap.ClothBindings.Count})", EditorStyles.boldLabel);
            foreach (var clothBinding in bindingMap.ClothBindings)
            {
                var key = GetBindingFoldoutKey("cloth", clothBinding.DisplayName, clothBinding.ComponentBinding);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    if (DrawBindingFoldout(clothBinding.DisplayName, key, clothBinding.ComponentBinding))
                    {
                        EditorGUI.indentLevel++;
                        DrawResolveRow("Component", clothBinding.ComponentBinding);
                        DrawNestedBindingRows("Renderers", clothBinding.SourceRendererBindings);
                        DrawNestedBindingRows("Root Bones", clothBinding.RootBoneBindings);
                        DrawNestedBindingRows("Colliders", clothBinding.ColliderBindings);
                        DrawNestedBindingRows("Collision Bones", clothBinding.CollisionBoneBindings);
                        EditorGUI.indentLevel--;
                    }
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Collider Bindings ({bindingMap.ColliderBindings.Count})", EditorStyles.boldLabel);
            foreach (var colliderBinding in bindingMap.ColliderBindings)
            {
                var key = GetBindingFoldoutKey("collider", colliderBinding.DisplayName, colliderBinding.ComponentBinding);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    if (DrawBindingFoldout(colliderBinding.DisplayName, key, colliderBinding.ComponentBinding))
                    {
                        EditorGUI.indentLevel++;
                        DrawResolveRow("Component", colliderBinding.ComponentBinding);
                        EditorGUI.indentLevel--;
                    }
                }
            }
        }

        static GUIContent GetStatusContent(TransformPathResolveStatus status)
        {
            switch (status)
            {
                case TransformPathResolveStatus.Exact:
                    return Content.StatusExact;
                case TransformPathResolveStatus.Fallback:
                    return Content.StatusFallback;
                case TransformPathResolveStatus.Ambiguous:
                    return Content.StatusAmbiguous;
                default:
                    return Content.StatusMissing;
            }
        }

        bool DrawBindingFoldout(string label, string key, TransformPathBinding binding)
        {
            var result = MagicaCloth2BindingMapEditorService.Resolve(CharacterRoot, binding);
            var expanded = IsBindingFoldoutExpanded(key);
            using (new EditorGUILayout.HorizontalScope())
            {
                expanded = EditorGUILayout.Foldout(expanded, label, true);
                EditorGUILayout.LabelField(GetStatusContent(result.Status), GUILayout.Width(80));
                using (new EditorGUI.DisabledScope(result.Transform == null))
                {
                    if (GUILayout.Button(Content.Select, GUILayout.Width(58)))
                        Selection.activeGameObject = result.Transform.gameObject;
                }
            }

            SetBindingFoldoutExpanded(key, expanded);
            return expanded;
        }

        bool IsBindingFoldoutExpanded(string key)
        {
            if (expandedBindingFoldouts == null)
                expandedBindingFoldouts = new List<string>();

            return expandedBindingFoldouts.Contains(key);
        }

        void SetBindingFoldoutExpanded(string key, bool expanded)
        {
            if (expandedBindingFoldouts == null)
                expandedBindingFoldouts = new List<string>();

            if (expanded)
            {
                if (!expandedBindingFoldouts.Contains(key))
                    expandedBindingFoldouts.Add(key);
            }
            else
            {
                expandedBindingFoldouts.Remove(key);
            }
        }

        static string GetBindingFoldoutKey(string prefix, string displayName, TransformPathBinding binding)
        {
            var path = binding != null ? binding.RelativePath : string.Empty;
            return $"{prefix}:{path}:{displayName}";
        }

        void DrawNestedBindingRows(string label, IReadOnlyList<TransformPathBinding> bindings)
        {
            if (bindings.Count == 0)
                return;

            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField(label, bindings.Count.ToString());
            foreach (var binding in bindings)
                DrawResolveRow(binding.ObjectName, binding);
            EditorGUI.indentLevel--;
        }

        void DrawResolveRow(string label, TransformPathBinding binding)
        {
            var result = MagicaCloth2BindingMapEditorService.Resolve(CharacterRoot, binding);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.MinWidth(180));
                EditorGUILayout.LabelField(GetStatusContent(result.Status), GUILayout.Width(80));
                using (new EditorGUI.DisabledScope(result.Transform == null))
                {
                    if (GUILayout.Button(Content.Select, GUILayout.Width(58)))
                        Selection.activeGameObject = result.Transform.gameObject;
                }
            }
        }

        void DrawCollidersTab()
        {
            RefreshScanIfEmpty();
            DrawHumanoidColliderCreator();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Colliders ({scan.Colliders.Count})", EditorStyles.boldLabel);

            foreach (var collider in scan.Colliders.ToArray())
            {
                if (collider == null)
                    continue;

                DrawColliderEditor(collider);
            }
        }

        void DrawHumanoidColliderCreator()
        {
            EditorGUILayout.LabelField("Humanoid Auto Creation", EditorStyles.boldLabel);
            includeFingerColliders = EditorGUILayout.Toggle(Content.IncludeFingers, includeFingerColliders);
            overwriteGeneratedColliders = EditorGUILayout.Toggle(Content.OverwriteExisting, overwriteGeneratedColliders);
            capsuleRadiusMultiplier = EditorGUILayout.Slider(Content.CapsuleRadiusMultiplier, capsuleRadiusMultiplier, 0.02f, 0.4f);
            sphereRadiusMultiplier = EditorGUILayout.Slider(Content.SphereRadiusMultiplier, sphereRadiusMultiplier, 0.02f, 0.5f);
            lengthMultiplier = EditorGUILayout.Slider(Content.LengthMultiplier, lengthMultiplier, 0.5f, 1.5f);
            minimumRadius = EditorGUILayout.Slider(Content.MinimumRadius, minimumRadius, 0.001f, 0.1f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Body Part Shapes", EditorStyles.boldLabel);
            torsoShape = DrawShapeField(Content.TorsoShape, torsoShape);
            headShape = DrawShapeField(Content.HeadShape, headShape);
            upperArmShape = DrawShapeField(Content.UpperArmShape, upperArmShape);
            lowerArmShape = DrawShapeField(Content.LowerArmShape, lowerArmShape);
            handShape = DrawShapeField(Content.HandShape, handShape);
            upperLegShape = DrawShapeField(Content.UpperLegShape, upperLegShape);
            lowerLegShape = DrawShapeField(Content.LowerLegShape, lowerLegShape);
            footShape = DrawShapeField(Content.FootShape, footShape);
            using (new EditorGUI.DisabledScope(!includeFingerColliders))
                fingerShape = DrawShapeField(Content.FingerShape, fingerShape);

            using (new EditorGUI.DisabledScope(CharacterAnimator == null || !CharacterAnimator.isHuman))
            {
                if (GUILayout.Button(Content.CreateHumanoidColliders))
                {
                    var settings = new MagicaCloth2HumanoidColliderSettings
                    {
                        IncludeFingers = includeFingerColliders,
                        OverwriteExisting = overwriteGeneratedColliders,
                        CapsuleRadiusMultiplier = capsuleRadiusMultiplier,
                        SphereRadiusMultiplier = sphereRadiusMultiplier,
                        LengthMultiplier = lengthMultiplier,
                        MinimumRadius = minimumRadius,
                        TorsoShape = torsoShape,
                        HeadShape = headShape,
                        UpperArmShape = upperArmShape,
                        LowerArmShape = lowerArmShape,
                        HandShape = handShape,
                        UpperLegShape = upperLegShape,
                        LowerLegShape = lowerLegShape,
                        FootShape = footShape,
                        FingerShape = fingerShape
                    };
                    var colliders = MagicaCloth2HumanoidColliderGenerator.Generate(CharacterAnimator, settings);
                    Selection.objects = colliders.Where(collider => collider).Select(collider => collider.gameObject).ToArray();
                    RefreshScan();
                }
            }
        }

        void DrawColliderEditor(ColliderComponent collider)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(collider, typeof(ColliderComponent), true);
                    if (GUILayout.Button(Content.Select, GUILayout.Width(58)))
                        Selection.activeGameObject = collider.gameObject;
                    if (GUILayout.Button(Content.CopyToSymmetry, GUILayout.Width(118)))
                        CopyColliderToSymmetry(collider);
                }

                EditorGUI.BeginChangeCheck();
                var active = EditorGUILayout.Toggle(Content.ColliderActive, collider.gameObject.activeSelf);
                var localPosition = EditorGUILayout.Vector3Field(Content.LocalPosition, collider.transform.localPosition);
                var localEulerAngles = EditorGUILayout.Vector3Field(Content.LocalRotation, collider.transform.localEulerAngles);
                var localScale = EditorGUILayout.Vector3Field(Content.LocalScale, collider.transform.localScale);
                var symmetryMode = (ColliderSymmetryMode)EditorGUILayout.EnumPopup(Content.SymmetryMode, collider.symmetryMode);
                var symmetryTarget = EditorGUILayout.ObjectField(Content.SymmetryTarget, collider.symmetryTarget, typeof(Transform), true) as Transform;

                var capsuleCollider = collider as MagicaCapsuleCollider;
                var sphereCollider = collider as MagicaSphereCollider;
                var planeCollider = collider as MagicaPlaneCollider;

                Vector3 genericSize = collider.GetSize();
                float sphereRadius = 0.0f;
                MagicaCapsuleCollider.Direction capsuleDirection = default;
                bool radiusSeparation = false;
                float capsuleRadius = 0.0f;
                float capsuleStartRadius = 0.0f;
                float capsuleEndRadius = 0.0f;
                float capsuleLength = 0.0f;
                bool reverse = false;
                bool alignedOnCenter = false;
                if (capsuleCollider != null)
                {
                    var capsuleSize = capsuleCollider.GetSize();
                    capsuleDirection = (MagicaCapsuleCollider.Direction)EditorGUILayout.EnumPopup(Content.CapsuleDirection, capsuleCollider.direction);
                    radiusSeparation = EditorGUILayout.Toggle(Content.SeparateRadii, capsuleCollider.radiusSeparation);
                    if (radiusSeparation)
                    {
                        capsuleStartRadius = DrawPositiveSlider(Content.StartRadius, capsuleSize.x, 0.001f, 0.25f);
                        capsuleEndRadius = DrawPositiveSlider(Content.EndRadius, capsuleSize.y, 0.001f, 0.25f);
                    }
                    else
                    {
                        capsuleRadius = DrawPositiveSlider(Content.Radius, capsuleSize.x, 0.001f, 0.25f);
                    }
                    capsuleLength = DrawPositiveSlider(Content.CapsuleLength, capsuleSize.z, 0.001f, 2.0f);
                    reverse = EditorGUILayout.Toggle(Content.ReverseDirection, capsuleCollider.reverseDirection);
                    alignedOnCenter = EditorGUILayout.Toggle(Content.AlignedCenter, capsuleCollider.alignedOnCenter);
                }
                else if (sphereCollider != null)
                {
                    sphereRadius = DrawPositiveSlider(Content.Radius, sphereCollider.GetSize().x, 0.001f, 0.25f);
                }
                else if (planeCollider == null)
                {
                    genericSize = EditorGUILayout.Vector3Field(Content.GenericSize, collider.GetSize());
                }

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(collider.gameObject, "Edit Magica Cloth2 Collider");
                    Undo.RecordObject(collider.transform, "Edit Magica Cloth2 Collider");
                    Undo.RecordObject(collider, "Edit Magica Cloth2 Collider");
                    collider.gameObject.SetActive(active);
                    collider.transform.localPosition = localPosition;
                    collider.transform.localEulerAngles = localEulerAngles;
                    collider.transform.localScale = localScale;
                    collider.symmetryMode = symmetryMode;
                    collider.symmetryTarget = symmetryTarget;

                    if (capsuleCollider != null)
                    {
                        capsuleCollider.direction = capsuleDirection;
                        capsuleCollider.radiusSeparation = radiusSeparation;
                        capsuleCollider.SetSize(radiusSeparation
                            ? new Vector3(capsuleStartRadius, capsuleEndRadius, capsuleLength)
                            : new Vector3(capsuleRadius, capsuleRadius, capsuleLength));
                        capsuleCollider.reverseDirection = reverse;
                        capsuleCollider.alignedOnCenter = alignedOnCenter;
                    }
                    else if (sphereCollider != null)
                    {
                        sphereCollider.SetSize(sphereRadius);
                    }
                    else if (planeCollider == null)
                    {
                        collider.SetSize(genericSize);
                    }
                    collider.DataValidate();
                    EditorUtility.SetDirty(collider);
                }
            }
        }

        // Slider whose max grows with the current value so out-of-range values are never clamped on draw.
        static float DrawPositiveSlider(GUIContent label, float value, float min, float defaultMax)
        {
            var max = Mathf.Max(defaultMax, value * 2.0f, min);
            return EditorGUILayout.Slider(label, Mathf.Max(min, value), min, max);
        }

        static MagicaCloth2HumanoidColliderShape DrawShapeField(
            GUIContent label,
            MagicaCloth2HumanoidColliderShape value)
        {
            return (MagicaCloth2HumanoidColliderShape)EditorGUILayout.EnumPopup(label, value);
        }

        void CopyColliderToSymmetry(ColliderComponent collider)
        {
            if (MagicaCloth2BindingMapEditorService.CopyColliderValuesToSymmetrySide(
                CharacterRoot,
                CharacterAnimator,
                collider,
                out var target,
                out var message))
            {
                Debug.Log($"Easy MC2 Helper: {message}");
                Selection.activeGameObject = target != null ? target.gameObject : null;
                RefreshScan();
            }
            else
            {
                Debug.LogWarning($"Easy MC2 Helper: {message}");
            }
        }

        void SelectAllColliders()
        {
            Selection.objects = scan.Colliders
                .Where(collider => collider)
                .Select(collider => collider.gameObject)
                .ToArray();
        }

        void DrawClothTab()
        {
            RefreshScanIfEmpty();
            if (scan.Cloths.Count == 0)
            {
                EditorGUILayout.HelpBox("No MagicaCloth components found under the character.", MessageType.Info);
                return;
            }

            foreach (var cloth in scan.Cloths.ToArray())
            {
                if (cloth == null)
                    continue;

                DrawClothEditor(cloth);
            }
        }

        void DrawClothEditor(MagicaCloth cloth)
        {
            var data = cloth.SerializeData;
            var data2 = cloth.GetSerializeData2();

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(cloth, typeof(MagicaCloth), true);
                    if (GUILayout.Button(Content.Select, GUILayout.Width(58)))
                        Selection.activeGameObject = cloth.gameObject;
                }

                EditorGUI.BeginChangeCheck();
                var clothType = (ClothProcess.ClothType)EditorGUILayout.EnumPopup(Content.ClothType, data.clothType);
                var preBuild = EditorGUILayout.Toggle(Content.PreBuildToggle, data2.preBuildData.enabled);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(cloth, "Edit Magica Cloth2 Component");
                    data.clothType = clothType;
                    data2.preBuildData.enabled = preBuild;
                    cloth.SetParameterChange();
                    EditorUtility.SetDirty(cloth);
                }

                EditorGUILayout.LabelField("Source Renderers", data.sourceRenderers.Count.ToString());
                EditorGUILayout.LabelField("Root Bones", data.rootBones.Count.ToString());
                EditorGUILayout.LabelField("Colliders", data.colliderCollisionConstraint.colliderList.Count.ToString());
                EditorGUILayout.LabelField("Collision Bones", data.colliderCollisionConstraint.collisionBones.Count.ToString());

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(Content.AssignAllRenderers))
                        MagicaCloth2BindingMapEditorService.AssignRenderers(cloth, scan.Renderers);
                    if (GUILayout.Button(Content.AssignSelectedRenderers))
                        MagicaCloth2BindingMapEditorService.AssignRenderers(cloth, GetSelectedRenderers());
                    if (GUILayout.Button(Content.ClearRenderers))
                        MagicaCloth2BindingMapEditorService.AssignRenderers(cloth, Enumerable.Empty<Renderer>());
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(CharacterAnimator == null || !CharacterAnimator.isHuman))
                    {
                        if (GUILayout.Button(Content.AssignHumanoidBones))
                            MagicaCloth2BindingMapEditorService.AssignHumanoidBones(cloth, CharacterAnimator);
                    }
                    if (GUILayout.Button(Content.AssignSelectedBones))
                        AssignSelectedRootBones(cloth);
                    if (GUILayout.Button(Content.ClearBones))
                        AssignRootBones(cloth, Enumerable.Empty<Transform>());
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(Content.AssignAllColliders))
                        MagicaCloth2BindingMapEditorService.AssignAllColliders(cloth, scan.Colliders);
                    if (GUILayout.Button(Content.AssignSelectedColliders))
                        MagicaCloth2BindingMapEditorService.AssignAllColliders(cloth, GetSelectedColliders());
                    if (GUILayout.Button(Content.ClearColliders))
                        MagicaCloth2BindingMapEditorService.AssignAllColliders(cloth, Enumerable.Empty<ColliderComponent>());
                }
            }
        }

        void DrawPrebuildTab()
        {
            RefreshScanIfEmpty();
            using (new EditorGUI.DisabledScope(scan.Cloths.Count == 0))
            {
                if (GUILayout.Button(Content.CreatePrebuildAll))
                {
                    foreach (var cloth in scan.Cloths.Where(cloth => cloth && cloth.GetSerializeData2().preBuildData.enabled))
                        CreatePreBuild(cloth);
                }
            }

            EditorGUILayout.Space();
            foreach (var cloth in scan.Cloths.ToArray())
            {
                if (cloth == null)
                    continue;

                var preBuildData = cloth.GetSerializeData2().preBuildData;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.ObjectField(cloth, typeof(MagicaCloth), true);
                        var enabled = GUILayout.Toggle(preBuildData.enabled, Content.PreBuildEnable, GUILayout.Width(18));
                        if (enabled != preBuildData.enabled)
                            MagicaCloth2BindingMapEditorService.SetPreBuildEnabled(cloth, enabled);

                        if (GUILayout.Button(Content.CreatePrebuild, GUILayout.Width(70)))
                            CreatePreBuild(cloth);
                    }

                    EditorGUILayout.LabelField("Build ID", string.IsNullOrEmpty(preBuildData.buildId) ? "(none)" : preBuildData.buildId);
                    EditorGUILayout.ObjectField("Asset", preBuildData.preBuildScriptableObject, typeof(PreBuildScriptableObject), false);
                    EditorGUILayout.LabelField("Unique Data", preBuildData.uniquePreBuildData == null ? "None" : "Present");
                }
            }
        }

        void CreatePreBuild(MagicaCloth cloth)
        {
            var result = MagicaCloth2BindingMapEditorService.CreatePreBuild(cloth, bindingMap);
            Debug.Log($"Easy MC2 Helper prebuild [{cloth.name}]: {result.GetResultString()}");
        }

        void AssignSelectedRootBones(MagicaCloth cloth)
        {
            AssignRootBones(cloth, Selection.transforms.Where(IsUnderCharacter));
        }

        void AssignRootBones(MagicaCloth cloth, IEnumerable<Transform> bones)
        {
            Undo.RecordObject(cloth, "Assign Magica Cloth2 Root Bones");
            var list = cloth.SerializeData.rootBones;
            list.Clear();
            list.AddRange(bones.Where(bone => bone != null));
            cloth.SetParameterChange();
            EditorUtility.SetDirty(cloth);
        }

        IEnumerable<Renderer> GetSelectedRenderers()
        {
            return Selection.gameObjects
                .SelectMany(go => go.GetComponentsInChildren<Renderer>(true))
                .Where(renderer => renderer && IsUnderCharacter(renderer.transform))
                .Distinct();
        }

        IEnumerable<ColliderComponent> GetSelectedColliders()
        {
            return Selection.gameObjects
                .SelectMany(go => go.GetComponentsInChildren<ColliderComponent>(true))
                .Where(collider => collider && IsUnderCharacter(collider.transform))
                .Distinct();
        }

        bool IsUnderCharacter(Transform transform)
        {
            return CharacterRoot != null && transform != null &&
                (transform == CharacterRoot || transform.IsChildOf(CharacterRoot));
        }

        void RefreshScanIfEmpty()
        {
            if (scan.Cloths.Count == 0 && scan.Colliders.Count == 0 && scan.Renderers.Count == 0)
                RefreshScan();
        }

        void RefreshScan()
        {
            scan.Clear();
            if (CharacterRoot == null)
                return;

            var newScan = MagicaCloth2Scanner.Scan(CharacterRoot);
            scan.Cloths.AddRange(newScan.Cloths);
            scan.Colliders.AddRange(newScan.Colliders);
            scan.Renderers.AddRange(newScan.Renderers);
            Repaint();
        }
    }
}
