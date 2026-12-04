using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private const string TerraceMeshPath = "Assets/ChaseArt/TerraceApproach.asset";
    private static readonly Vector3 TerraceRise = new Vector3(-8.6f, 7, 0);

    private static GameObject AddNeighborhoodChase(Transform arena)
    {
        var district = new GameObject("Neighborhood chase");
        district.transform.SetParent(arena, false);
        var root = district.transform;
        var stone = Finish("Pavement");
        var painted = Finish("Clay coping");

        // The solid walking surfaces coincide with the visible routes. Their ends overlap the landings.
        Slope(root, "Court service ramp", new Vector3(27, 0, 8), new Vector3(17.35f, 7, 8), 4.4f, stone);
        Slope(root, "West house roof access", new Vector3(18.5f, 0, -22.5f), new Vector3(18.5f, 7.735f, -10.08f), 4.2f, stone);
        Slope(root, "East house roof access", new Vector3(33.5f, 0, -22.5f), new Vector3(33.5f, 7.735f, -10.08f), 4.2f, stone);
        Slope(root, "Crate loading ramp", new Vector3(-18, 0, -16.5f), new Vector3(-18, 6.8f, -25.92f), 4.2f, stone);
        Slope(root, "Raised planter steps", new Vector3(-24, 0, -20), new Vector3(-24, 3.2f, -25.92f), 4.2f, stone);
        GroundBox(root, "Terracotta wall coping", new Vector3(-12, 6.4f, -8), new Vector3(7, 0.2f, 2.45f), painted);
        Slope(root, "Terracotta wall access", new Vector3(2.5f, 0, -8), new Vector3(-8.62f, 6.5f, -8), 2.8f, painted);
        var terrace = new GameObject("Playground terrace ramp");
        terrace.transform.SetParent(root, false);
        terrace.AddComponent<MeshFilter>();
        terrace.AddComponent<MeshRenderer>().sharedMaterial = stone;
        SetTerraceApproach(terrace);
        GroundBox(root, "Center wall landing", new Vector3(0, 6.88f, 6.35f), new Vector3(3.25f, 0.24f, 3.3f), stone);
        Slope(root, "Center wall access", new Vector3(0, 0, 19.2f), new Vector3(0, 7, 7.88f), 3.2f, stone);

        // The playable boundary extends above the adjacent roofs.
        AddBoundary(root, new Vector3(-42, 12, 0), new Vector3(1, 8, 70));
        AddBoundary(root, new Vector3(42, 12, 0), new Vector3(1, 8, 70));
        AddBoundary(root, new Vector3(0, 12, -35), new Vector3(84, 8, 1));
        AddBoundary(root, new Vector3(0, 12, 35), new Vector3(84, 8, 1));

        DressParkCorner(root, arena);
        return district;
    }

    private static void DressParkCorner(Transform root, Transform arena)
    {
        var props = new GameObject("Playground lane finishes").transform;
        props.SetParent(root, false);
        var clay = Finish("Clay wall");
        var ink = Finish("Dark trim");
        var green = Finish("Fence green");
        var cream = Finish("Chalk ivory");
        var ochre = Finish("Ochre canvas");

        Trim(props, "Paved alley edge", new Vector3(-35.7f, 0.037f, 11.2f), new Vector3(11.0f, 0.05f, 26), Finish("Pavement"));
        Trim(props, "Playground edge line", new Vector3(-32.2f, 0.069f, 12), new Vector3(0.16f, 0.025f, 22.8f), cream);
        Trim(props, "Clay garden wall", new Vector3(-41.48f, 2.25f, 17), new Vector3(0.23f, 4.5f, 19.5f), clay);
        Trim(props, "Ivory coping", new Vector3(-41.34f, 4.50f, 17), new Vector3(0.42f, 0.32f, 19.5f), cream);
        for (int course = 1; course <= 5; course++)
            Trim(props, "Brick joint", new Vector3(-41.35f, course * 0.72f, 17), new Vector3(0.035f, 0.055f, 19.25f), Finish("Clay coping"));

        foreach (float z in new[] { 11.8f, 18.9f })
        {
            Trim(props, "Gate pier", new Vector3(-40.95f, 2.4f, z), new Vector3(0.85f, 4.8f, 0.85f), clay);
            Trim(props, "Gate pier cap", new Vector3(-40.95f, 4.85f, z), new Vector3(1, 0.22f, 1), cream);
        }
        Trim(props, "Garden gate", new Vector3(-41.06f, 1.98f, 15.35f), new Vector3(0.38f, 3.96f, 6.45f), green);
        for (int board = 0; board < 8; board++)
            Trim(props, "Gate panels", new Vector3(-40.85f, 2.03f, 12.55f + board * 0.8f), new Vector3(0.08f, 3.84f, 0.055f), ink);
        Trim(props, "Gate handle", new Vector3(-40.80f, 2.1f, 15.64f), new Vector3(0.17f, 0.16f, 0.48f), ochre);
        Trim(props, "House number plate", new Vector3(-40.48f, 3.67f, 18.89f), new Vector3(0.11f, 0.64f, 0.59f), Finish("Cloud blue"));

        var house = Object.Instantiate(arena.Find("Playground Lane").Find("West house").gameObject, props);
        house.name = "House beyond the garden wall";
        house.transform.SetPositionAndRotation(new Vector3(-48.4f, 1.1f, 15.4f), Quaternion.Euler(0, 84, 0));
        house.transform.localScale = Vector3.one * 10.3f;

        var slide = Object.Instantiate(arena.Find("Playground Lane").Find("Slide").gameObject, props);
        slide.name = "Playground display slide";
        slide.transform.SetPositionAndRotation(new Vector3(-36.0f, 0.2f, 8.8f), Quaternion.Euler(0, 85, 0));
        slide.transform.localScale = Vector3.one * 1.25f;
        foreach (var decorative in props.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(decorative);

        Trim(props, "Bench seat", new Vector3(-39.35f, 1.01f, 20.4f), new Vector3(1.08f, 0.19f, 3.35f), Finish("Chestnut"));
        Trim(props, "Bench back", new Vector3(-39.77f, 1.59f, 20.4f), new Vector3(0.19f, 1.1f, 3.35f), Finish("Chestnut"));
        foreach (float z in new[] { 19.25f, 21.55f })
            Trim(props, "Bench legs", new Vector3(-39.32f, 0.46f, z), new Vector3(0.87f, 0.91f, 0.17f), ink);

        Pot(props, new Vector3(-39.4f, 0, 10.5f), clay, Finish("Fern jacket"));
        Pot(props, new Vector3(-39.2f, 0, 22.9f), clay, Finish("Fern jacket"));
        Trim(props, "Green recycling box", new Vector3(-39.5f, 0.62f, 24.42f), new Vector3(1.0f, 1.24f, 1.12f), green);
        Trim(props, "Recycling box lid", new Vector3(-39.5f, 1.27f, 24.42f), new Vector3(1.15f, 0.14f, 1.23f), ink);
        Trim(props, "Utility pole", new Vector3(-40.15f, 4.85f, 6.0f), new Vector3(0.30f, 9.7f, 0.30f), ink);
        Trim(props, "Pole crossbar", new Vector3(-40.15f, 8.7f, 6.0f), new Vector3(1.6f, 0.15f, 0.22f), ink);
        Trim(props, "Overhead utility line", new Vector3(-40.4f, 8.9f, 14.7f), new Vector3(0.055f, 0.055f, 17.4f), ink);

        // Painted nosings and the side strip make the climbable edge and the walking ramp readable.
        var ramp = root.Find("Playground terrace ramp");
        for (int step = 1; step <= 10; step++)
        {
            var line = Trim(props, "Terrace ramp tread stripe", ramp.position,
                new Vector3(2.82f, 0.035f, 0.075f), cream);
            PlaceTerraceStripe(line.transform, ramp, step);
        }
        Trim(props, "Terrace brick face", new Vector3(-29, 3.25f, 15.47f), new Vector3(5.05f, 6.5f, 0.13f), clay);
        Trim(props, "Terrace lower plinth", new Vector3(-29, 0.38f, 15.38f), new Vector3(5.10f, 0.76f, 0.14f), ink);
        Trim(props, "Terrace climb lip", new Vector3(-29, 6.89f, 15.47f), new Vector3(5.09f, 0.16f, 0.18f), ochre);
    }

    private static void Pot(Transform parent, Vector3 at, Material pot, Material leaves)
    {
        var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = "Terracotta planter";
        cylinder.transform.SetParent(parent);
        cylinder.transform.position = at + Vector3.up * 0.55f;
        cylinder.transform.localScale = new Vector3(1.08f, 0.55f, 1.08f);
        cylinder.GetComponent<Renderer>().sharedMaterial = pot;
        Object.DestroyImmediate(cylinder.GetComponent<Collider>());
        Trim(parent, "Planter foliage", at + Vector3.up * 1.14f, new Vector3(0.94f, 0.32f, 0.89f), leaves);
    }

    private static void LightNeighborhood(Light sun)
    {
        sun.transform.rotation = Quaternion.Euler(39, -42, 0);
        sun.color = new Color(1f, 0.89f, 0.76f);
        sun.intensity = 1.12f;
        sun.shadowStrength = 0.66f;
    }

    private static Material Finish(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/ChaseArt/Finishes/{name}.mat");

    private static void PlaceTerraceStripe(Transform stripe, Transform ramp, int step)
    {
        var rotation = Quaternion.LookRotation(TerraceRise, Vector3.up);
        stripe.SetPositionAndRotation(ramp.position + TerraceRise * (step / 11f) + rotation * Vector3.up * 0.012f, rotation);
    }

    private static void SetTerraceApproach(GameObject ramp)
    {
        ramp.transform.localPosition = new Vector3(-15.4f, 0, 17);
        ramp.transform.localRotation = Quaternion.identity;
        ramp.transform.localScale = Vector3.one;
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(TerraceMeshPath);
        if (mesh == null)
        {
            mesh = BuildTerraceApproachMesh();
            AssetDatabase.CreateAsset(mesh, TerraceMeshPath);
        }
        ramp.GetComponent<MeshFilter>().sharedMesh = mesh;
        ramp.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    private static Mesh BuildTerraceApproachMesh() =>
        BuildApproachMesh("Playground terrace approach", TerraceRise, -11.12f, 3f);

    private static Mesh BuildApproachMesh(string name, Vector3 rise, float landingEnd, float width)
    {
        float side = -width * 0.5f;
        Vector3 toe = new Vector3(0, 0, side);
        Vector3 baseEnd = new Vector3(landingEnd, 0, side);
        Vector3 deckEnd = new Vector3(landingEnd, rise.y, side);
        Vector3 crest = rise + toe;
        Vector3 across = Vector3.forward * width;
        var vertices = new List<Vector3>(24);
        var triangles = new List<int>(36);

        AddFace(toe, baseEnd, deckEnd, crest);
        AddFace(toe + across, crest + across, deckEnd + across, baseEnd + across);
        AddFace(toe, toe + across, baseEnd + across, baseEnd);
        AddFace(baseEnd, baseEnd + across, deckEnd + across, deckEnd);
        AddFace(toe, crest, crest + across, toe + across);
        AddFace(crest, deckEnd, deckEnd + across, crest + across);

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;

        void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int first = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }
    }

    private static void Slope(Transform parent, string name, Vector3 foot, Vector3 landing, float width, Material material)
    {
        Quaternion rotation = Quaternion.LookRotation(landing - foot, Vector3.up);
        Vector3 centre = (foot + landing) * 0.5f - rotation * Vector3.up * 0.15f;
        var ramp = GroundBox(parent, name, centre, new Vector3(width, 0.3f, Vector3.Distance(foot, landing) + 0.12f), material);
        ramp.transform.rotation = rotation;
    }

    private static void AddBoundary(Transform parent, Vector3 centre, Vector3 size)
    {
        var objectWithCollider = new GameObject("Airborne boundary");
        objectWithCollider.transform.SetParent(parent);
        objectWithCollider.transform.position = centre;
        objectWithCollider.AddComponent<BoxCollider>().size = size;
    }

    private static GameObject GroundBox(Transform parent, string name, Vector3 at, Vector3 size, Material material)
    {
        var box = Box(parent, name, at, size);
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private static GameObject Trim(Transform parent, string name, Vector3 at, Vector3 size, Material material)
    {
        var art = GroundBox(parent, name, at, size, material);
        Object.DestroyImmediate(art.GetComponent<Collider>());
        return art;
    }
}
