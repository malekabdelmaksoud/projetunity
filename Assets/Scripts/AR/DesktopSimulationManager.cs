using UnityEngine;

namespace ARAdventure
{
    public class DesktopSimulationManager : MonoBehaviour
    {
        public Transform target;
        public Camera desktopCamera;
        public float distance = 0.95f;
        public float height = 0.48f;
        public float followSmooth = 8f;
        public float orbitSensitivity = 180f;

        private float _yawOffset = 0f;
        private float _pitch = 26f;

        public void SetTarget(Transform playerTransform)
        {
            target = playerTransform;
            if (desktopCamera != null && target != null)
            {
                SnapToTarget();
            }
        }

        private void SnapToTarget()
        {
            if (target == null || desktopCamera == null) return;
            Quaternion rot = Quaternion.Euler(_pitch, _yawOffset, 0f);
            Vector3 desiredPos = target.position + rot * new Vector3(0f, 0f, -distance) + Vector3.up * (height * 0.25f);
            desktopCamera.transform.position = desiredPos;
            desktopCamera.transform.LookAt(target.position + Vector3.up * 0.06f);
        }

        private void LateUpdate()
        {
            if (desktopCamera == null || !desktopCamera.enabled || target == null) return;

            if (Input.GetMouseButton(1))
            {
                _yawOffset += Input.GetAxis("Mouse X") * orbitSensitivity * Time.unscaledDeltaTime;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * orbitSensitivity * 0.6f * Time.unscaledDeltaTime, 10f, 65f);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                distance = Mathf.Clamp(distance - scroll * 0.5f, 0.35f, 2.2f);
            }

            Quaternion rot = Quaternion.Euler(_pitch, _yawOffset, 0f);
            Vector3 desiredPos = target.position + rot * new Vector3(0f, 0f, -distance) + Vector3.up * (height * 0.25f);
            desktopCamera.transform.position = Vector3.Lerp(desktopCamera.transform.position, desiredPos, Time.deltaTime * followSmooth);
            desktopCamera.transform.LookAt(target.position + Vector3.up * 0.06f);
        }
    }
}
