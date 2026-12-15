using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.PlayerLoop;

[RequireComponent(typeof(PolygonCollider2D))]
public class CreatCollider : MonoBehaviour
{
    public Camera screenCamera;
    public float shadowDelta = 0.05f;
    [Range(0, 1)]
    public float luminanceThreshold = 0.5f;
    public GameObject curtain;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            StartCoroutine(Capture());
        }
    }

    IEnumerator Capture()
    {
        yield return new WaitForEndOfFrame(); // ⭐关键
        GenerateCollider();
    }

    void GenerateCollider()
    {
        Renderer r = curtain.GetComponent<Renderer>();
        Bounds b = r.bounds;

        Vector3 p1 = screenCamera.WorldToScreenPoint(b.min);
        Vector3 p2 = screenCamera.WorldToScreenPoint(b.max);

        int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(p1.x, p2.x)), 0, Screen.width - 1);
        int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(p1.x, p2.x)), 0, Screen.width - 1);
        int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(p1.y, p2.y)), 0, Screen.height - 1);
        int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(p1.y, p2.y)), 0, Screen.height - 1);

        int w = maxX - minX;
        int h = maxY - minY;

        if (w <= 2 || h <= 2)
        {
            Debug.LogWarning("Curtain screen rect too small.");
            return;
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(minX, minY, w, h), 0, 0);
        tex.Apply();

        bool[,] mask = BuildShadowMask(tex);
        List<Vector2> contour = ExtractContour(mask, w, h);

        if (contour.Count < 3)
        {
            Debug.LogWarning("Shadow contour too small.");
            return;
        }

        PolygonCollider2D col = GetComponent<PolygonCollider2D>();
        col.pathCount = 1;
        col.SetPath(0, contour.ToArray());
    }

    // ----------------------------
    // 相对亮度阴影判断
    // ----------------------------
    bool[,] BuildShadowMask(Texture2D tex)
    {
        int w = tex.width;
        int h = tex.height;
        bool[,] mask = new bool[w, h];

        Color[] px = tex.GetPixels();

        int cnt = 0;
        int step = 1;
        for (int y = 0; y < h; y+=step)
        {
            for (int x = 0; x < w; x+=step)
            {
                Color c = px[y * w + x];
                float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f; 
                bool isShadow = lum < luminanceThreshold;
                if(isShadow)
                {
                    cnt++;
                }
                mask[x, y] = isShadow;
            }
        }
        Debug.Log($"Shadow pixel count: {cnt} / {w * h}");
        return mask;
    }

    // ----------------------------
    // 简单边缘提取（GameJam 稳定版）
    // ----------------------------
    List<Vector2> ExtractContour(bool[,] mask, int w, int h)
    {
        List<Vector2> contour = new List<Vector2>();

        bool[,] visited = new bool[w, h];

        // 方向顺序：右 下 左 上
        int[] dx = { 1, 0, -1, 0 };
        int[] dy = { 0, 1, 0, -1 };

        // 找到第一个边缘点
        bool found = false;
        int startX = 0, startY = 0;
        for (int y = 0; y < h && !found; y++)
        {
            for (int x = 0; x < w && !found; x++)
            {
                if (mask[x, y] && IsEdge(mask, x, y, w, h))
                {
                    startX = x;
                    startY = y;
                    found = true;
                }
            }
        }

        if (!found) return contour; // 没有边缘

        int cx = startX;
        int cy = startY;
        int dir = 0; // 初始方向

        do
        {
            contour.Add(ScreenPixelToLocal(cx, cy, w, h));
            visited[cx, cy] = true;

            bool moved = false;

            // 顺时针尝试四个方向
            for (int i = 0; i < 4; i++)
            {
                int nd = (dir + i) % 4;
                int nx = cx + dx[nd];
                int ny = cy + dy[nd];

                if (nx >= 0 && nx < w && ny >= 0 && ny < h)
                {
                    if (mask[nx, ny] && IsEdge(mask, nx, ny, w, h) && !visited[nx, ny])
                    {
                        cx = nx;
                        cy = ny;
                        dir = nd; // 更新方向
                        moved = true;
                        break;
                    }
                }
            }

            if (!moved) break; // 找不到下一个边缘点
        } while (cx != startX || cy != startY);

        // 闭合轮廓
        if (contour.Count > 2)
            contour.Add(contour[0]);

        // 简化轮廓
        float epsilon = 0.05f; // 可调节
        contour = SimplifyRDP(contour, epsilon);

        return contour;
    }

    // 判断一个像素是否是边缘（4邻域）
    bool IsEdge(bool[,] mask, int x, int y, int w, int h)
    {
        return !mask[Mathf.Clamp(x - 1, 0, w - 1), y] ||
               !mask[Mathf.Clamp(x + 1, 0, w - 1), y] ||
               !mask[x, Mathf.Clamp(y - 1, 0, h - 1)] ||
               !mask[x, Mathf.Clamp(y + 1, 0, h - 1)];
    }


    // ----------------------------
    // Ramer-Douglas-Peucker 算法
    // ----------------------------
    List<Vector2> SimplifyRDP(List<Vector2> points, float epsilon)
    {
        if (points.Count < 3)
            return new List<Vector2>(points);

        int index = -1;
        float maxDist = 0f;
        Vector2 start = points[0];
        Vector2 end = points[points.Count - 1];

        // 找到离直线最远的点
        for (int i = 1; i < points.Count - 1; i++)
        {
            float dist = PerpendicularDistance(points[i], start, end);
            if (dist > maxDist)
            {
                index = i;
                maxDist = dist;
            }
        }

        if (maxDist > epsilon)
        {
            // 递归保留两边
            var left = SimplifyRDP(points.GetRange(0, index + 1), epsilon);
            var right = SimplifyRDP(points.GetRange(index, points.Count - index), epsilon);

            // 合并结果（去掉重复点）
            var result = new List<Vector2>(left);
            result.RemoveAt(result.Count - 1);
            result.AddRange(right);
            return result;
        }
        else
        {
            // 直接用两端点代替
            return new List<Vector2> { start, end };
        }
    }

    // ----------------------------
    // 点到直线的垂直距离
    // ----------------------------
    float PerpendicularDistance(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
    {
        float dx = lineEnd.x - lineStart.x;
        float dy = lineEnd.y - lineStart.y;

        if (dx == 0 && dy == 0)
            return Vector2.Distance(point, lineStart);

        float numerator = Mathf.Abs(dy * point.x - dx * point.y + lineEnd.x * lineStart.y - lineEnd.y * lineStart.x);
        float denominator = Mathf.Sqrt(dx * dx + dy * dy);
        return numerator / denominator;
    }


    // ----------------------------
    // 屏幕局部 → 幕布本地
    // ----------------------------
    Vector2 ScreenPixelToLocal(int x, int y, int w, int h)
    {
        float u = (float)x / (w - 1);
        float v = (float)y / (h - 1);

        Mesh m = curtain.GetComponent<MeshFilter>().sharedMesh;
        Bounds lb = m.bounds;

        float lx = Mathf.Lerp(lb.min.x, lb.max.x, u);
        float ly = Mathf.Lerp(lb.min.y, lb.max.y, v);

        return new Vector2(lx, ly);
    }

    // ----------------------------
    // Convex Hull
    // ----------------------------
    List<Vector2> ConvexHull(List<Vector2> pts)
    {
        if (pts.Count < 3) return pts;

        pts.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        List<Vector2> hull = new List<Vector2>();

        foreach (var p in pts)
        {
            while (hull.Count >= 2 &&
                   Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0)
                hull.RemoveAt(hull.Count - 1);
            hull.Add(p);
        }

        int lower = hull.Count;
        for (int i = pts.Count - 2; i >= 0; i--)
        {
            var p = pts[i];
            while (hull.Count > lower &&
                   Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0)
                hull.RemoveAt(hull.Count - 1);
            hull.Add(p);
        }

        hull.RemoveAt(hull.Count - 1);
        return hull;
    }

    float Cross(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
