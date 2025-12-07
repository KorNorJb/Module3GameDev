using UnityEngine;
using Photon.Pun;

public class PlayerNetworkSync : MonoBehaviourPun, IPunObservable
{
    [Header("Сглаживание движения")]
    public float smoothSpeed = 10f;
    public float smoothRotation = 10f;
    
    private Vector3 networkPosition;
    private Quaternion networkRotation;
    
    [Header("Настройка камеры")]
    public Camera playerCamera;
    
    void Start()
    {
        // Если это наш игрок
        if (photonView.IsMine)
        {
            // Включаем камеру только для нашего игрока
            if (playerCamera != null)
            {
                playerCamera.enabled = true;
                playerCamera.GetComponent<AudioListener>().enabled = true;
            }
            
            // Можно добавить тег для удобства
            gameObject.tag = "Player";
        }
        else
        {
            // Для других игроков отключаем камеру
            if (playerCamera != null)
            {
                playerCamera.enabled = false;
                playerCamera.GetComponent<AudioListener>().enabled = false;
            }
            
            // Отключаем управление для чужих игроков
            // Если у вас есть скрипт управления, отключите его здесь
            var controller = GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
        }
        
        networkPosition = transform.position;
        networkRotation = transform.rotation;
    }
    
    void Update()
    {
        // Для чужих игроков - плавно двигаем к сетевой позиции
        if (!photonView.IsMine)
        {
            transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * smoothSpeed);
            transform.rotation = Quaternion.Lerp(transform.rotation, networkRotation, Time.deltaTime * smoothRotation);
        }
    }
    
    // Отправка и получение данных через сеть
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Отправляем нашу позицию и поворот
            stream.SendNext(transform.position);
            stream.SendNext(transform.rotation);
        }
        else
        {
            // Получаем позицию и поворот от других игроков
            networkPosition = (Vector3)stream.ReceiveNext();
            networkRotation = (Quaternion)stream.ReceiveNext();
        }
    }
}