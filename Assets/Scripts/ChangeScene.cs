using UnityEngine;
using UnityEngine.SceneManagement;

public class TransportToBoss : MonoBehaviour
{
    
    
        public string sceneToLoad = "BossBattle"; // Name of the scene you want to load

        private void OnTriggerEnter(Collider other)
        {
            // Optional: check tag to make sure it's the player
            if (other.CompareTag("Player"))
            {
                // Load the new scene
                SceneManager.LoadScene(sceneToLoad);
            }
        }
    
}
