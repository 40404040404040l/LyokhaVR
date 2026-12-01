using UnityEngine;
namespace LyokhaVR
{
    /// <summary>CharacterController hits are separate from Rigidbody collision callbacks.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerDoorPusher : MonoBehaviour
    {
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var door = hit.collider.GetComponentInParent<HingedDoor>();
            if (door) door.Push(hit.point, hit.moveDirection);
        }
    }
}
