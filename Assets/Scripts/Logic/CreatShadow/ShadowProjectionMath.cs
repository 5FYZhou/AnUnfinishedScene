using System;
using System.Numerics;

namespace Unfinished.Logic.CreatShadow
{
    /// <summary>幕布平面：过 Origin，Normal 为法线，Right/Up 为平面内正交基</summary>
    public readonly struct CurtainPlane
    {
        public readonly Vector3 Origin;
        public readonly Vector3 Normal;
        public readonly Vector3 Right;
        public readonly Vector3 Up;

        public CurtainPlane(Vector3 origin, Vector3 normal, Vector3 worldUp)
        {
            Origin = origin;
            Normal = Vector3.Normalize(normal);
            Right = Vector3.Normalize(Vector3.Cross(worldUp, Normal));
            Up = Vector3.Normalize(Vector3.Cross(Normal, Right));
        }

        public static CurtainPlane FromZ(float z) =>
            new CurtainPlane(new Vector3(0f, 0f, z), Vector3.UnitZ, Vector3.UnitY);

        public Vector3 ToWorld(Vector2 uv) => Origin + Right * uv.X + Up * uv.Y;
    }

    public readonly struct ProjectionResult
    {
        public readonly Vector2 Center;
        public readonly Vector2 Size;
        public readonly bool Hit;

        public ProjectionResult(Vector2 center, Vector2 size, bool hit)
        {
            Center = center;
            Size = size;
            Hit = hit;
        }
    }

    public static class ShadowProjectionMath
    {
        /// <summary>灯到点的射线与幕布求交；平行或交点在灯背面时返回 false</summary>
        public static bool TryProjectPoint(Vector3 light, Vector3 point, in CurtainPlane plane, out Vector2 uv)
        {
            Vector3 dir = point - light;
            float denom = Vector3.Dot(dir, plane.Normal);
            if (MathF.Abs(denom) < 1e-6f)
            {
                uv = default;
                return false;
            }

            float t = Vector3.Dot(plane.Origin - light, plane.Normal) / denom;
            if (t <= 0f)
            {
                uv = default;
                return false;
            }

            Vector3 hit = light + dir * t;
            Vector3 toPoint = hit - plane.Origin;
            uv = new Vector2(Vector3.Dot(toPoint, plane.Right), Vector3.Dot(toPoint, plane.Up));
            return true;
        }

        public static bool TryProjectBounds(Vector3 light, Vector3 min, Vector3 max,
            in CurtainPlane plane, out Vector2 size)
        {
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 hi = new Vector2(float.MinValue, float.MinValue);
            bool any = false;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.X : max.X,
                    (i & 2) == 0 ? min.Y : max.Y,
                    (i & 4) == 0 ? min.Z : max.Z);
                if (!TryProjectPoint(light, corner, in plane, out Vector2 uv)) continue;

                lo = Vector2.Min(lo, uv);
                hi = Vector2.Max(hi, uv);
                any = true;
            }

            size = any ? hi - lo : default;
            return any;
        }

        public static ProjectionResult Project(Vector3 light, Vector3 center, Vector3 min, Vector3 max,
            in CurtainPlane plane)
        {
            bool okC = TryProjectPoint(light, center, in plane, out Vector2 c);
            bool okS = TryProjectBounds(light, min, max, in plane, out Vector2 s);
            return new ProjectionResult(c, s, okC && okS);
        }
    }
}
