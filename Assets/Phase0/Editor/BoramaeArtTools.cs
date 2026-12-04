using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private static Material BoramaeMaterial(string name, Color color, float smoothness = 0.16f)
    {
        string path = $"{BoramaeFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static GameObject BoramaeSolid(Transform blockout, Transform art, string name, Vector3 at, Vector3 size,
        Material paper, Material finish, float bevel)
    {
        var collision = GroundBox(blockout, name, at, size, paper);
        RoundedVisual(art, name, at, size, bevel, finish);
        return collision;
    }

    private static void BoramaePaving(Transform blockout, Transform art, string name, Vector3 at, Vector3 size,
        Material paper, Material finish)
    {
        Trim(blockout, name, at, size, paper);
        RoundedVisual(art, name, at, size, Mathf.Min(0.30f, size.y * 0.28f), finish,
            Mathf.Min(1.8f, Mathf.Min(size.x, size.z) * 0.14f));
    }

    private static void RoundedVisual(Transform art, string name, Vector3 at, Vector3 size, float bevel, Material finish,
        float corner = 0)
    {
        // Include dimensions so the per-tread bevel meshes have stable and distinct subasset names.
        string meshName = FormattableBoxName(name, size);
        var shape = new BoramaeMesh();
        Vector3 half = size * 0.5f;
        float radius = Mathf.Max(bevel, corner);
        var outer = RoundedRing(half.x, half.z, radius);
        var inset = RoundedRing(half.x - bevel, half.z - bevel, radius - bevel * 0.62f);
        for (int i = 0; i < outer.Length; i++)
        {
            int j = (i + 1) % outer.Length;
            Vector3 outward = (outer[i] + outer[j]).normalized;
            Vector3 lowA = outer[i] + Vector3.up * (-half.y + bevel);
            Vector3 lowB = outer[j] + Vector3.up * (-half.y + bevel);
            Vector3 highA = outer[i] + Vector3.up * (half.y - bevel);
            Vector3 highB = outer[j] + Vector3.up * (half.y - bevel);
            Vector3 topA = inset[i] + Vector3.up * half.y;
            Vector3 topB = inset[j] + Vector3.up * half.y;
            shape.Quad(lowA, lowB, highB, highA, outward);
            shape.Quad(highA, highB, topB, topA, outward + Vector3.up);
            shape.Quad(inset[i] - Vector3.up * half.y, inset[j] - Vector3.up * half.y, lowB, lowA, outward - Vector3.up);
            shape.Triangle(Vector3.up * half.y, topA, topB, Vector3.up);
            shape.Triangle(Vector3.down * half.y, inset[i] - Vector3.up * half.y, inset[j] - Vector3.up * half.y, Vector3.down);
        }
        BoramaeMeshObject(art, name, at, SaveApproachMesh(shape.ToMesh(meshName), BoramaeMeshPath), finish);
    }

    private static string FormattableBoxName(string name, Vector3 dimensions) =>
        System.FormattableString.Invariant($"B01 {name} {dimensions.x:F3}x{dimensions.y:F3}x{dimensions.z:F3}");

    private static Vector3[] RoundedRing(float halfX, float halfZ, float radius)
    {
        var ring = new Vector3[12];
        for (int corner = 0; corner < 4; corner++)
        {
            float signX = corner is 0 or 3 ? 1 : -1;
            float signZ = corner is 0 or 1 ? 1 : -1;
            Vector3 centre = new Vector3(signX * (halfX - radius), 0, signZ * (halfZ - radius));
            for (int step = 0; step < 3; step++)
            {
                float angle = (corner * 90 + step * 45) * Mathf.Deg2Rad;
                ring[corner * 3 + step] = centre + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            }
        }
        return ring;
    }

    private static void BoramaeRamp(Transform blockout, Transform art, string name, Vector3 foot, BoxCollider platform,
        float width, Material paper, Material finish)
    {
        var ramp = SolidApproach(blockout, name, foot, platform, width, paper, BoramaeMeshPath);
        var visual = BoramaeMeshObject(art, name, foot, ramp.GetComponent<MeshFilter>().sharedMesh, finish);
        visual.transform.rotation = ramp.transform.rotation;
    }

    private static void BoramaeMound(Transform blockout, Transform art, string name, Vector3 at, Vector2 axes, float height,
        Material paper, Material grass)
    {
        const int sides = 16;
        var mesh = new BoramaeMesh();
        var low = new Vector3[sides];
        var mid = new Vector3[sides];
        var high = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float angle = 2 * Mathf.PI * i / sides;
            float irregularity = 1 + 0.055f * Mathf.Sin(i * 2.41f);
            low[i] = new Vector3(axes.x * Mathf.Cos(angle), 0, axes.y * Mathf.Sin(angle)) * irregularity;
            mid[i] = low[i] * 0.70f + Vector3.up * (height * 0.66f);
            high[i] = low[i] * 0.35f + Vector3.up * height;
        }
        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            var outward = (low[i] + low[j]).normalized;
            mesh.Quad(low[i], low[j], mid[j], mid[i], outward + Vector3.up);
            mesh.Quad(mid[i], mid[j], high[j], high[i], outward + Vector3.up);
            mesh.Triangle(Vector3.up * height, high[i], high[j], Vector3.up);
            mesh.Triangle(Vector3.zero, low[i], low[j], Vector3.down);
        }
        var solid = SaveApproachMesh(mesh.ToMesh(name), BoramaeMeshPath);
        if (blockout != null)
            BoramaeMeshObject(blockout, name, at, solid, paper).AddComponent<MeshCollider>().sharedMesh = solid;
        BoramaeMeshObject(art, name, at, solid, grass);
    }

    private static void AddBoramaeDeckDetails(Transform art, Material teal, Material darkTeal, Material stone)
    {
        foreach (float x in new[] { -25.87f, 6.87f })
        {
            RoundedVisual(art, "Teal cantilever band", new Vector3(x, 7.47f, 2.5f), new Vector3(0.33f, 1.61f, 26.62f), 0.09f, teal);
            RoundedVisual(art, "Deck shadow reveal", new Vector3(x, 6.53f, 2.5f), new Vector3(0.32f, 0.24f, 26.28f), 0.07f, darkTeal);
        }
        foreach (float z in new[] { -10.87f, 15.87f })
        {
            RoundedVisual(art, "Teal cantilever front", new Vector3(-9.5f, 7.47f, z), new Vector3(32.65f, 1.61f, 0.33f), 0.09f, teal);
            RoundedVisual(art, "Deck base reveal", new Vector3(-9.5f, 0.35f, z), new Vector3(32.63f, 0.65f, 0.24f), 0.075f, stone);
        }
        foreach (float x in new[] { -21.8f, -14.5f, -7.2f })
            RoundedVisual(art, "Concrete joint inlay", new Vector3(x, 3.4f, 15.985f),
                new Vector3(0.12f, 5.52f, 0.06f), 0.019f, stone);
        foreach (float z in new[] { -7.1f, -3.2f, 0.6f, 4.0f })
            RoundedVisual(art, "Deck edge post cap", new Vector3(-24.9f, 9.46f, z), new Vector3(1.08f, 0.15f, 0.45f), 0.048f, darkTeal);
    }

    private static void CreateBoramaeTunnel(Transform blockout, Transform art, Material paper, Material orange, Material pale)
    {
        var at = new Vector3(-35.5f, 0, 24);
        var arch = SaveApproachMesh(BoramaeArch(29, 5.1f, 6.35f, 3.1f, "Tunnel shell"), BoramaeMeshPath);
        BoramaeMeshObject(blockout, "Tunnel shell", at, arch, paper).AddComponent<MeshCollider>().sharedMesh = arch;
        BoramaeMeshObject(art, "Orange tunnel shell", at, arch, orange);
        var trim = SaveApproachMesh(BoramaeArch(1.12f, 5.11f, 6.55f, 3.1f, "Tunnel rim"), BoramaeMeshPath);
        foreach (float x in new[] { -49.8f, -35.5f, -21.2f })
            BoramaeMeshObject(art, "Tunnel band", new Vector3(x, 0, 24), trim, pale);
        foreach (int side in new[] { -1, 1 })
            BoramaeSolid(blockout, art, "Tunnel footing", at + new Vector3(0, 1.55f, side * 5.725f),
                new Vector3(29, 3.1f, 1.25f), paper, orange, 0.18f);
    }

    private static Mesh BoramaeArch(float length, float inside, float outside, float spring, string name)
    {
        var shape = new BoramaeMesh();
        const int sides = 12;
        for (int i = 0; i < sides; i++)
        {
            float angleA = i * Mathf.PI / sides;
            float angleB = (i + 1) * Mathf.PI / sides;
            var radialA = new Vector3(0, Mathf.Sin(angleA), Mathf.Cos(angleA));
            var radialB = new Vector3(0, Mathf.Sin(angleB), Mathf.Cos(angleB));
            var prior = new Vector3(-length * 0.5f, spring, 0);
            var next = new Vector3(length * 0.5f, spring, 0);
            shape.Quad(prior + radialA * outside, prior + radialB * outside,
                next + radialB * outside, next + radialA * outside, radialA + radialB);
            shape.Quad(prior + radialA * inside, prior + radialB * inside,
                next + radialB * inside, next + radialA * inside, -radialA - radialB);
            shape.Quad(prior + radialA * inside, prior + radialA * outside,
                prior + radialB * outside, prior + radialB * inside, Vector3.left);
            shape.Quad(next + radialA * inside, next + radialA * outside,
                next + radialB * outside, next + radialB * inside, Vector3.right);
        }
        foreach (float side in new[] { -1f, 1f })
            shape.Quad(new Vector3(-length * 0.5f, spring, inside * side), new Vector3(-length * 0.5f, spring, outside * side),
                new Vector3(length * 0.5f, spring, outside * side), new Vector3(length * 0.5f, spring, inside * side), Vector3.down);
        return shape.ToMesh(name);
    }

    private static void AddBoramaeCanopies(Transform art, Material timber, Material leaf, Material lightLeaf)
    {
        var grove = DoranGroup(art, "Park canopy");
        var canopy = new BoramaeMesh();
        const int sides = 12;
        Vector3[] belt = new Vector3[sides];
        Vector3[] shoulder = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = 2 * Mathf.PI * i / sides;
            belt[i] = new Vector3(Mathf.Cos(a), -0.17f + 0.10f * Mathf.Sin(i * 3), Mathf.Sin(a));
            shoulder[i] = new Vector3(Mathf.Cos(a + 0.21f) * 0.72f, 0.51f + 0.08f * Mathf.Cos(i * 2), Mathf.Sin(a + 0.21f) * 0.72f);
        }
        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            Vector3 outward = (belt[i] + belt[j]).normalized;
            canopy.Quad(belt[i], belt[j], shoulder[j], shoulder[i], outward);
            canopy.Triangle(shoulder[i], shoulder[j], new Vector3(0.12f, 0.95f, -0.08f), Vector3.up + outward);
            canopy.Triangle(belt[i], belt[j], new Vector3(-0.08f, -0.89f, 0.02f), Vector3.down + outward);
        }
        var form = SaveApproachMesh(canopy.ToMesh("Faceted park canopy"), BoramaeMeshPath);
        var positions = new Vector3[]
        {
            new Vector3(-66, 0, 44), new Vector3(-60, 0, 51), new Vector3(-45, 0, 52),
            new Vector3(-30, 0, 54), new Vector3(-17, 0, 50), new Vector3(1, 0, 53), new Vector3(18, 0, 52),
            new Vector3(35, 0, 54), new Vector3(52, 0, 50), new Vector3(64, 0, 43),
            new Vector3(-61, 0, 6), new Vector3(-64, 0, -9), new Vector3(-58, 0, -22),
            new Vector3(-49, 0, -41), new Vector3(-27, 0, -44), new Vector3(13, 0, -43),
            new Vector3(29, 0, -46), new Vector3(60, 0, -10), new Vector3(64, 0, 15)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 ground = positions[i];
            float width = 3.9f + (i % 4) * 0.40f;
            float height = 7.5f + (i % 3) * 0.65f;
            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Park tree trunk";
            stem.transform.SetParent(grove, false);
            stem.transform.position = ground + Vector3.up * (height * 0.43f);
            stem.transform.localScale = new Vector3(0.76f, height * 0.48f, 0.76f);
            stem.GetComponent<Renderer>().sharedMaterial = timber;
            Object.DestroyImmediate(stem.GetComponent<Collider>());
            var crown = BoramaeMeshObject(grove, "Park tree crown", ground + Vector3.up * height, form, i % 3 == 0 ? lightLeaf : leaf);
            crown.transform.localScale = new Vector3(width, 4.75f, width * 0.92f);
            crown.transform.rotation = Quaternion.Euler(0, i * 31, 0);
            if (i % 3 == 1)
            {
                var lobe = BoramaeMeshObject(grove, "Asymmetric crown lobe", ground + new Vector3(width * 0.48f, height + 0.7f, 0),
                    form, lightLeaf);
                lobe.transform.localScale = new Vector3(width * 0.66f, 3.2f, width * 0.65f);
                lobe.transform.rotation = Quaternion.Euler(0, i * 31 + 23, 0);
            }
        }
    }

    private static GameObject BoramaeMeshObject(Transform parent, string name, Vector3 at, Mesh mesh, Material material)
    {
        var shape = new GameObject(name);
        shape.transform.SetParent(parent, false);
        shape.transform.position = at;
        shape.AddComponent<MeshFilter>().sharedMesh = mesh;
        shape.AddComponent<MeshRenderer>().sharedMaterial = material;
        return shape;
    }

    private sealed class BoramaeMesh
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            int begin = _vertices.Count;
            _vertices.AddRange(new[] { a, b, c });
            bool forward = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0;
            _triangles.AddRange(new[] { begin, begin + (forward ? 1 : 2), begin + (forward ? 2 : 1) });
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Triangle(a, b, c, outward);
            Triangle(a, c, d, outward);
        }

        public Mesh ToMesh(string name)
        {
            var result = new Mesh { name = name };
            result.SetVertices(_vertices);
            result.SetTriangles(_triangles, 0);
            result.RecalculateNormals();
            result.RecalculateBounds();
            return result;
        }
    }
}
