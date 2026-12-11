using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace LyokhaVR
{
    /// <summary>Seats the first tracked head pose once. After that the bus uses normal room-scale tracking.</summary>
    public sealed class BusPassengerPose : MonoBehaviour
    {
        public XROrigin Origin;
        public Vector3 Eye;
        float deadline;

        void OnEnable() => deadline = Time.unscaledTime + 1.2f;

        void LateUpdate()
        {
            var headset = InputSystem.GetDevice<XRHMD>();
            if (headset != null && headset.isTracked.isPressed)
            {
                Origin.MatchOriginUpCameraForward(Vector3.up, Origin.transform.forward);
                Origin.MoveCameraToWorldLocation(Eye);
                enabled = false;
            }
            else if (Time.unscaledTime >= deadline) enabled = false;
        }
    }
}
