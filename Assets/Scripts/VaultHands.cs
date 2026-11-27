using UnityEngine;
using UnityEngine.Rendering;

// Local first-person arms. Their palms stay at the world-space grips while the body passes over.
public sealed class VaultHands : MonoBehaviour
{
    private GameObject _rig;
    private Material _sleeve, _glove, _cuff;
    private Transform _leftArm, _rightArm, _leftPalm, _rightPalm;

    public bool Planted { get; private set; }

    public void Show(Camera camera, VaultObstacle.Path path, float progress, bool carrying)
    {
        if (_rig == null) CreateRig();
        _rig.SetActive(true);
        float contact = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.03f, 0.24f, progress)) *
            (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.65f, 0.96f, progress)));
        Planted = progress >= 0.24f && progress <= 0.65f;
        Pose(camera, path.LeftGrip, path.Direction, contact, -1, _leftArm, _leftPalm);
        _rightArm.gameObject.SetActive(!carrying);
        _rightPalm.gameObject.SetActive(!carrying);
        if (!carrying) Pose(camera, path.RightGrip, path.Direction, contact, 1, _rightArm, _rightPalm);
    }

    public void Clear()
    {
        Planted = false;
        if (_rig != null) _rig.SetActive(false);
    }

    private void CreateRig()
    {
        _rig = new GameObject("First-person vault hands");
        _rig.transform.SetParent(transform, false);
        // Keep the rig in world scale despite the scaled sample character.
        float scale = Mathf.Abs(transform.lossyScale.x);
        _rig.transform.localScale = Vector3.one / scale;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        _sleeve = new Material(shader) { color = new Color(0.13f, 0.30f, 0.42f) };
        _glove = new Material(shader) { color = new Color(0.98f, 0.76f, 0.43f) };
        _cuff = new Material(shader) { color = new Color(0.33f, 0.58f, 0.66f) };
        _leftArm = Block("Left sleeve", _rig.transform, _sleeve);
        _rightArm = Block("Right sleeve", _rig.transform, _sleeve);
        _leftPalm = Hand(-1);
        _rightPalm = Hand(1);
    }

    private Transform Hand(int side)
    {
        var palm = new GameObject(side < 0 ? "Left palm" : "Right palm").transform;
        palm.SetParent(_rig.transform, false);
        Part("Glove", palm, _glove, new Vector3(0, 0, 0.02f), new Vector3(0.27f, 0.16f, 0.39f));
        Part("Thumb", palm, _glove, new Vector3(-side * 0.14f, -0.015f, -0.005f), new Vector3(0.09f, 0.12f, 0.2f));
        Part("Cuff", palm, _cuff, new Vector3(0, 0, -0.21f), new Vector3(0.25f, 0.22f, 0.14f));
        return palm;
    }

    private static void Pose(Camera camera, Vector3 grip, Vector3 forward, float contact, int side, Transform arm, Transform palm)
    {
        float screenX = side < 0 ? 0.26f : 0.74f;
        Vector3 reach = camera.ViewportToWorldPoint(new Vector3(screenX, 0.17f, 1.3f));
        Vector3 start = camera.ViewportToWorldPoint(new Vector3(screenX, -0.18f, 0.75f));
        palm.position = Vector3.Lerp(reach, grip, contact);
        palm.rotation = Quaternion.Slerp(camera.transform.rotation, Quaternion.LookRotation(forward), contact);
        Vector3 wrist = palm.position - palm.forward * 0.22f;
        Vector3 span = wrist - start;
        arm.SetPositionAndRotation(start + span * 0.5f, Quaternion.LookRotation(span));
        arm.localScale = new Vector3(0.24f, 0.22f, span.magnitude);
    }

    private static void Part(string name, Transform parent, Material material, Vector3 position, Vector3 scale)
    {
        Transform part = Block(name, parent, material);
        part.localPosition = position;
        part.localScale = scale;
    }

    private static Transform Block(string name, Transform parent, Material material)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        var collider = block.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        var renderer = block.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return block.transform;
    }

    private void OnDisable() => Clear();

    private void OnDestroy()
    {
        Destroy(_sleeve);
        Destroy(_glove);
        Destroy(_cuff);
    }
}
