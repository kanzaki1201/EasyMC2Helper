# Changelog

## 1.0.0

- Added editor window (`Tools > Easy MC2 Helper`) with Overview, Bindings, Colliders, Cloth, and Prebuild tabs.
- Added humanoid collider auto-generation: per-body-part sphere/capsule shapes, radius/length multipliers, minimum radius, optional finger colliders, overwrite toggle.
- Added collider batch editor: active state, local transform, size sliders, capsule direction/separate radii/reverse/aligned-center, symmetry mode and target.
- Added copy-to-symmetry: mirrors collider values to the opposite body side, creating the target collider when missing.
- Added cloth component tools: bulk assign renderers, humanoid root bones, selected bones, and colliders.
- Added prebuild management: per-component enable toggle, prebuild data creation, build ID and asset display.
- Added binding maps: capture cloth components, colliders, references, reduction settings, selection data, simulation parameters (MC2 preset scope), and prebuild state into a ScriptableObject asset; restore recreates missing objects, repairs broken references by relative path with name-based fallback, and applies the saved parameters.
