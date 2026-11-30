using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._11_Scene_References
{
    [CreateAssetMenu(menuName = "BetterInjectionSystem Samples/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [SerializeField] private string _playerName = "Player";
        [SerializeField] private float _moveSpeed = 5f;

        public string PlayerName => _playerName;
        public float MoveSpeed => _moveSpeed;
    }
}
