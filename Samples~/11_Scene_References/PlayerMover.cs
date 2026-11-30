using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._11_Scene_References
{
    // Moves in a circle in front of the injected camera, at the speed of the injected config
    public class PlayerMover : MonoBehaviour
    {
        [SerializeField] private float _distance = 10f;

        [Inject] private readonly Camera _camera;
        [Inject] private readonly GameConfig _config;

        private IInjectedObjectHandle _injectionHandle;

        private void Start()
        {
            _injectionHandle = Injector.Inject(this, InjectionLayerManager.GetRootLayer());
            Debug.Log($"{_config.PlayerName} moves at {_config.MoveSpeed} in front of {_camera.name}");
        }

        private void Update()
        {
            var angle = Time.time * _config.MoveSpeed / _distance;
            var offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 2f;
            transform.position = _camera.transform.position + _camera.transform.forward * _distance + offset;
        }

        private void OnDestroy()
        {
            _injectionHandle.Dispose();
        }
    }
}
