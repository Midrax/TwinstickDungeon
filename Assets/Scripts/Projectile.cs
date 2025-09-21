using UnityEngine;

public class Projectile : MonoBehaviour {
    public float damage = 1f;
    public float lifetime = 3f;
    float t;

    void Update(){
        t += Time.deltaTime;
        if (t > lifetime) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other){
        if (other.CompareTag("Enemy")){
            other.GetComponent<Enemy>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}