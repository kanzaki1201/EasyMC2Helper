using NUnit.Framework;
using UnityEngine;
using EasyMC2Helper;

namespace EasyMC2Helper.Tests
{
    public class MagicaCloth2BindingResolverTests
    {
        GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null)
                Object.DestroyImmediate(root);
        }

        [Test]
        public void GetRelativePath_ReturnsHierarchyPathBelowRoot()
        {
            root = new GameObject("Character");
            var hips = CreateChild(root.transform, "Armature/Hips");
            var spine = CreateChild(hips, "Spine");

            var path = TransformPathBindingResolver.GetRelativePath(root.transform, spine);

            Assert.That(path, Is.EqualTo("Armature/Hips/Spine"));
        }

        [Test]
        public void Resolve_UsesExactRelativePathBeforeFallbackNameMatch()
        {
            root = new GameObject("Character");
            var armature = CreateChild(root.transform, "Armature");
            var exact = CreateChild(armature, "Hips/Chest");
            var duplicate = CreateChild(root.transform, "Detached/Chest");

            var binding = TransformPathBinding.Create(root.transform, exact, typeof(Transform));

            var result = TransformPathBindingResolver.Resolve(root.transform, binding);

            Assert.That(result.Status, Is.EqualTo(TransformPathResolveStatus.Exact));
            // SameAs, not EqualTo: Transform is IEnumerable, so EqualTo compares child sequences
            // and calls two leaf transforms equal.
            Assert.That(result.Transform, Is.SameAs(exact));
            Assert.That(result.Transform, Is.Not.SameAs(duplicate));
        }

        [Test]
        public void Resolve_ReportsAmbiguousFallbackWhenMultipleNameTypeMatchesExist()
        {
            root = new GameObject("Character");
            var original = CreateChild(root.transform, "Armature/Hips/Chest");
            CreateChild(root.transform, "NewRig/Upper/Chest");
            CreateChild(root.transform, "OtherRig/Upper/Chest");

            var binding = TransformPathBinding.Create(root.transform, original, typeof(Transform));
            Object.DestroyImmediate(original.gameObject);

            var result = TransformPathBindingResolver.Resolve(root.transform, binding);

            Assert.That(result.Status, Is.EqualTo(TransformPathResolveStatus.Ambiguous));
            Assert.That(result.Transform, Is.Null);
            Assert.That(result.Candidates.Count, Is.EqualTo(2));
        }

        static Transform CreateChild(Transform parent, string relativePath)
        {
            var current = parent;
            foreach (var segment in relativePath.Split('/'))
            {
                var child = new GameObject(segment);
                child.transform.SetParent(current, false);
                current = child.transform;
            }

            return current;
        }
    }
}
