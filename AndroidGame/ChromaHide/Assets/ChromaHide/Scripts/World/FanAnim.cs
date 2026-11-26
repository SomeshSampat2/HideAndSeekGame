using UnityEngine;

namespace ChromaHide
{
    public class FanAnim : MonoBehaviour
    {
        public Transform Head;
        public Transform Rotor;
        public float OscillationDegrees = 34f;
        public float OscillationSpeed = 0.62f;
        public float SpinSpeed = 720f;

        private Quaternion headBaseRotation;
        private Quaternion rotorBaseRotation;
        private float rotorAngle;
        private float phase;

        private void Start()
        {
            if (Head != null) headBaseRotation = Head.localRotation;
            if (Rotor != null) rotorBaseRotation = Rotor.localRotation;
            phase = Mathf.Abs(transform.position.x * 0.37f + transform.position.z * 0.19f);
        }

        private void Update()
        {
            if (Head != null)
            {
                float yaw = Mathf.Sin((Time.time + phase) * OscillationSpeed * MathX.Tau) * OscillationDegrees;
                Head.localRotation = headBaseRotation * Quaternion.Euler(0f, yaw, 0f);
            }
            if (Rotor != null)
            {
                rotorAngle = Mathf.Repeat(rotorAngle + SpinSpeed * Time.deltaTime, 360f);
                Rotor.localRotation = rotorBaseRotation * Quaternion.Euler(0f, 0f, rotorAngle);
            }
        }
    }
}
