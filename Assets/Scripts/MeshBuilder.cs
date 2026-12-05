using System.Collections.Generic;
using UnityEngine;

/// <summary>Small helper for building flat-sided procedural meshes (boxes and cylinders).</summary>
public class MeshBuilder
{
    readonly List<Vector3> _vertices = new List<Vector3>();
    readonly List<Vector3> _normals = new List<Vector3>();
    readonly List<int> _triangles = new List<int>();

    /// <summary>A box mesh of the given size, centered on the origin.</summary>
    public static Mesh Box(Vector3 size)
    {
        var builder = new MeshBuilder();
        builder.AddBox(-size * 0.5f, size * 0.5f);
        return builder.ToMesh("Box");
    }

    /// <summary>
    /// A paper-thin rounded rectangle slab centered on the origin, facing -Z (the menu-facing side).
    /// Used for the flat panels and buttons.
    /// </summary>
    public static Mesh RoundedSlab(float width, float height, float depth, float radius, int cornerSegments = 5)
    {
        width = Mathf.Max(0.0001f, width);
        height = Mathf.Max(0.0001f, height);
        depth = Mathf.Max(0.0001f, depth);
        radius = Mathf.Clamp(radius, 0f, Mathf.Min(width, height) * 0.5f);
        if (radius <= 0.00001f)
            return Box(new Vector3(width, height, depth));

        var points = new System.Collections.Generic.List<Vector2>();
        float halfW = width * 0.5f, halfH = height * 0.5f;
        void Arc(float cx, float cy, float start, float end)
        {
            for (int i = 0; i <= cornerSegments; i++)
            {
                float a = Mathf.Lerp(start, end, i / (float)cornerSegments) * Mathf.Deg2Rad;
                points.Add(new Vector2(cx + Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius));
            }
        }
        Arc(halfW - radius, halfH - radius, 0f, 90f);       // top right
        Arc(-halfW + radius, halfH - radius, 90f, 180f);    // top left
        Arc(-halfW + radius, -halfH + radius, 180f, 270f);  // bottom left
        Arc(halfW - radius, -halfH + radius, 270f, 360f);   // bottom right

        var builder = new MeshBuilder();
        float frontZ = -depth * 0.5f, backZ = depth * 0.5f;
        Vector3 frontNormal = Vector3.back, backNormal = Vector3.forward;
        Vector3 frontCenter = new Vector3(0f, 0f, frontZ);
        Vector3 backCenter = new Vector3(0f, 0f, backZ);

        for (int i = 0; i < points.Count; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[(i + 1) % points.Count];
            Vector3 fa = new Vector3(a.x, a.y, frontZ), fb = new Vector3(b.x, b.y, frontZ);
            Vector3 ba = new Vector3(a.x, a.y, backZ), bb = new Vector3(b.x, b.y, backZ);

            // Front and back faces, as a fan from the center.
            builder.AddTriangle(frontCenter, fa, fb, frontNormal, frontNormal, frontNormal, frontNormal);
            builder.AddTriangle(backCenter, bb, ba, backNormal, backNormal, backNormal, backNormal);

            // Side wall. Counter-clockwise outline in XY, so (-dy, dx) points outward.
            Vector2 edge = b - a;
            Vector3 outward = new Vector3(-edge.y, edge.x, 0f).normalized;
            builder.AddQuad(ba, bb, fb, fa, outward);
        }

        return builder.ToMesh("Rounded Slab");
    }

    // Adds a triangle facing the given outward direction, fixing the winding if needed.
    void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
        {
            (b, c) = (c, b);
            (nb, nc) = (nc, nb);
        }
        int start = _vertices.Count;
        _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
        _normals.Add(na); _normals.Add(nb); _normals.Add(nc);
        _triangles.Add(start); _triangles.Add(start + 1); _triangles.Add(start + 2);
    }

    void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
    {
        AddTriangle(a, b, c, normal, normal, normal, normal);
        AddTriangle(a, c, d, normal, normal, normal, normal);
    }

    public void AddBox(Vector3 min, Vector3 max)
    {
        Vector3 p000 = new Vector3(min.x, min.y, min.z), p100 = new Vector3(max.x, min.y, min.z);
        Vector3 p010 = new Vector3(min.x, max.y, min.z), p110 = new Vector3(max.x, max.y, min.z);
        Vector3 p001 = new Vector3(min.x, min.y, max.z), p101 = new Vector3(max.x, min.y, max.z);
        Vector3 p011 = new Vector3(min.x, max.y, max.z), p111 = new Vector3(max.x, max.y, max.z);

        AddQuad(p010, p110, p111, p011, Vector3.up);
        AddQuad(p000, p100, p101, p001, Vector3.down);
        AddQuad(p000, p100, p110, p010, Vector3.back);
        AddQuad(p001, p101, p111, p011, Vector3.forward);
        AddQuad(p000, p001, p011, p010, Vector3.left);
        AddQuad(p100, p101, p111, p110, Vector3.right);
    }

    public void AddCylinder(Vector3 baseCenter, float radius, float height, int segments)
    {
        Vector3 up = Vector3.up * height;
        Vector3 topCenter = baseCenter + up;

        for (int s = 0; s < segments; s++)
        {
            float a0 = s * Mathf.PI * 2f / segments;
            float a1 = (s + 1) * Mathf.PI * 2f / segments;
            Vector3 n0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 n1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Vector3 b0 = baseCenter + n0 * radius;
            Vector3 b1 = baseCenter + n1 * radius;
            Vector3 outward = (n0 + n1).normalized;

            // Smooth-shaded side.
            AddTriangle(b0, b1, b1 + up, n0, n1, n1, outward);
            AddTriangle(b0, b1 + up, b0 + up, n0, n1, n0, outward);

            // Flat top cap.
            AddTriangle(topCenter, b0 + up, b1 + up, Vector3.up, Vector3.up, Vector3.up, Vector3.up);
        }
    }

    public void ApplyTo(Mesh mesh)
    {
        mesh.Clear();
        mesh.SetVertices(_vertices);
        mesh.SetNormals(_normals);
        mesh.SetTriangles(_triangles, 0);
        mesh.RecalculateBounds();
    }

    public Mesh ToMesh(string name)
    {
        var mesh = new Mesh { name = name };
        ApplyTo(mesh);
        return mesh;
    }

    static Mesh s_unitCylinder;

    /// <summary>A shared cylinder of radius 1 and height 1, standing on the origin along +Y (scale it to size).</summary>
    public static Mesh UnitCylinder()
    {
        if (s_unitCylinder == null)
        {
            var builder = new MeshBuilder();
            builder.AddCylinder(Vector3.zero, 1f, 1f, 16);
            // (AddCylinder leaves the bottom open, as brick studs sit on a surface; markers are seen from all sides.)
            for (int s = 0; s < 16; s++)
            {
                float a0 = s * Mathf.PI * 2f / 16, a1 = (s + 1) * Mathf.PI * 2f / 16;
                var b0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var b1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                builder.AddTriangle(Vector3.zero, b0, b1, Vector3.down, Vector3.down, Vector3.down, Vector3.down);
            }
            s_unitCylinder = builder.ToMesh("Unit Cylinder");
        }
        return s_unitCylinder;
    }
}
