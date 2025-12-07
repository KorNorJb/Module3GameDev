using UnityEngine;
using UnityEngine.AI;
using Photon.Pun;

public class NPCNetworkSync : MonoBehaviourPun, IPunObservable
{
    [Header("Сглаживание")]
    public float smoothSpeed = 10f;
    
    private Vector3 networkPosition;
    private Quaternion networkRotation;
    private NavMeshAgent navAgent;
    private NPCBehavior npcBehavior;
    
    void Start()
    {
        networkPosition = transform.position;
        networkRotation = transform.rotation;
        navAgent = GetComponent<NavMeshAgent>();
        npcBehavior = GetComponent<NPCBehavior>();
        
        // ИСПРАВЛЕНО: Проверяем подключен ли Photon вообще
        if (PhotonNetwork.IsConnected && !PhotonNetwork.IsMasterClient)
        {
            // Только если в сети И не Master Client - отключаем AI
            if (navAgent != null)
            {
                navAgent.enabled = false;
            }
            
            if (npcBehavior != null)
            {
                npcBehavior.enabled = false;
            }
        }
        // Если не в сети или Master Client - всё работает нормально
    }
    
    void Update()
    {
        // ИСПРАВЛЕНО: Синхронизация только если в сети И не Master Client
        if (PhotonNetwork.IsConnected && !PhotonNetwork.IsMasterClient)
        {
            transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * smoothSpeed);
            transform.rotation = Quaternion.Lerp(transform.rotation, networkRotation, Time.deltaTime * smoothSpeed);
        }
        // В остальных случаях NPC двигается сам через NPCBehavior
    }
    
    // Синхронизация данных через сеть
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Master Client отправляет текущую позицию и поворот NPC
            stream.SendNext(transform.position);
            stream.SendNext(transform.rotation);
        }
        else
        {
            // Клиенты получают позицию от Master Client
            networkPosition = (Vector3)stream.ReceiveNext();
            networkRotation = (Quaternion)stream.ReceiveNext();
        }
    }
}