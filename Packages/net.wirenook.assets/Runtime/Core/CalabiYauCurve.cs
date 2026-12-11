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

        /// <summary>
        /// The point where it lives, in four real dimensions: the real and
        /// imaginary parts of z1, then those of z2.
        /// </summary>
        public static double[] Four(int degree, int k1, int k2, double x, double y)
        {
            var (z1, z2) = Coordinates(degree, k1, k2, x, y);
            return new[] { z1.Real, z1.Imaginary, z2.Real, z2.Imaginary };
        }

        /// <summary>
        /// The four directions of the picture <see cref="Point"/> draws, each
        /// a unit length in the four dimensions of <see cref="Four"/> and
        /// square to the others: the three it is drawn along (x, y and z, in
        /// that order) and the fourth, which it leaves out. A picture is the
        /// shadow of the surface along that fourth direction, and a point's
        /// place in it is its <see cref="Dot"/> with each of the first three.
        /// </summary>
        public static double[][] Axes(double turnDegrees)
        {
            var turn = turnDegrees * Math.PI / 180.0;
            return new[]
            {
                new[] { 1.0, 0.0, 0.0, 0.0 },
                new[] { 0.0, Math.Cos(turn), 0.0, Math.Sin(turn) },
                new[] { 0.0, 0.0, 1.0, 0.0 },
                new[] { 0.0, -Math.Sin(turn), 0.0, Math.Cos(turn) },
            };
        }

        public static double Dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3];

        /// <summary>
        /// A turn in four dimensions is a turn in a plane, not about an
        /// axis: what lies along <paramref name="from"/> goes towards
        /// <paramref name="to"/> and everything square to both stays where
        /// it is. This is a point's three parts under such a turn: after
        /// turning by an angle it is at still + cos(angle) ahead + sin(angle)
        /// aside, for every angle. <paramref name="from"/> and
        /// <paramref name="to"/> are unit lengths, square to each other.
        ///
        /// Turning in the plane of two directions a picture is drawn along
        /// is turning the picture as a solid thing. Turning in a plane that
        /// holds the direction it leaves out brings what was hidden into
        /// view, and the picture changes shape.
        /// </summary>
        public static (double[] still, double[] ahead, double[] aside) Parts(double[] point, double[] from, double[] to)
        {
            double along = Dot(point, from), beside = Dot(point, to);
            var still = new double[4];
            var ahead = new double[4];
            var aside = new double[4];
            for (var axis = 0; axis < 4; axis++)
            {
                ahead[axis] = along * from[axis] + beside * to[axis];
                aside[axis] = along * to[axis] - beside * from[axis];
                still[axis] = point[axis] - ahead[axis];
            }

            return (still, ahead, aside);
        }

        /// <summary>The point turned by an angle in the plane of <paramref name="from"/> and <paramref name="to"/> (see <see cref="Parts"/>).</summary>
        public static double[] Turned(double[] point, double[] from, double[] to, double radians)
        {
            var (still, ahead, aside) = Parts(point, from, to);
            var turned = new double[4];
            for (var axis = 0; axis < 4; axis++)
                turned[axis] = still[axis] + Math.Cos(radians) * ahead[axis] + Math.Sin(radians) * aside[axis];
            return turned;
        }
    }
}
