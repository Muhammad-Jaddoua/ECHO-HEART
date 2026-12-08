using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoheart.World
{
    /// <summary>
    /// Testing aid: press F6 to F9 in Play mode to drop a boss theme around the camera, F5 to remove it.
    /// Does nothing in a release build.
    /// </summary>
    public sealed class ThemePreview : MonoBehaviour
    {
        [Tooltip("Zone prefabs for F6, F7, F8, F9.")]
        [SerializeField] private GameObject[] _themes;

        private GameObject _shown;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !(Application.isEditor || Debug.isDebugBuild)) return;
            if (keyboard.f5Key.wasPressedThisFrame) Show(-1);
            else if (keyboard.f6Key.wasPressedThisFrame) Show(0);
            else if (keyboard.f7Key.wasPressedThisFrame) Show(1);
            else if (keyboard.f8Key.wasPressedThisFrame) Show(2);
            else if (keyboard.f9Key.wasPressedThisFrame) Show(3);
        }

        public void Show(int index)
        {
            if (_shown != null) Destroy(_shown);
            if (_themes == null || index < 0 || index >= _themes.Length || _themes[index] == null) return;
            var player = FindFirstObjectByType<Echoheart.Player.PlayerMotor>();
            Vector3 at = player != null ? player.transform.position : transform.position;
            _shown = Instantiate(_themes[index], at, Quaternion.identity);
        }
    }
}
