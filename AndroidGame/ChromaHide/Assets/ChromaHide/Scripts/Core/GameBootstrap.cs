using UnityEngine;

namespace ChromaHide
{
    public class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (FindAnyObjectByType<GameManager>() == null)
            {
                gameObject.AddComponent<GameManager>();
            }
        }
    }
}
