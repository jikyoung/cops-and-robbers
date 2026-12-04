using System;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed class BoramaeAppearance : MonoBehaviour
    {
        [SerializeField] private Transform _blockout;
        [SerializeField] private GameObject _art;
        [SerializeField] private Renderer _floor;
        [SerializeField] private Material _blockoutFloor;
        [SerializeField] private Material _artFloor;
        [SerializeField] private Light _sun;

        private void Awake() => ShowArt(Array.IndexOf(Environment.GetCommandLineArgs(), "-b01-blockout") < 0);

        public void ShowArt(bool showArt)
        {
            _art.SetActive(showArt);
            foreach (var mesh in _blockout.GetComponentsInChildren<Renderer>(true)) mesh.enabled = !showArt;
            _floor.sharedMaterial = showArt ? _artFloor : _blockoutFloor;
            _sun.color = showArt ? new Color(1, 0.95f, 0.86f) : Color.white;
            _sun.intensity = showArt ? 1.22f : 1;
            _sun.shadows = showArt ? LightShadows.Soft : LightShadows.Hard;
        }
    }
}
