using System;
using UnityEngine;

// Scene references are shared by the round, guards, HUD and route checks.
[DefaultExecutionOrder(-450)]
public sealed class PursuitNeighborhood : MonoBehaviour
{
    public const string SceneName = "NeighborhoodPursuitV3";
    public static PursuitNeighborhood Current { get; private set; }

    [SerializeField] private Transform _home, _trophy, _hunterPost, _searchPost, _tin;
    [SerializeField] private Transform[] _hunterBlocks, _marketBlocks, _villaRoof, _marketRoof, _alarmExits;
    [SerializeField] private float _homeRadius = 6f, _trophyRadius = 5f;
    private Transform[] _allBlocks;
    public Vector3 Home => _home.position;
    public Vector3 Trophy => _trophy.position;
    public Vector3 Tin => _tin.position;
    public float HomeRadius => _homeRadius;
    public float TrophyRadius => _trophyRadius;
    public Transform[] AllBlocks => _allBlocks;
    public Transform[] MarketRoof => _marketRoof;
    public Transform[] VillaRoof => _villaRoof;
    public Transform[] Exits => _alarmExits;

    private void Awake()
    {
        Current = this;
        _allBlocks = new Transform[_hunterBlocks.Length + _marketBlocks.Length];
        _hunterBlocks.CopyTo(_allBlocks, 0);
        _marketBlocks.CopyTo(_allBlocks, _hunterBlocks.Length);
        var font = Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "Arial Unicode MS" }, 64);
        if (font == null) return;
        foreach (var sign in GetComponentsInChildren<TextMesh>())
        {
            if (!Array.Exists(sign.text.ToCharArray(), c => c >= '가' && c <= '힣')) continue;
            sign.font = font;
            sign.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }

    private void OnDestroy() { if (Current == this) Current = null; }
    public Transform Post(bool patrol) => patrol ? _searchPost : _hunterPost;
    public Transform[] Blocks(bool patrol, bool paired) => paired ? (patrol ? _marketBlocks : _hunterBlocks) : _allBlocks;

#if UNITY_EDITOR
    public void SetMap(Transform home, Transform trophy, Transform hunter, Transform search, Transform tin,
        Transform[] housing, Transform[] market, Transform[] villaRoof, Transform[] shopRoof, Transform[] exits)
    {
        _home = home; _trophy = trophy; _hunterPost = hunter; _searchPost = search; _tin = tin;
        _hunterBlocks = housing; _marketBlocks = market;
        _villaRoof = villaRoof; _marketRoof = shopRoof; _alarmExits = exits;
    }
#endif
}
