using UnityEngine;

namespace NewHorizon.Ocean
{
    public class BuoyancyBody : MonoBehaviour
    {
        [Header("Sampling Footprint")]
        [SerializeField] private float sampleHalfWidth = 1.6f;
        [SerializeField] private float sampleHalfLength = 1.6f;
        [SerializeField] private float verticalOffset = 0.05f;

        [Header("Smoothing")]
        [SerializeField] private float heightSmoothSpeed = 6f;
        [SerializeField] private float tiltSmoothSpeed = 4.5f;
        [SerializeField, Range(0f, 1f)] private float tiltMultiplier = 0.55f;

        public Vector3 FrameDeltaPosition { get; private set; }
        public Quaternion FrameDeltaRotation { get; private set; } = Quaternion.identity;

        private float _yawAngle;

        public void SetSampleFootprint(float halfWidth, float halfLength)
        {
            sampleHalfWidth = Mathf.Max(0.4f, halfWidth);
            sampleHalfLength = Mathf.Max(0.4f, halfLength);
        }

        public void SetYaw(float yaw)
        {
            _yawAngle = yaw;
        }

        private void Awake()
        {
            _yawAngle = transform.eulerAngles.y;
        }

        private void LateUpdate()
        {
            OceanSurface ocean = OceanSurface.Instance;
            if (ocean == null)
            {
                FrameDeltaPosition = Vector3.zero;
                FrameDeltaRotation = Quaternion.identity;
                return;
            }

            Vector3 prevPos = transform.position;
            Quaternion prevRot = transform.rotation;

            Quaternion yawRot = Quaternion.Euler(0f, _yawAngle, 0f);
            Vector3 right = yawRot * Vector3.right * sampleHalfWidth;
            Vector3 forward = yawRot * Vector3.forward * sampleHalfLength;

            Vector3 pFL = prevPos + forward - right;
            Vector3 pFR = prevPos + forward + right;
            Vector3 pBL = prevPos - forward - right;
            Vector3 pBR = prevPos - forward + right;

            float hFL = ocean.GetWaveHeight(pFL);
            float hFR = ocean.GetWaveHeight(pFR);
            float hBL = ocean.GetWaveHeight(pBL);
            float hBR = ocean.GetWaveHeight(pBR);

            float targetY = (hFL + hFR + hBL + hBR) * 0.25f + verticalOffset;
            float newY = Mathf.Lerp(prevPos.y, targetY, 1f - Mathf.Exp(-heightSmoothSpeed * Time.deltaTime));

            Vector3 vRight = (pFR + Vector3.up * hFR - (pFL + Vector3.up * hFL)) * 0.5f
                           + (pBR + Vector3.up * hBR - (pBL + Vector3.up * hBL)) * 0.5f;
            Vector3 vForward = (pFL + Vector3.up * hFL - (pBL + Vector3.up * hBL)) * 0.5f
                             + (pFR + Vector3.up * hFR - (pBR + Vector3.up * hBR)) * 0.5f;

            Vector3 waveUp = Vector3.Cross(vForward, vRight).normalized;
            if (waveUp.y < 0f) waveUp = -waveUp;

            Vector3 blendedUp = Vector3.Slerp(Vector3.up, waveUp, tiltMultiplier).normalized;
            Vector3 forwardDir = Vector3.ProjectOnPlane(yawRot * Vector3.forward, blendedUp).normalized;
            if (forwardDir.sqrMagnitude < 0.001f) forwardDir = Vector3.forward;

            Quaternion targetRot = Quaternion.LookRotation(forwardDir, blendedUp);
            Quaternion newRot = Quaternion.Slerp(prevRot, targetRot, 1f - Mathf.Exp(-tiltSmoothSpeed * Time.deltaTime));

            Vector3 newPos = new Vector3(prevPos.x, newY, prevPos.z);
            transform.SetPositionAndRotation(newPos, newRot);

            FrameDeltaPosition = newPos - prevPos;
            FrameDeltaRotation = newRot * Quaternion.Inverse(prevRot);
        }
    }
}
