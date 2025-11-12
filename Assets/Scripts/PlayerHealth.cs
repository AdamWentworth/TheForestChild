using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
public class PlayerHealth : MonoBehaviour
{

    public float health = 3f;
    public float delay = 3f;
    private Rigidbody rb;
    public Animator anim;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Enemy")){
            DamagePlayer();
        }
    }

    // -------------------- DAMAGE / DEATH --------------------
    public void DamagePlayer(float amount = 1f)
    {
        
        health -= amount;
        Debug.Log(health);
        anim.SetTrigger("hurt");
        if (health <= 0) StartCoroutine(Die());
    }

    private IEnumerator Die()
    {
       

        anim.SetBool("isDead", true);
        rb.linearVelocity = Vector3.zero;
        yield return new WaitForSeconds(delay);
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);

    }


}
