using UnityEditor;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private const string VillaArt = "Assets/ChaseArt/VillaApproach/";

    private static void DressFirstVilla(Transform route)
    {
        var art = DoranGroup(route, "Villa 12 finishes");
        var brick = VillaMaterial("FiredBrick", new(4, 2));
        var wood = VillaMaterial("CrateBoards", new(1, 1));
        var zinc = VillaMaterial("FoldedZinc", new(2, 1));
        var roof = VillaMaterial("RoofAggregate", new(3, 4));
        var ivory = Finish("Chalk ivory");
        var steel = Finish("Dark trim");
        Transform house = null;
        foreach (var collider in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            if (collider.name == "Brick house" && Vector3.Distance(collider.transform.position, new Vector3(-23, 6.5f, -12)) < 0.1f)
                house = collider.transform;
        if (house == null) throw new System.InvalidOperationException("First villa collider missing");
        var crate = route.Find("Delivery crate");
        var porch = route.Find("Villa entrance porch");
        var canopy = route.Find("Porch roof");
        crate.GetComponent<Renderer>().sharedMaterial = wood;
        porch.GetComponent<Renderer>().sharedMaterial = brick;
        house.GetComponent<Renderer>().sharedMaterial = brick;
        foreach (Transform panel in route.parent)
            if (panel.name == "Villa masonry panel") panel.GetComponent<Renderer>().sharedMaterial = brick;

        Landing(crate, "Timber");
        Landing(porch, "Concrete");
        Landing(canopy, "Metal");
        Landing(house, "Concrete");
        Landing(route.Find("Courtyard service bay"), "Metal");
        // The cornice is slightly higher than the masonry top in the source scene.
        foreach (Transform part in house.parent)
            if (part.name == "Brick house cornice" && Mathf.Abs(part.position.z + 12) < 0.1f && part.GetComponent<Collider>())
                Landing(part, "Concrete");

        Trim(art, "Cast roof slab", new(-23, 13.014f, -12), new(10.06f, .06f, 24.06f), roof);
        Trim(art, "Folded standing seam canopy", new(-15.7f, 9.69f, -17.8f), new(4.86f, .14f, 7.26f), zinc);
        for (int i = 0; i < 7; i++)
            Trim(art, "Raised canopy fold", new(-15.7f, 9.78f, -20.8f + i), new(4.82f, .07f, .054f), ivory);
        Trim(art, "Canopy front gutter", new(-13.30f, 9.61f, -17.8f), new(.17f, .26f, 7.32f), steel);
        // Expose a steel frame and brackets on the existing side silhouette.
        foreach (float z in new[] { -21.44f, -14.16f })
        {
            Trim(art, "Canopy perimeter beam", new(-15.68f, 9.39f, z), new(4.8f, .34f, .14f), steel);
            for (int i = 0; i < 3; i++)
            {
                var brace = Trim(art, "Cantilever bracket", new(-17.1f + 1.45f * i, 8.73f, z),
                    new(.14f, 1.65f, .14f), steel);
                brace.transform.rotation = Quaternion.Euler(0, 0, -38f);
            }
        }
        Trim(art, "Porch sill", new(-11.2f, 5.94f, -17.8f), new(4.25f, .19f, 7.12f), ivory);
        Trim(art, "Recessed entry frame", new(-11.28f, 2.70f, -21.34f), new(2.82f, 5.35f, .09f), ivory);
        Trim(art, "Painted entry door", new(-11.28f, 2.64f, -21.41f), new(2.58f, 5.10f, .10f), steel);
        Trim(art, "Entry glazing", new(-11.28f, 3.56f, -21.49f), new(2.12f, 2.51f, .06f), Finish("Cloud blue"));
        Trim(art, "Entry pull", new(-10.39f, 2.18f, -21.55f), new(.095f, .84f, .10f), ivory);
        var number = GameObject.CreatePrimitive(PrimitiveType.Quad);
        number.name = "Enamel address plate";
        number.transform.SetParent(art, false);
        number.transform.position = new(-9.62f, 4.31f, -21.42f);
        number.transform.localScale = new(.98f, .56f, 1);
        number.GetComponent<Renderer>().sharedMaterial = VillaMaterial("VillaNumber", Vector2.one);
        Object.DestroyImmediate(number.GetComponent<Collider>());
        foreach (float x in new[] { -8.53f, -5.49f })
            Trim(art, "Crate steel strap", new(x, 1.16f, -17.8f), new(.14f, 2.36f, 6.03f), steel);

        void Landing(Transform support, string kind)
        {
            support.gameObject.AddComponent<VillaLandingSurface>().LandingClip =
                AssetDatabase.LoadAssetAtPath<AudioClip>(VillaArt + "Land" + kind + ".wav");
        }
    }

    private static Material VillaMaterial(string name, Vector2 tiles)
    {
        string path = VillaArt + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Finish("Chalk ivory")) { name = name, color = Color.white };
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(VillaArt + name + ".png");
        material.mainTextureScale = tiles;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
