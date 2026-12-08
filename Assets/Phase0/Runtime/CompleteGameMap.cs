using CopsAndRobbers.Phase0;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// Scene-local landmarks. The server checks the fixed floor positions independently of these visuals.
public sealed class CompleteGameMap : MonoBehaviour
{
    public static Vector3 TrophyPosition => PursuitNeighborhood.Current != null ? PursuitNeighborhood.Current.Trophy : new Vector3(-24, 0, 41);
    public static Vector3 HomePosition => PursuitNeighborhood.Current != null ? PursuitNeighborhood.Current.Home : new Vector3(0, 0, -43);
    private static readonly Color Blue = new(0.075f, 0.23f, 0.47f);
    private static readonly Color Green = new(0.05f, 0.40f, 0.29f);
    private static readonly Color Gold = new(1f, 0.69f, 0.105f);
    private static readonly Color Cream = new(0.96f, 0.93f, 0.76f);
    private static CompleteGameMap _current;
    private readonly (Transform label, Vector3 centre)[] _signs = new (Transform, Vector3)[2];
    private Material _paint;
    private Transform _cup;
    private AudioSource _siren;
    private AudioClip _alarm;
    private MaterialPropertyBlock _tint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!CompleteGameMode.Active || ChaseArena.Instance == null || _current != null) return;
        ChaseArena.Instance.gameObject.AddComponent<CompleteGameMap>();
    }

    private void Awake()
    {
        _tint = new MaterialPropertyBlock();
        _current = this;
        _paint = transform.Find("Floor").GetComponent<Renderer>().sharedMaterial;
        _signs[0] = BuildStand(TrophyPosition, Blue, "POLICE", 1);
        _signs[1] = BuildStand(HomePosition, Green, "HIDEOUT", -1);
        var flag = new GameObject("아지트 귀환 깃발").transform;
        flag.SetParent(transform);
        flag.position = HomePosition + new Vector3(-3.2f, 0, -3.65f);
        Shape(flag, "깃대", PrimitiveType.Cylinder, Vector3.up * 9, new(.28f, 9, .28f), Cream);
        Shape(flag, "초록 깃발", PrimitiveType.Cube, new(2.4f, 16.0f, 0), new(4.8f, 3.4f, .22f), new Color(.09f, .77f, .45f));
        Shape(flag, "흰 띠", PrimitiveType.Cube, new(1.05f, 16.0f, 0), new(.62f, 3.41f, .25f), Cream);
        var station = new GameObject("Trophy pedestal").transform;
        station.SetParent(transform);
        station.position = TrophyPosition;
        Shape(station, "Pedestal foot", PrimitiveType.Cylinder, Vector3.up * 0.21f, new(2.9f, 0.17f, 2.9f), Blue);
        Shape(station, "Pedestal", PrimitiveType.Cylinder, Vector3.up * 1.02f, new(1.9f, 0.68f, 1.9f), Cream);
        Shape(station, "Cap", PrimitiveType.Cylinder, Vector3.up * 1.76f, new(2.35f, 0.12f, 2.35f), Blue);

        _cup = new GameObject("Golden trophy").transform;
        _cup.SetParent(station, false);
        _cup.localPosition = Vector3.up * 1.89f;
        Shape(_cup, "Foot", PrimitiveType.Cylinder, Vector3.up * 0.09f, new(1.1f, 0.095f, 1.1f), Gold);
        Shape(_cup, "Stem", PrimitiveType.Cylinder, Vector3.up * 0.47f, new(0.3f, 0.35f, 0.3f), Gold);
        Shape(_cup, "Bowl", PrimitiveType.Sphere, Vector3.up * 1.36f, new(1.55f, 1.53f, 1.55f), Gold);
        Shape(_cup, "Rim", PrimitiveType.Cylinder, Vector3.up * 1.76f, new(1.6f, 0.18f, 1.6f), Gold);
        Shape(_cup, "Inner bowl", PrimitiveType.Cylinder, Vector3.up * 1.95f, new(1.3f, 0.025f, 1.3f), new(0.46f, 0.22f, 0.02f));
        foreach (float side in new[] { -1f, 1f })
        {
            Shape(_cup, "Handle top", PrimitiveType.Cube, new(side * 0.83f, 1.68f, 0), new(0.7f, 0.17f, 0.19f), Gold);
            Shape(_cup, "Handle side", PrimitiveType.Cube, new(side * 1.08f, 1.43f, 0), new(0.18f, 0.49f, 0.19f), Gold);
            var lower = Shape(_cup, "Handle return", PrimitiveType.Cube, new(side * 0.86f, 1.10f, 0), new(0.60f, 0.16f, 0.19f), Gold);
            lower.localRotation = Quaternion.Euler(0, 0, side * 27);
        }
        _siren = station.gameObject.AddComponent<AudioSource>();
        _siren.playOnAwake = false;
        _siren.spatialBlend = 0.38f;
        _siren.maxDistance = 90;
        _alarm = ChaseAudio.Make("Trophy alarm", 0.16f, 620, 930, 620, 930, 0, 620, 930, 620, 930);
    }

    private (Transform, Vector3) BuildStand(Vector3 position, Color color, string title, int back)
    {
        var group = new GameObject(title).transform;
        group.SetParent(transform);
        group.position = position;
        float signOffset = PursuitNeighborhood.Current != null && back < 0 ? 8f : 0f;
        // A flat painted recovery area stays open to approaches from every side.
        for (int i = -1; i <= 1; i += 2)
        {
            Shape(group, "Mark", PrimitiveType.Cube, new(i * 3, 0.095f, 0), new(0.24f, 0.055f, 6), color);
            Shape(group, "Mark", PrimitiveType.Cube, new(0, 0.095f, i * 3), new(6, 0.055f, 0.24f), color);
            Shape(group, "Post", PrimitiveType.Cube, new(signOffset + i * 3.12f, 2.7f, back * 3.65f), new(0.22f, 5.4f, 0.22f), color);
        }
        Shape(group, "Station sign", PrimitiveType.Cube, new(signOffset, 5.56f, back * 3.65f), new(7.5f, 1.68f, 0.34f), color);
        Shape(group, "Light strip", PrimitiveType.Cube, new(signOffset, 6.46f, back * 3.65f), new(7.5f, 0.12f, 0.42f), Cream);
        var letters = new GameObject(title).AddComponent<TextMesh>();
        letters.transform.SetParent(group, false);
        letters.anchor = TextAnchor.MiddleCenter;
        letters.alignment = TextAlignment.Center;
        letters.characterSize = 0.16f;
        letters.fontSize = 52;
        letters.fontStyle = FontStyle.Bold;
        letters.color = Cream;
        letters.text = title;
        return (letters.transform, position + new Vector3(signOffset, 5.56f, back * 3.65f));
    }

    private void OnEnable() => RenderPipelineManager.beginCameraRendering += FaceSigns;
    private void OnDisable() => RenderPipelineManager.beginCameraRendering -= FaceSigns;

    private void FaceSigns(ScriptableRenderContext context, Camera camera)
    {
        foreach (var (label, centre) in _signs)
        {
            float side = camera.transform.position.z < centre.z ? -1f : 1f;
            label.SetPositionAndRotation(centre + Vector3.forward * (side * 0.19f),
                side < 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0));
        }
    }

    private Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 offset, Vector3 scale, Color color)
    {
        var shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = offset;
        shape.transform.localScale = scale;
        var collider = shape.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        var renderer = shape.GetComponent<Renderer>();
        renderer.sharedMaterial = _paint;
        _tint.SetColor("_BaseColor", color);
        _tint.SetColor("_Color", color);
        renderer.SetPropertyBlock(_tint);
        return shape.transform;
    }

    internal static void SoundAlarm()
    {
        if (_current != null) _current._siren.PlayOneShot(_current._alarm, 0.90f);
    }

    private void Update()
    {
        bool show = CoreRound.Current?.RecoveredTrophy != true;
        if (_cup.gameObject.activeSelf != show) _cup.gameObject.SetActive(show);
    }

    private void OnDestroy()
    {
        if (_alarm != null) Destroy(_alarm);
        if (_current == this) _current = null;
    }
}
