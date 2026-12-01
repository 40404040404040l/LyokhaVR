using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace LyokhaVR
{
    /// <summary>Include the top of the head above the eyes while preserving tracked crouching.</summary>
    public sealed class PlayerBodyManipulator : CharacterControllerBodyManipulator
    {
        public float EyesToCrown = .12f;
        public override CollisionFlags MoveBody(Vector3 motion)
        {
            if (linkedBody == null || characterController == null) return CollisionFlags.None;
            var ground = linkedBody.GetBodyGroundLocalPosition();
            float height = Mathf.Max(characterController.radius * 2,
                linkedBody.xrOrigin.CameraInOriginSpaceHeight - ground.y + EyesToCrown);
            characterController.height = height;
            characterController.center = new Vector3(ground.x,
                ground.y + height * .5f + characterController.skinWidth, ground.z);
            if (characterController.enabled) return characterController.Move(motion);
            linkedBody.originTransform.position += motion;
            return CollisionFlags.None;
        }
    }
}
