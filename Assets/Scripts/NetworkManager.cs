using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    [Header("Настройки подключения")]
    public string gameVersion = "1.0";
    public byte maxPlayers = 10;
    
    [Header("Префабы")]
    public GameObject playerPrefab;
    public GameObject npcPrefab;
    
    [Header("Точки спавна")]
    public Transform[] spawnPoints;
    
    void Start()
    {
        // Подключаемся к Photon
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.GameVersion = gameVersion;
        PhotonNetwork.ConnectUsingSettings();
        
        Debug.Log("Подключение к Photon...");
    }
    
    // Вызывается когда подключились к серверу
    public override void OnConnectedToMaster()
    {
        Debug.Log("Подключено к Master Server!");
        PhotonNetwork.JoinOrCreateRoom("MainRoom", new RoomOptions { MaxPlayers = maxPlayers }, TypedLobby.Default);
    }
    
    // Вызывается когда зашли в комнату
    public override void OnJoinedRoom()
    {
        Debug.Log($"Вошли в комнату: {PhotonNetwork.CurrentRoom.Name}");
        Debug.Log($"Игроков в комнате: {PhotonNetwork.CurrentRoom.PlayerCount}");
        
        SpawnPlayer();
        
        // Если это первый игрок (Master Client), создаем NPC
        if (PhotonNetwork.IsMasterClient)
        {
            SpawnNPC();
        }
    }
    
    void SpawnPlayer()
    {
        if (playerPrefab == null)
        {
            Debug.LogError("Player Prefab не назначен!");
            return;
        }
        
        // Выбираем случайную точку спавна
        Vector3 spawnPosition = GetRandomSpawnPoint();
        
        // Создаем игрока через Photon
        GameObject player = PhotonNetwork.Instantiate(
            playerPrefab.name, 
            spawnPosition, 
            Quaternion.identity
        );
        
        Debug.Log($"Игрок создан на позиции: {spawnPosition}");
    }
    
    void SpawnNPC()
    {
        if (npcPrefab == null)
        {
            Debug.LogWarning("NPC Prefab не назначен");
            return;
        }
        
        Vector3 npcPosition = new Vector3(0, 1, 5);
        
        // Создаем NPC через Photon (только Master Client)
        GameObject npc = PhotonNetwork.InstantiateRoomObject(
            npcPrefab.name,
            npcPosition,
            Quaternion.identity
        );
        
        Debug.Log("NPC создан Master Client'ом");
    }
    
    Vector3 GetRandomSpawnPoint()
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            int randomIndex = Random.Range(0, spawnPoints.Length);
            return spawnPoints[randomIndex].position;
        }
        
        // Если точек нет, генерируем случайную позицию
        return new Vector3(
            Random.Range(-10f, 10f),
            1f,
            Random.Range(-10f, 10f)
        );
    }
    
    // Вызывается когда игрок вошел в комнату
    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"Игрок {newPlayer.NickName} присоединился!");
    }
    
    // Вызывается когда игрок вышел из комнаты
    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log($"Игрок {otherPlayer.NickName} вышел");
    }
    
    void OnGUI()
    {
        GUILayout.Label($"Статус: {PhotonNetwork.NetworkClientState}");
        GUILayout.Label($"Ping: {PhotonNetwork.GetPing()} ms");
        
        if (PhotonNetwork.InRoom)
        {
            GUILayout.Label($"Комната: {PhotonNetwork.CurrentRoom.Name}");
            GUILayout.Label($"Игроков: {PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}");
        }
    }
}