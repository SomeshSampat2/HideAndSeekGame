using UnityEngine;

namespace ChromaHide
{
    /// <summary>Turns the carousel horse ring slowly around the centre pole.</summary>
    public class CarouselAnim : MonoBehaviour
    {
        public float DegreesPerSecond = 16f;

        private void Update()
        {
            transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
