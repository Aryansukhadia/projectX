using ProjectX.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace ProjectX.Characters
{
    public enum CameraMode { Follow, Aim, Chariot }

    /// <summary>
    /// Third-person camera behind the hero. A pivot follows the character and is turned by look input.
    /// Cinemachine cameras hang off that pivot: a normal follow view, a tight over-the-shoulder view for
    /// aiming, a wide view for the chariot and a free camera for cutscenes.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class CameraRig : MonoBehaviour
    {
        const int ActivePriority = 20;
        const int IdlePriority = 5;
        const int CutscenePriority = 50;

        public Camera mainCamera;
        public Transform pivot;
        public CinemachineCamera followCamera;
        public CinemachineCamera aimCamera;
        public CinemachineCamera chariotCamera;
        public CinemachineCamera cutsceneCamera;
        public float pivotHeight = 1.55f;
        public float minPitch = -35f;
        public float maxPitch = 62f;

        Transform target;
        InputRouter input;
        float yaw, pitch = 12f, lastTargetYaw;
        bool followTargetYaw;

        public float Yaw => yaw;
        public Camera Camera => mainCamera;
        public CameraMode Mode { get; private set; }
        public bool InCutscene { get; private set; }

        public void Init(InputRouter inputRouter) => input = inputRouter;

        public void SetTarget(Transform newTarget, bool snap)
        {
            target = newTarget;
            if (target == null) return;
            lastTargetYaw = target.eulerAngles.y;
            if (snap)
            {
                yaw = lastTargetYaw;
                pitch = 12f;
                ApplyPivot(true);
            }
        }

        public void SetMode(CameraMode mode)
        {
            Mode = mode;
            followTargetYaw = mode == CameraMode.Chariot;
            if (target != null) lastTargetYaw = target.eulerAngles.y;
            followCamera.Priority = mode == CameraMode.Follow ? ActivePriority : IdlePriority;
            aimCamera.Priority = mode == CameraMode.Aim ? ActivePriority : IdlePriority;
            chariotCamera.Priority = mode == CameraMode.Chariot ? ActivePriority : IdlePriority;
        }

        void Update()
        {
            if (target == null) return;
            if (input != null)
            {
                Vector2 look = input.LookDelta;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
            }
            if (followTargetYaw)
            {
                // Keep the view pointing the same way relative to a turning chariot.
                float targetYaw = target.eulerAngles.y;
                yaw += Mathf.DeltaAngle(lastTargetYaw, targetYaw);
                lastTargetYaw = targetYaw;
            }
            ApplyPivot(false);
        }

        void ApplyPivot(bool snap)
        {
            Vector3 goal = target.position + Vector3.up * pivotHeight;
            pivot.position = snap ? goal : Vector3.Lerp(pivot.position, goal, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
            pivot.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        /// <summary>World point under the screen centre, used to aim arrows.</summary>
        public bool TryGetAimPoint(out Vector3 point)
        {
            Transform cam = mainCamera.transform;
            // Start past the hero so the ray never hits something between the camera and the character.
            float skip = Vector3.Dot(pivot.position - cam.position, cam.forward) + 0.6f;
            Vector3 origin = cam.position + cam.forward * Mathf.Max(0f, skip);
            if (Physics.Raycast(origin, cam.forward, out var hit, 140f, Layers.EnvironmentMask | Layers.EnemyMask,
                    QueryTriggerInteraction.Ignore))
                point = hit.point;
            else
                point = origin + cam.forward * 90f;
            return true;
        }

        public void BeginCutscene(Vector3 position, Vector3 lookAt)
        {
            InCutscene = true;
            MoveCutscene(position, lookAt);
            cutsceneCamera.Priority = CutscenePriority;
        }

        public void MoveCutscene(Vector3 position, Vector3 lookAt)
        {
            Vector3 forward = lookAt - position;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            cutsceneCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
        }

        public void EndCutscene()
        {
            InCutscene = false;
            cutsceneCamera.Priority = 0;
        }
    }
}
