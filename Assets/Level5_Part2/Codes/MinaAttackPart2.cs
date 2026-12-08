using UnityEngine;

public class MinaAttackPart2 : MonoBehaviour
{
    public ChefEnemyPart2 chef;
    public float attackRange = 3f;
    public int attackDamage = 1;
    public KeyCode attackKey = KeyCode.F;

    public float attackCooldown = 0.6f;   // seconds Mina must wait between hits
    private float attackTimer = 0f;

    private Animator anim;

    void Start()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        // count up the time since the last hit
        attackTimer += Time.deltaTime;

        if (Input.GetKeyDown(attackKey) && attackTimer >= attackCooldown)
        {
            attackTimer = 0f;   // start waiting again

            // play the pan swing animation
            anim.SetTrigger("Attack");

            if (chef != null)
            {
                float distance = Mathf.Abs(chef.transform.position.x - transform.position.x);

                if (distance < attackRange)
                {
                    chef.TakeDamage(attackDamage);
                }
            }
        }
    }
}