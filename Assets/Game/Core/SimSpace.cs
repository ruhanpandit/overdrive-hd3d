using Overdrive.Sim;
using UnityEngine;

namespace Overdrive.Game
{
    /// <summary>
    /// The only place where the simulation's right-handed frame meets Unity's left-handed one.
    /// Sim: facing +Z, right is -X. Unity: facing +Z, right is +X. So X is mirrored, and yaw changes sign.
    /// </summary>
    public static class SimSpace
    {
        public static Vector3 Point(double x, double y, double z) => new Vector3((float)-x, (float)y, (float)z);
        public static float YawDegrees(double yaw) => (float)(-yaw * 180 / System.Math.PI);
        public static Vector3 Forward(double yaw) => new Vector3(-(float)System.Math.Sin(yaw), 0, (float)System.Math.Cos(yaw));
        public static Vector3 Centre(in Sample s) => Point(s.X, s.Y, s.Z);
        /// <summary>Unit tangent on the ground.</summary>
        public static Vector3 Tangent(in Sample s) => new Vector3((float)-s.Tx, 0, (float)s.Tz);
        /// <summary>Unit vector to the right of the road.</summary>
        public static Vector3 Right(in Sample s) => new Vector3((float)s.Tz, 0, (float)s.Tx);
        /// <summary>From the centreline to the wall. Sample.W is the FULL width of the road.</summary>
        public static double Half(in Sample s) => s.W * 0.5;
        /// <summary>A point beside the centreline, d metres to the right.</summary>
        public static Vector3 Beside(in Sample s, double d) => Centre(in s) + Right(in s) * (float)d;
    }
}
