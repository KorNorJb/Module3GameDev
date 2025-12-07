using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using Photon.Pun;

public class NPCBehavior : MonoBehaviourPunCallbacks
{
    [Header("Patrol")]
    public Transform[] patrolPoints;
    public float patrolThreshold = 0.5f;
    public int numberOfPoints = 3;
    public float patrolRadius = 10f;

    [Header("Chase")]
    public float chaseDistance = 5f;
    public float updatePlayerInterval = 1f;

    private Transform player;
    private NavMeshAgent agent;
    private int currentPatrolIndex = 0;
    private float lastPlayerUpdateTime;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("NavMeshAgent отсутствует!");
            enabled = false;
            return;
        }

        if (PhotonNetwork.IsMasterClient)
        {
            GeneratePatrolPoints();
        }
    }

    void Start()
    {
        StartCoroutine(StartPatrol());
    }

    IEnumerator StartPatrol()
    {
        yield return new WaitForSeconds(0.5f);

        if (!PhotonNetwork.IsMasterClient) yield break;

        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            agent.SetDestination(patrolPoints[0].position);
        }
    }

    void Update()
    {
        if (!PhotonNetwork.IsMasterClient) return;

        FindPlayerIfNeeded();

        if (player == null)
        {
            Patrol();
            return;
        }

        float dist = Vector3.Distance(transform.position, player.position);

        if (dist < chaseDistance)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }
    }

    void FindPlayerIfNeeded()
    {
        if (Time.time - lastPlayerUpdateTime < updatePlayerInterval)
            return;

        lastPlayerUpdateTime = Time.time;

        if (player != null) return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        if (!agent.pathPending && agent.remainingDistance < patrolThreshold)
        {
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[currentPatrolIndex].position);
        }
    }

    void ChasePlayer()
    {
        if (player != null)
        {
            agent.SetDestination(player.position);
        }
    }

    // --------------------
    // Patrol Points Logic
    // --------------------

    void GeneratePatrolPoints()
    {
        patrolPoints = new Transform[numberOfPoints];
        Vector3[] positions = new Vector3[numberOfPoints];

        for (int i = 0; i < numberOfPoints; i++)
        {
            Vector3 randomPos = transform.position + Random.insideUnitSphere * patrolRadius;
            randomPos.y = transform.position.y;

            positions[i] = randomPos;

            // Create local point
            GameObject p = new GameObject("PatrolPoint_" + i);
            p.transform.position = randomPos;
            p.transform.parent = transform;
            patrolPoints[i] = p.transform;
        }

        // Send positions to clients
        photonView.RPC("RPC_SyncPatrolPoints", RpcTarget.Others, positions);
    }

    [PunRPC]
    void RPC_SyncPatrolPoints(Vector3[] positions)
    {
        patrolPoints = new Transform[positions.Length];

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject p = new GameObject("PatrolPoint_" + i);
            p.transform.position = positions[i];
            p.transform.parent = transform;
            patrolPoints[i] = p.transform;
        }
    }

    // --------------------
    // Gizmos
    // --------------------

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseDistance);

        if (patrolPoints != null)
        {
            Gizmos.color = Color.green;
            foreach (var p in patrolPoints)
            {
                if (p != null)
                    Gizmos.DrawWireSphere(p.position, 0.5f);
            }
        }
    }
}
