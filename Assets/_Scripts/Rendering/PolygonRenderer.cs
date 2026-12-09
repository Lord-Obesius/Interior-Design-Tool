using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(LineRenderer))]
[RequireComponent(typeof(PolygonCollider2D))]
public class PolygonRenderer : MonoBehaviour
{
    [SerializeField] private Material fillMaterial;
    [SerializeField] private Material borderMaterial;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private LineRenderer lineRenderer;
    private PolygonCollider2D polygonCollider;
    private Mesh runtimeMesh;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        lineRenderer = GetComponent<LineRenderer>();
        polygonCollider = GetComponent<PolygonCollider2D>();

        runtimeMesh = new Mesh { name = "CustomPolygonMesh" };
        meshFilter.sharedMesh = runtimeMesh;

        if (fillMaterial != null)
        {
            meshRenderer.sharedMaterial = fillMaterial;
        }

        // Assign a valid material to LineRenderer so it doesn't render pink in URP
        Material activeBorderMat = borderMaterial != null ? borderMaterial : fillMaterial;
        if (activeBorderMat != null)
        {
            lineRenderer.sharedMaterial = activeBorderMat;
        }

        lineRenderer.useWorldSpace = false;
        lineRenderer.loop = true;
    }

    private void OnDestroy()
    {
        if (runtimeMesh != null)
        {
            if (Application.isPlaying)
            {
                Destroy(runtimeMesh);
            }
            else
            {
                DestroyImmediate(runtimeMesh);
            }
        }
    }

    public void ApplyPolygonData(PolygonData data)
    {
        if (data == null || data.vertices == null || data.vertices.Count < 3)
        {
            ClearShape();
            return;
        }

        // Normalize to clockwise in (x, y) space so cross-product ear checks are consistent
        List<Vector2> clockwisePoly = EnsureClockwise(data.vertices);

        Color resolvedFill = data.fillColor;
        if (Mathf.Approximately(resolvedFill.a, 0f))
        {
            resolvedFill.a = 1f;
        }

        Color resolvedBorder = data.borderColor;
        if (Mathf.Approximately(resolvedBorder.a, 0f))
        {
            resolvedBorder.a = 1f;
        }

        // 1. Border outline
        lineRenderer.positionCount = clockwisePoly.Count;
        lineRenderer.startColor = resolvedBorder;
        lineRenderer.endColor = resolvedBorder;
        lineRenderer.startWidth = data.borderWidth;
        lineRenderer.endWidth = data.borderWidth;
        for (int i = 0; i < clockwisePoly.Count; i++)
        {
            lineRenderer.SetPosition(i, clockwisePoly[i]);
        }

        // 2. Collider
        polygonCollider.pathCount = 1;
        polygonCollider.SetPath(0, clockwisePoly.ToArray());

        // 3. Filled mesh via ear-clipping
        List<int> triangles = TriangulateClockwisePolygon(clockwisePoly);
        Vector3[] vertices3D = new Vector3[clockwisePoly.Count];
        Vector2[] uvs = new Vector2[clockwisePoly.Count];
        Color[] colors = new Color[clockwisePoly.Count];

        for (int i = 0; i < clockwisePoly.Count; i++)
        {
            vertices3D[i] = new Vector3(clockwisePoly[i].x, clockwisePoly[i].y, 0f);
            uvs[i] = new Vector2(clockwisePoly[i].x, clockwisePoly[i].y);
            colors[i] = resolvedFill;
        }

        runtimeMesh.Clear();
        runtimeMesh.vertices = vertices3D;
        runtimeMesh.uv = uvs;
        runtimeMesh.colors = colors;
        runtimeMesh.triangles = triangles.ToArray();
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
    }

    public void ClearShape()
    {
        if (runtimeMesh != null)
        {
            runtimeMesh.Clear();
        }

        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
        }

        if (polygonCollider != null)
        {
            polygonCollider.pathCount = 0;
        }
    }

    private static List<Vector2> EnsureClockwise(IList<Vector2> pts)
    {
        // Shoelace signed area: negative means clockwise in standard (x, y), positive means CCW
        float signedArea = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector2 current = pts[i];
            Vector2 next = pts[(i + 1) % pts.Count];
            signedArea += (current.x * next.y) - (next.x * current.y);
        }

        List<Vector2> result = new List<Vector2>(pts);
        if (signedArea > 0f)
        {
            result.Reverse();
        }

        return result;
    }

    private static List<int> TriangulateClockwisePolygon(List<Vector2> poly)
    {
        List<int> indices = new List<int>();
        int n = poly.Count;
        if (n < 3) return indices;

        List<int> remaining = new List<int>();
        for (int i = 0; i < n; i++)
        {
            remaining.Add(i);
        }

        int safetyCounter = 0;
        int maxIterations = n * n * 4;

        while (remaining.Count > 3 && safetyCounter < maxIterations)
        {
            safetyCounter++;
            bool clippedEar = false;

            for (int i = 0; i < remaining.Count; i++)
            {
                int prevIdx = remaining[(i - 1 + remaining.Count) % remaining.Count];
                int currIdx = remaining[i];
                int nextIdx = remaining[(i + 1) % remaining.Count];

                Vector2 a = poly[prevIdx];
                Vector2 b = poly[currIdx];
                Vector2 c = poly[nextIdx];

                // For a clockwise polygon in (x, y):
                // cross < 0 -> convex corner (candidate ear)
                // cross >= 0 -> reflex (inner) corner or collinear (skip)
                float cross = Cross2D(b - a, c - b);
                if (cross >= -1e-6f) continue;

                bool hasInteriorPoint = false;
                for (int j = 0; j < remaining.Count; j++)
                {
                    int testIdx = remaining[j];
                    if (testIdx == prevIdx || testIdx == currIdx || testIdx == nextIdx) continue;

                    if (PointInClockwiseTriangle(poly[testIdx], a, b, c))
                    {
                        hasInteriorPoint = true;
                        break;
                    }
                }

                if (hasInteriorPoint) continue;

                // Keep triangle winding clockwise so front faces +Z toward the 2D camera
                indices.Add(prevIdx);
                indices.Add(currIdx);
                indices.Add(nextIdx);

                remaining.RemoveAt(i);
                clippedEar = true;
                break;
            }

            if (!clippedEar)
            {
                break;
            }
        }

        if (remaining.Count == 3)
        {
            indices.Add(remaining[0]);
            indices.Add(remaining[1]);
            indices.Add(remaining[2]);
        }

        return indices;
    }

    private static bool PointInClockwiseTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        // On a clockwise triangle (a -> b -> c), a point inside or on the edge
        // has Cross2D(edge, p - edgeStart) <= 0 for all three edges.
        float e1 = Cross2D(b - a, p - a);
        float e2 = Cross2D(c - b, p - b);
        float e3 = Cross2D(a - c, p - c);

        const float epsilon = 1e-5f;
        return e1 <= epsilon && e2 <= epsilon && e3 <= epsilon;
    }

    private static float Cross2D(Vector2 u, Vector2 v)
    {
        return (u.x * v.y) - (u.y * v.x);
    }
}
