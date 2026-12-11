using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LyokhaVR
{
    /// <summary>A real hinged body. Grip pulls the contact point; collisions push the same body.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(HingeJoint), typeof(XRGrabInteractable))]
    public sealed class HingedDoor : MonoBehaviour
    {
        public Transform Hinge;
        public float OpenAngle = 105;
        public Collider[] MountColliders;
        public Rigidbody Body { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        public float Angle => joint ? joint.angle : 0;
        public bool IsOpen => Mathf.Abs(Angle) > 25;
        HingeJoint joint;
        Transform hand;
        Vector3 contactLocal, handOffset, desktopTarget;
        bool desktopHeld, pastLatch;
        AudioSource latch;

        void Awake()
        {
            Hinge = transform;
            Body = GetComponent<Rigidbody>(); joint = GetComponent<HingeJoint>();
            Grab = GetComponent<XRGrabInteractable>();
            Grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            Grab.trackPosition = false; Grab.trackRotation = false;
            Grab.throwOnDetach = false; Grab.useDynamicAttach = true;
            if (MountColliders != null)
                foreach (var panel in GetComponentsInChildren<Collider>())
                    foreach (var mount in MountColliders) if (mount) Physics.IgnoreCollision(panel, mount);
            Grab.selectEntered.AddListener(OnGrip); Grab.selectExited.AddListener(OnRelease);
        }
        void Start()
        {
            pastLatch = Mathf.Abs(Angle) > 5f;
            var clip = Resources.Load<AudioClip>("GameplayAudio/DoorLatch");
            if (!clip) return;
            latch = gameObject.AddComponent<AudioSource>();
            latch.clip = clip;
            latch.playOnAwake = false;
            latch.spatialBlend = 1;
            latch.dopplerLevel = 0;
            latch.minDistance = 1.3f;
            latch.maxDistance = 7;
            latch.rolloffMode = AudioRolloffMode.Linear;
            latch.volume = .69f;
            latch.priority = 130;
        }

        void LateUpdate()
        {
            float angle = Mathf.Abs(Angle);
            if (pastLatch ? angle > 3f : angle < 8f) return;
            pastLatch = !pastLatch;
            if (!latch) return;
            latch.pitch = pastLatch ? 1f : .95f;
            latch.Play();
        }

        void OnGrip(SelectEnterEventArgs args)
        {
            hand = args.interactorObject.GetAttachTransform(Grab);
            var collider = GetComponentInChildren<Collider>();
            var contact = collider.ClosestPoint(hand.position);
            contactLocal = transform.InverseTransformPoint(contact);
            handOffset = hand.InverseTransformPoint(contact);
        }
        void OnRelease(SelectExitEventArgs args) { hand = null; }
        public void BeginDesktopGrab(Vector3 point)
        {
            desktopHeld = true; contactLocal = transform.InverseTransformPoint(point); desktopTarget = point;
        }
        public void MoveDesktopGrab(Vector3 target) { desktopTarget = target; }
        public void EndDesktopGrab() { desktopHeld = false; }
        void FixedUpdate()
        {
            if (!desktopHeld && !hand) return;
            var point = transform.TransformPoint(contactLocal);
            var target = hand ? hand.TransformPoint(handOffset) : desktopTarget;
            var axis = transform.TransformDirection(joint.axis).normalized;
            var currentRadius = Vector3.ProjectOnPlane(point - transform.position, axis);
            var desiredRadius = Vector3.ProjectOnPlane(target - transform.position, axis);
            if (currentRadius.sqrMagnitude < .001f || desiredRadius.sqrMagnitude < .001f) return;
            float error = Vector3.SignedAngle(currentRadius, desiredRadius, axis) * Mathf.Deg2Rad;
            float speed = Vector3.Dot(Body.angularVelocity, axis);
            Body.WakeUp();
            Body.AddTorque(axis * Mathf.Clamp(error * 160 - speed * 25, -100, 100), ForceMode.Force);
        }
        public void Push(Vector3 point, Vector3 direction)
        {
            if (!Body) return;
            var axis = transform.TransformDirection(joint.axis).normalized;
            float impulse = Vector3.Dot(Vector3.Cross(point - transform.position,
                Vector3.ProjectOnPlane(direction, axis)), axis) * 6;
            Body.WakeUp();
            Body.AddTorque(axis * impulse, ForceMode.Impulse);
        }
        void OnDisable() { hand = null; desktopHeld = false; }
        void OnDestroy()
        {
            if (!Grab) return;
            Grab.selectEntered.RemoveListener(OnGrip); Grab.selectExited.RemoveListener(OnRelease);
        }
    }
}
