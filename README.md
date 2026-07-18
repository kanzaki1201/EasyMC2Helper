# Easy MC2 Helper

Editor helper for [MagicaCloth 2](https://assetstore.unity.com/packages/tools/physics/magica-cloth-2-242307): set up cloth physics on humanoid characters faster.

- Auto-generate humanoid body colliders (sphere/capsule per body part, radius/length knobs, optional fingers)
- Batch-edit colliders in one window: transform, size, symmetry, capsule direction
- Copy collider values to the mirrored side of the body
- Assign renderers / root bones / colliders to cloth components in bulk
- Toggle and create MagicaCloth prebuild data per component
- Binding maps: capture a full cloth setup (components, references, reduction settings, prebuild) into an asset and restore it later — survives broken prefab references and re-imports

## Requirements

- Unity 2021.3 or newer
- [MagicaCloth 2](https://assetstore.unity.com/packages/tools/physics/magica-cloth-2-242307) imported at `Assets/MagicaCloth2` (paid asset, not included)

## Install

**Booth (unitypackage):** import the downloaded `.unitypackage`. <!-- VERIFY: Booth item URL -->

**Unity Package Manager (git URL):**

```text
https://github.com/kanzaki1201/EasyMC2Helper.git
```

## Use

Open `Tools > Easy MC2 Helper`, assign a humanoid character root, then work through the tabs.

Manual: <https://kanzaki1201.github.io/malloc_public/EasyMC2Helper/quickstart>

## License

VN3 license — free to use, redistribution prohibited. See the bundled license files.
Free + donation: if the tool saves you time, a boost on the Booth page is appreciated.

## Feedback

Bug reports and feature requests: <https://github.com/kanzaki1201/malloc_public/issues>
