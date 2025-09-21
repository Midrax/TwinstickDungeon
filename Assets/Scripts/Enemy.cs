using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour {
    public float hp = 3;
    public float stoppingDistance = 2f;
    NavMeshAgent agent;
    Transform player;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.stoppingDistance = stoppingDistance;
        agent.autoBraking = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; 
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        if (player == null) return;

        Vector3 dir = (player.position - transform.position).normalized;
        Vector3 targetPos = player.position - dir * stoppingDistance;

        agent.SetDestination(targetPos);

        Vector3 lookDir = player.position - transform.position;
        lookDir.y = 0;
        if (lookDir.sqrMagnitude > 0.01f)
            transform.forward = lookDir.normalized;
    }
    
    public void TakeDamage(float dmg){
        hp -= dmg;
        if (hp <= 0) Destroy(gameObject);
    }
}