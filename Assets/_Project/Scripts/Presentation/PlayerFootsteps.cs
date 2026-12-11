using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LyokhaVR
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerFootsteps : MonoBehaviour
    {
        readonly AudioClip[] clips = new AudioClip[6];
        CharacterController body;
        AudioSource audioSource;
        Func<bool> canWalk;
        Vector3 lastPosition;
        float strideDistance, nextStep;
        int previous = -1;

        public void Initialize(Func<bool> allowWalking)
        {
            canWalk = allowWalking;
            body = GetComponent<CharacterController>();
            lastPosition = transform.position;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = .07f;
            audioSource.volume = .29f;
            audioSource.priority = 175;
            audioSource.dopplerLevel = 0;
            for (int i = 0; i < clips.Length; i++)
                clips[i] = Resources.Load<AudioClip>("GameplayAudio/Step" + (i + 1));
        }

        void LateUpdate()
        {
            var moved = transform.position - lastPosition;
            lastPosition = transform.position;
            float dt = Time.deltaTime;
            if (canWalk == null || !canWalk() || !body.enabled || dt <= 0 ||
                moved.sqrMagnitude > Mathf.Pow(.07f + 6f * dt, 2))
            {
                strideDistance = 0;
                return;
            }

            var horizontal = new Vector2(moved.x, moved.z).magnitude;
            if (horizontal < dt * .16f || !OnFloor())
            {
                strideDistance = 0;
                return;
            }

            float stride = previous < 0 || Time.time > nextStep + .55f
                ? .32f : Mathf.Clamp(.50f + .255f * horizontal / dt, .65f, 1.65f);
            strideDistance += horizontal;
            if (strideDistance < stride || Time.time < nextStep) return;
            strideDistance -= stride;
            nextStep = Time.time + .23f;

            int index = Random.Range(0, clips.Length - (previous < 0 ? 0 : 1));
            if (previous >= 0 && index >= previous) index++;
            previous = index;
            if (!clips[index]) return;
            audioSource.clip = clips[index];
            audioSource.pitch = Random.Range(.94f, 1.07f);
            audioSource.Play();
        }

        bool OnFloor()
        {
            if (body.isGrounded) return true;
            var bounds = body.bounds;
            var feet = new Vector3(bounds.center.x, bounds.min.y + .075f, bounds.center.z);
            return Physics.Raycast(feet, Vector3.down, .17f, 1, QueryTriggerInteraction.Ignore);
        }
    }
}
