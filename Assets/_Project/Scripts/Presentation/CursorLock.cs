using UnityEngine;
using UnityEngine.InputSystem;

namespace Rush.Presentation
{
    public class CursorLock : MonoBehaviour
    {
        private void Start() => Lock(true);

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Lock(false);
            else if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                Lock(true);
        }

        private static void Lock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
