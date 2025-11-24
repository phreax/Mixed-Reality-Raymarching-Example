// Copyright (c) 2025 Michael Thomas
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
//

using UnityEngine;
using System.Collections.Generic;
using Unity.XR.CoreUtils;

/// <summary>
/// Generates a trefoil-knot tube with variable radius and moving offset.
/// </summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TrefoilSnake : MonoBehaviour
{
    [Header("Shape")]
    [Range(0, 1)] public float progress = 0f;       // 0..1 offset to animate motion
    [Min(3)] public int segments = 200;             // along-curve resolution
    [Min(6)] public int circleResolution = 24;      // around-tube resolution
    public float baseRadius = 0.05f;
    public AnimationCurve radiusProfile = AnimationCurve.EaseInOut(0, 0, 1, 1); // taper ends
    public bool closed = true;
    public bool autoRebuild = true;

    [Header("Motion")]
    public float motionSpeed = 0.2f; // speed along path (cycles / sec)

    [Header("Visuals")]
    public float uvUTiling = 1f;
    public float uvVTiling = 1f;

    Mesh mesh;
    Vector3[] centers;
    Vector3[] tangents;
    Vector3[] normals;
    Vector3[] binormals;

    void Awake()
    {
        if (!mesh) mesh = new Mesh() { name = "TrefoilSnake" };
        GetComponent<MeshFilter>().sharedMesh = mesh;
        Rebuild();
    }

    void OnValidate() { if (autoRebuild) Rebuild(); }

    void Update()
    {
        if (Application.isPlaying)
        {
            progress = (progress + motionSpeed * Time.deltaTime) % 1f;
            Rebuild();
        }
        Vector3 rotationSpeed = new Vector3(45f, 90f, 0f) * .2f;
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
    }

    // ----------------------------------------
    // Geometry generation
    // ----------------------------------------

    void Rebuild()
    {
        if (!mesh) mesh = new Mesh() { name = "TrefoilSnake" };
        mesh.Clear();

        int rings = segments + 1;
        centers = new Vector3[rings];
        SampleTrefoil(centers, progress);

        tangents = new Vector3[rings];
        normals  = new Vector3[rings];
        binormals= new Vector3[rings];
        BuildFrames(centers, tangents, normals, binormals, closed);

        int vertsPerRing = circleResolution + 1;
        int vertCount = vertsPerRing * rings;
        var verts = new Vector3[vertCount];
        var norms = new Vector3[vertCount];
        var uvs   = new Vector2[vertCount];

        // build tube surface
        for (int i = 0; i < rings; i++)
        {
            float t = (float)i / segments;
            float r = baseRadius * radiusProfile.Evaluate(t);

            for (int j = 0; j < vertsPerRing; j++)
            {
                float u = (float)j / circleResolution;
                float angle = u * Mathf.PI * 2f;

                Vector3 radial = Mathf.Cos(angle) * normals[i] + Mathf.Sin(angle) * binormals[i];
                int idx = i * vertsPerRing + j;
                verts[idx] = centers[i] + radial * r;
                norms[idx] = radial;
                uvs[idx]   = new Vector2(u * uvUTiling, t * uvVTiling);
            }
        }

        // triangles
        var tris = new List<int>();
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1);
            for (int j = 0; j < circleResolution; j++)
            {
                int jn = j + 1;
                int a = i * vertsPerRing + j;
                int b = next * vertsPerRing + j;
                int c = next * vertsPerRing + jn;
                int d = i * vertsPerRing + jn;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(a); tris.Add(d); tris.Add(c);
                // tris.Add(a); tris.Add(b); tris.Add(c);
                // tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }

        // --- Build rounded caps ---
        // int extraRings = 6;
        // float capLen = baseRadius * 1.2f;
        // Vector3 startTan = tangents[0];
        // Vector3 endTan = tangents[rings - 1];

        // // Front cap
        // for (int k = 1; k <= extraRings; k++)
        // {
        //     float t = k / (float)extraRings;
        //     float r = Mathf.Cos(t * Mathf.PI * 0.5f); // radius falloff
        //     float z = -Mathf.Sin(t * Mathf.PI * 0.5f) * capLen; // offset inward

        //     AddCapRing(centers[0] + startTan * z, startTan, normals[0], binormals[0], r, vertsPerRing, tris, verts, norms, uvs, 0, true);
        // }

        // // Back cap
        // for (int k = 1; k <= extraRings; k++)
        // {
        //     float t = k / (float)extraRings;
        //     float r = Mathf.Cos(t * Mathf.PI * 0.5f);
        //     float z = Mathf.Sin(t * Mathf.PI * 0.5f) * capLen;

        //     AddCapRing(centers[rings - 1] + endTan * z, endTan, normals[rings - 1], binormals[rings - 1], r, vertsPerRing, tris, verts, norms, uvs, rings - 1, false);
        // }
       
        // end caps
        AddCap(tris, centers[0], normals[0], binormals[0], vertsPerRing, 0, true);
        AddCap(tris, centers[rings - 1], normals[rings - 1], binormals[rings - 1], vertsPerRing, rings - 1, false);

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    // trefoil curve sampling
    void SampleTrefoil(Vector3[] pts, float phase)
    {
        int n = pts.Length;
        for (int i = 0; i < n; i++)
        {
            float t = (i / (float)(n - 1) + phase) * Mathf.PI * 2f;
            pts[i] = Trefoil(t);
        }
    }

    Vector3 Trefoil(float t)
    {
        // your original formula, scaled slightly for visibility
        return new Vector3(
            Mathf.Sin(t) + 2.5f * Mathf.Sin(2f * t),
            Mathf.Cos(t) - 3f * Mathf.Cos(2f * t),
            -Mathf.Sin(3f * t)
        ) * 0.2f;
    }

    // parallel transport frames
    static void BuildFrames(Vector3[] c, Vector3[] T, Vector3[] N, Vector3[] B, bool loop)
    {
        int n = c.Length;
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            int prev = (i - 1 + n) % n;
            Vector3 tvec = (i == n - 1 && !loop) ? c[i] - c[prev] : c[next] - c[i];
            if (tvec.sqrMagnitude < 1e-8f) tvec = Vector3.forward;
            T[i] = tvec.normalized;
        }

        Vector3 up = Vector3.up;
        if (Mathf.Abs(Vector3.Dot(up, T[0])) > 0.9f) up = Vector3.right;
        N[0] = Vector3.ProjectOnPlane(up, T[0]).normalized;
        B[0] = Vector3.Cross(T[0], N[0]);

        for (int i = 1; i < n; i++)
        {
            Vector3 proj = (N[i - 1] - Vector3.Dot(N[i - 1], T[i]) * T[i]).normalized;
            N[i] = proj;
            B[i] = Vector3.Cross(T[i], N[i]).normalized;
        }

        if (loop)
        {
            Quaternion fix = FromToAroundAxis(N[n - 1], N[0], T[0]);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)(n - 1);
                Quaternion q = Quaternion.Slerp(Quaternion.identity, fix, a);
                N[i] = (q * N[i]).normalized;
                B[i] = Vector3.Cross(T[i], N[i]).normalized;
            }
        }
    }

    // helper for parallel transport correction
    static Quaternion FromToAroundAxis(Vector3 from, Vector3 to, Vector3 axis)
    {
        Vector3 f = Vector3.ProjectOnPlane(from, axis).normalized;
        Vector3 t = Vector3.ProjectOnPlane(to, axis).normalized;
        if (f.sqrMagnitude < 1e-8f || t.sqrMagnitude < 1e-8f) return Quaternion.identity;
        float angle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(f, t), -1f, 1f)) * Mathf.Rad2Deg;
        float dir = Mathf.Sign(Vector3.Dot(axis, Vector3.Cross(f, t)));
        return Quaternion.AngleAxis(angle * dir, axis.normalized);
    }

    void AddCapRing(Vector3 center, Vector3 tangent, Vector3 N, Vector3 B, float radiusScale,
        int vertsPerRing, List<int> tris, Vector3[] verts, Vector3[] norms, Vector2[] uvs,
        int baseRing, bool front)
    {
        int circleRes = vertsPerRing - 1;
        int startIdx = verts.Length;

        for (int j = 0; j <= circleRes; j++)
        {
            float u = j / (float)circleRes;
            float angle = u * Mathf.PI * 2f;
            Vector3 radial = Mathf.Cos(angle) * N + Mathf.Sin(angle) * B;
            verts[j] = center + radial * (baseRadius * radiusScale);
            norms[j] = front ? -tangent : tangent;
            uvs[j] = new Vector2(u, 0);
        }
    }
    // simple circular end caps
    void AddCap(List<int> tris, Vector3 center, Vector3 N, Vector3 B, int vertsPerRing, int ringIndex, bool front)
    {
        int baseIndex = ringIndex * vertsPerRing;
        int centerIdx = mesh.vertexCount + tris.Count; // not real; only logical for understanding
        // simpler: reuse first/last ring center
        Vector3[] v = mesh.vertices;
        var circleRes = vertsPerRing - 1;
        for (int j = 0; j < circleRes; j++)
        {
            int jn = j + 1;
            int a = baseIndex + j;
            int b = baseIndex + jn;
            if (front)
            {
                tris.Add(a); tris.Add(b); tris.Add(baseIndex); // fan
            }
            else
            {
                tris.Add(baseIndex); tris.Add(b); tris.Add(a); // reverse fan
            }
        }
    }
}
