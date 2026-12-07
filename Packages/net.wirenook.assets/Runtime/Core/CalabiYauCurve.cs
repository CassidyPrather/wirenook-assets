using System;
using System.Numerics;

namespace Wirenook.Assets.Core
{
    /// <summary>
    /// The arithmetic of the picture of a Calabi–Yau manifold: the surface
    /// z1^n + z2^n = 1 in two complex dimensions, cut into n x n patches the
    /// way Andrew Hanson drew it. Each patch is the same square of
    /// parameters, x from 0 to pi/2 round the surface and y out to its rims
    /// either way, turned through one of n angles in z1 (k1) and one of n
    /// in z2 (k2):
    ///
    ///     z1 = e^(2 pi i k1 / n) cos(x + iy)^(2/n)
    ///     z2 = e^(2 pi i k2 / n) sin(x + iy)^(2/n)
    ///
    /// The editor's CalabiYau makes meshes of it.
    /// </summary>
    public static class CalabiYauCurve
    {
        /// <summary>The two complex coordinates of a point of a patch.</summary>
        public static (Complex z1, Complex z2) Coordinates(int degree, int k1, int k2, double x, double y)
        {
            if (degree < 2) throw new ArgumentOutOfRangeException(nameof(degree), "The power is 2 or more.");
            var at = new Complex(x, y);
            return (Root(Complex.Cos(at), degree, k1), Root(Complex.Sin(at), degree, k2));
        }

        /// <summary>
        /// The principal (2/n)th power, turned k places. Over a patch the
        /// cosine and the sine both keep to the right half of the plane, so
        /// the principal power has no cut to cross.
        /// </summary>
        private static Complex Root(Complex value, int degree, int k)
        {
            var length = Math.Pow(value.Magnitude, 2.0 / degree);
            return Complex.FromPolarCoordinates(length, value.Phase * 2.0 / degree + 2.0 * Math.PI * k / degree);
        }

        /// <summary>
        /// The point in three dimensions: the real parts of z1 and z2 lie
        /// flat (x and z), and up (y) is their imaginary parts mixed at an
        /// angle, 0 degrees for all z1's and 90 for all z2's.
        /// </summary>
        public static (double x, double y, double z) Point(int degree, int k1, int k2, double x, double y, double turnDegrees)
        {
            var (z1, z2) = Coordinates(degree, k1, k2, x, y);
            var turn = turnDegrees * Math.PI / 180.0;
            return (z1.Real, Math.Cos(turn) * z1.Imaginary + Math.Sin(turn) * z2.Imaginary, z2.Real);
        }
    }
}
