using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NeonSling.Runtime.Gameplay
{
    /// <summary>
    /// Reads unified 1-touch / mouse pointer input via Unity 6 Input System.
    /// </summary>
    public sealed class InputReader : MonoBehaviour
    {
        private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>(8);

        public bool WasLaunchPressedThisFrame()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return false;
            }

            if (!pointer.press.wasPressedThisFrame)
            {
                return false;
            }

            return !IsPointerOverUI(pointer.position.ReadValue());
        }

        private bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            var eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            _raycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, _raycastResults);
            return _raycastResults.Count > 0;
        }
    }
}
