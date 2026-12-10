using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float lifetime = 3f;
    float damage;
    float manaDrain;
    [SerializeField] private bool hurtsPlayer = false;

    public void Init(float damage, float speed, float manaDrain = 0f)
    {
        Destroy(gameObject, lifetime);
        GetComponent<Rigidbody>().linearVelocity = transform.forward * speed;
        this.damage = damage;
        this.manaDrain = manaDrain;
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Projectile>() != null) return;
        if (other.isTrigger) return;
        if (hurtsPlayer)
        {
            if (other.GetComponent<EnemyAI>() != null) return;
        }
        else
        {
            if (other.CompareTag("Player")) return;
        }
        
        Health health = other.GetComponent<Health>();
        if (health != null) health.TakeDamage(damage);

        ManaSystem mana = other.GetComponent<ManaSystem>();
        if (mana != null) mana.DrainMana(manaDrain);

        Destroy(gameObject);   
    }

}
