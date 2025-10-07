using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public float health = 3f;
    
    private Rigidbody rb;
    public Animator anim;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // -------------------- DAMAGE / DEATH --------------------
    public void DamagePlayer(float amount = 1f)
    {
        health -= amount;
        anim.SetTrigger("hurt");
        if (health <= 0) Die();
    }

    private void Die()
    {
        anim.SetBool("isDead", true);
        rb.linearVelocity = Vector3.zero;
    }


}
