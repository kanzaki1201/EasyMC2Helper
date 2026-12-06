using System.Collections.Generic;
using EasyMC2Helper.Editor;
using NUnit.Framework;
using UnityEngine;

namespace EasyMC2Helper.Tests
{
    public class MagicaCloth2ColliderFitTests
    {
        [Test]
        public void FitCapsule_OffCenterCylinder_CentersOnSurfaceAndMatchesRadius()
        {
            var offset = new Vector3(0f, 0.02f, -0.01f);
            var points = Tube(0.3f, 0.05f, 0.05f, offset);

            var fit = MagicaCloth2HumanoidColliderGenerator.FitCapsule(points, Vector3.right);

            Assert.AreEqual(0.15f, fit.Center.x, 0.005f);
            Assert.AreEqual(offset.y, fit.Center.y, 0.002f);
            Assert.AreEqual(offset.z, fit.Center.z, 0.002f);
            Assert.AreEqual(0.3f, fit.Length, 0.02f);
            Assert.AreEqual(0.05f, fit.LowRadius, 0.002f);
            Assert.AreEqual(0.05f, fit.HighRadius, 0.002f);
        }

        [Test]
        public void FitCapsule_Cone_TapersTowardTheNarrowEnd()
        {
            var points = Tube(0.3f, 0.03f, 0.06f, Vector3.zero);

            var fit = MagicaCloth2HumanoidColliderGenerator.FitCapsule(points, Vector3.right);

            Assert.Less(fit.LowRadius, fit.HighRadius);
            Assert.AreEqual(0.06f, fit.HighRadius, 0.01f);
        }

        [Test]
        public void FitCapsule_WideTorso_LateralAxisBeatsVerticalBoneAxis()
        {
            var points = new List<Vector3>();
            for (var step = 0; step <= 20; step++)
            {
                for (var i = 0; i < 32; i++)
                {
                    var angle = i * Mathf.PI * 2f / 32f;
                    points.Add(new Vector3(0.17f * Mathf.Cos(angle), step * 0.01f, 0.10f * Mathf.Sin(angle)));
                }
            }

            var vertical = MagicaCloth2HumanoidColliderGenerator.FitCapsule(points, Vector3.up);
            var lateral = MagicaCloth2HumanoidColliderGenerator.FitCapsule(points, Vector3.right);

            Assert.Less(lateral.Volume, vertical.Volume * MagicaCloth2HumanoidColliderGenerator.BodyAxisVolumeRatio);
            Assert.Less(Mathf.Max(lateral.LowRadius, lateral.HighRadius), 0.15f);
        }

        [Test]
        public void FitSphere_SpherePoints_RecoversCenterAndRadius()
        {
            var center = new Vector3(0.01f, 0.02f, 0.03f);
            var points = new List<Vector3>();
            const int count = 400;
            for (var i = 0; i < count; i++)
            {
                var y = 1f - 2f * (i + 0.5f) / count;
                var ring = Mathf.Sqrt(1f - y * y);
                var angle = i * Mathf.PI * (3f - Mathf.Sqrt(5f));
                points.Add(center + 0.1f * new Vector3(ring * Mathf.Cos(angle), y, ring * Mathf.Sin(angle)));
            }

            MagicaCloth2HumanoidColliderGenerator.FitSphere(points, out var fitCenter, out var radius);

            Assert.AreEqual(0f, Vector3.Distance(center, fitCenter), 0.005f);
            Assert.AreEqual(0.1f, radius, 0.005f);
        }

        // Rings along +X from 0 to length, radius linear from startRadius to endRadius.
        static List<Vector3> Tube(float length, float startRadius, float endRadius, Vector3 offset)
        {
            var points = new List<Vector3>();
            for (var step = 0; step <= 30; step++)
            {
                var t = step / 30f;
                var radius = Mathf.Lerp(startRadius, endRadius, t);
                for (var i = 0; i < 24; i++)
                {
                    var angle = i * Mathf.PI * 2f / 24f;
                    points.Add(offset + new Vector3(t * length, radius * Mathf.Cos(angle), radius * Mathf.Sin(angle)));
                }
            }
            return points;
        }
    }
}
