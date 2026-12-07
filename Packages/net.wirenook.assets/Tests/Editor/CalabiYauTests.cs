using System;
using System.Numerics;
using NUnit.Framework;
using Wirenook.Assets.Core;

namespace Wirenook.Assets.Tests
{
    public class CalabiYauTests
    {
        [Test]
        public void EveryPointIsOnTheSurface([Values(2, 3, 4, 5, 6)] int degree)
        {
            for (var k1 = 0; k1 < degree; k1++)
                for (var k2 = 0; k2 < degree; k2++)
                    for (var column = 0; column <= 6; column++)
                        for (var row = 0; row <= 8; row++)
                        {
                            var x = Math.PI / 2.0 * column / 6;
                            var y = row / 4.0 - 1.0;
                            var (z1, z2) = CalabiYauCurve.Coordinates(degree, k1, k2, x, y);
                            var sum = Complex.Pow(z1, degree) + Complex.Pow(z2, degree);
                            Assert.That((sum - Complex.One).Magnitude, Is.LessThan(1e-9), "patch " + k1 + ", " + k2 + " at " + x + ", " + y);
                        }
        }

        [Test]
        public void APatchMeetsTheNextAlongItsEdges([Values(3, 4, 5)] int degree)
        {
            // Where x is 0 the half of an edge on one side of the middle is
            // the other half of the edge of the patch one turn back in z2;
            // where x is pi/2, of the patch one turn on in z1.
            for (var k1 = 0; k1 < degree; k1++)
                for (var k2 = 0; k2 < degree; k2++)
                    for (var y = 0.125; y <= 1.0; y += 0.125)
                    {
                        var (a1, a2) = CalabiYauCurve.Coordinates(degree, k1, k2, 0.0, -y);
                        var (b1, b2) = CalabiYauCurve.Coordinates(degree, k1, (k2 + degree - 1) % degree, 0.0, y);
                        Assert.That((a1 - b1).Magnitude + (a2 - b2).Magnitude, Is.LessThan(1e-9), "x = 0, patch " + k1 + ", " + k2);

                        (a1, a2) = CalabiYauCurve.Coordinates(degree, k1, k2, Math.PI / 2.0, y);
                        (b1, b2) = CalabiYauCurve.Coordinates(degree, (k1 + degree - 1) % degree, k2, Math.PI / 2.0, -y);
                        Assert.That((a1 - b1).Magnitude + (a2 - b2).Magnitude, Is.LessThan(1e-9), "x = pi/2, patch " + k1 + ", " + k2);
                    }
        }

        [Test]
        public void ThePictureIsRealPartsFlatAndImaginaryPartsUp()
        {
            var (z1, z2) = CalabiYauCurve.Coordinates(5, 1, 3, 0.4, 0.3);
            var allFirst = CalabiYauCurve.Point(5, 1, 3, 0.4, 0.3, 0.0);
            var allSecond = CalabiYauCurve.Point(5, 1, 3, 0.4, 0.3, 90.0);
            Assert.That(allFirst.x, Is.EqualTo(z1.Real).Within(1e-12));
            Assert.That(allFirst.z, Is.EqualTo(z2.Real).Within(1e-12));
            Assert.That(allFirst.y, Is.EqualTo(z1.Imaginary).Within(1e-12));
            Assert.That(allSecond.y, Is.EqualTo(z2.Imaginary).Within(1e-12));
        }
    }
}
