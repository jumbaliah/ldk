using UnityEngine;

namespace LDK
{
    public enum LDKCameraMode { Tee, Launch, Climb, Cruise, Descent, Bounce, Rollout, Result }

    // A portrait-first camera director: each shot reads like a short journey rather than a
    // permanent chase view. Independent of physics and uses the interpolated display position.
    public sealed class LDKCameraRig : MonoBehaviour
    {
        private Camera sceneCamera;
        private float impactKick, flightElapsed, flightClock;
        private ShotPhase previousPhase;
        private Vector3 lookTarget;
        private bool hasTarget;
        public Camera SceneCamera { get { return sceneCamera; } }
        public LDKCameraMode Mode { get; private set; }
        public float FlightElapsed { get { return flightElapsed; } }

        public void Setup(Camera camera)
        {
            sceneCamera = camera;
            sceneCamera.nearClipPlane = .12f;
            sceneCamera.farClipPlane = 780f;
            previousPhase = ShotPhase.Ready;
            ResetToTee();
        }
        public void Impact() { impactKick = .20f; flightElapsed = 0f; flightClock = 0f; }
        public void ResetToTee()
        {
            if (sceneCamera == null) return;
            Mode = LDKCameraMode.Tee;
            flightElapsed = 0f;
            flightClock = 0f;
            impactKick = 0f;
            previousPhase = ShotPhase.Ready;
            sceneCamera.transform.position = new Vector3(2.8f, 2.75f, -6.45f);
            lookTarget = new Vector3(-.55f, 1.58f, 3.6f);
            hasTarget = true;
            sceneCamera.transform.rotation = Quaternion.LookRotation((lookTarget - sceneCamera.transform.position).normalized);
            sceneCamera.fieldOfView = 53f;
        }
        public void LateTick(float deltaTime, ShotPhase phase, Vector3 ball, Vector3 velocity, bool reducedMotion, int world)
        {
            if (sceneCamera == null) return;
            float dt = Mathf.Clamp(deltaTime, 0f, .05f);
            if (phase != previousPhase)
            {
                if (phase == ShotPhase.Airborne && previousPhase != ShotPhase.Bouncing) flightElapsed = 0f;
                previousPhase = phase;
            }
            bool flying = phase == ShotPhase.Airborne || phase == ShotPhase.Bouncing || phase == ShotPhase.Rolling;
            if (flying) { flightElapsed += dt; flightClock += dt; }
            float ground = LDKTerrainMath.Height(ball.x, ball.z, world);
            float altitude = Mathf.Max(0f, ball.y - ground - .32f);
            float speed = velocity.magnitude;
            bool tee = phase == ShotPhase.Ready || phase == ShotPhase.Swinging;
            if (tee) Mode = LDKCameraMode.Tee;
            else if (phase == ShotPhase.Results) Mode = LDKCameraMode.Result;
            else if (phase == ShotPhase.Rolling) Mode = LDKCameraMode.Rollout;
            else if (phase == ShotPhase.Bouncing) Mode = LDKCameraMode.Bounce;
            else if (flightElapsed < .42f) Mode = LDKCameraMode.Launch;
            else if (velocity.y > 2.1f) Mode = altitude > 23f ? LDKCameraMode.Cruise : LDKCameraMode.Climb;
            else if (velocity.y < -1.0f && altitude < 30f) Mode = LDKCameraMode.Descent;
            else Mode = LDKCameraMode.Cruise;

            Vector3 desired, focus;
            float fov, responsiveness;
            switch (Mode)
            {
                case LDKCameraMode.Tee:
                    desired = new Vector3(2.8f, 2.75f, -6.45f);
                    focus = new Vector3(-.55f, 1.58f, 3.6f);
                    fov = 53f; responsiveness = 6f;
                    break;
                case LDKCameraMode.Launch:
                    desired = ball + new Vector3(3.1f, 4.4f, -12.2f);
                    focus = ball + new Vector3(0f, .75f, 8.5f);
                    fov = 57f; responsiveness = 6.8f;
                    break;
                case LDKCameraMode.Climb:
                    desired = ball + new Vector3(3.8f, 7.2f, -18.0f);
                    focus = ball + new Vector3(0f, .45f, 12.5f);
                    fov = 61f; responsiveness = 4.4f;
                    break;
                case LDKCameraMode.Cruise:
                    // Shallow offset reveals the expanding course and keeps the ball visible.
                    desired = ball + new Vector3(5.2f + Mathf.Clamp(velocity.x * .12f, -3f, 3f),
                        Mathf.Lerp(7.6f, 11.8f, Mathf.Clamp01(altitude / 70f)),
                        Mathf.Lerp(-21.5f, -28f, Mathf.Clamp01(speed / 48f)));
                    focus = ball + new Vector3(0f, -Mathf.Min(altitude * .11f, 4f), 15.5f);
                    fov = 63f; responsiveness = 3.8f;
                    break;
                case LDKCameraMode.Descent:
                    desired = ball + new Vector3(3.8f, 5.3f, -15f);
                    focus = ball + new Vector3(0f, -.30f, 7.4f);
                    fov = 59f; responsiveness = 6.2f;
                    break;
                case LDKCameraMode.Bounce:
                    desired = ball + new Vector3(2.4f, 3.7f, -12.5f);
                    focus = ball + new Vector3(0f, .25f, 7f);
                    fov = 57f; responsiveness = 7.0f;
                    break;
                case LDKCameraMode.Rollout:
                    desired = ball + new Vector3(2.2f, 2.9f, -10.0f);
                    focus = ball + new Vector3(0f, .25f, 6f);
                    fov = 54f; responsiveness = 6.0f;
                    break;
                default:
                    desired = ball + new Vector3(4.1f, 3.9f, -12.5f);
                    focus = ball + new Vector3(0f, 1.1f, 5.5f);
                    fov = 55f; responsiveness = 4.5f;
                    break;
            }
            float desiredGround = LDKTerrainMath.Height(desired.x, desired.z, world) + 2.2f;
            desired.y = Mathf.Max(desired.y, desiredGround);
            float blend = 1f - Mathf.Exp(-dt * responsiveness);
            sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, desired, blend);
            if (!hasTarget) { lookTarget = focus; hasTarget = true; }
            lookTarget = Vector3.Lerp(lookTarget, focus, 1f - Mathf.Exp(-dt * (tee ? 8.5f : 7.6f)));
            Vector3 direction = lookTarget - sceneCamera.transform.position;
            if (direction.sqrMagnitude > .0001f)
                sceneCamera.transform.rotation = Quaternion.Slerp(sceneCamera.transform.rotation,
                    Quaternion.LookRotation(direction.normalized, Vector3.up), 1f - Mathf.Exp(-dt * 9f));
            sceneCamera.fieldOfView = Mathf.Lerp(sceneCamera.fieldOfView, fov, blend);
            if (impactKick > 0f)
            {
                if (!reducedMotion)
                {
                    sceneCamera.transform.position += sceneCamera.transform.right * Mathf.Sin(impactKick * 97f) * impactKick * .12f;
                    sceneCamera.transform.position += sceneCamera.transform.up * Mathf.Cos(impactKick * 69f) * impactKick * .10f;
                }
                impactKick = Mathf.Max(0f, impactKick - dt);
            }
        }
    }
}
