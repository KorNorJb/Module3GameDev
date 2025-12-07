using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class RandomScript : MonoBehaviour
{
    [Header("Настройки спавна")]
    public GameObject cubePrefab;
    public int cubeCount = 100;
    
    [Header("Размеры поверхности")]
    public float surfaceWidth = 50f;
    public float surfaceDepth = 50f;
    public float spawnHeight = 0.5f; // Высота над поверхностью
    
    [Header("Метод распределения")]
    public DistributionMethod distributionMethod = DistributionMethod.Grid;
    
    [Header("Настройки сетки")]
    public float minDistance = 0.5f; // Минимальное расстояние между кубами
    
    [Header("Физика")]
    public bool addColliders = true; // Добавлять коллайдеры автоматически
    public bool makeKinematic = true; // Делать кубы статичными (не падают)
    
    [Header("Навигация (для NPC)")]
    public bool addNavMeshObstacle = true; // Делать кубы препятствиями для NavMesh
    public bool carveNavMesh = true; // Вырезать препятствие из NavMesh
    
    public enum DistributionMethod
    {
        Grid,           // Равномерная сетка
        PoissonDisk,    // Случайное, но равномерное распределение
        Random          // Полностью случайное
    }
    
    void Start()
    {
        if (cubePrefab == null)
        {
            Debug.LogError("Не назначен prefab куба!");
            return;
        }
        
        SpawnCubes();
    }
    
    void SpawnCubes()
    {
        List<Vector3> positions = new List<Vector3>();
        
        switch (distributionMethod)
        {
            case DistributionMethod.Grid:
                positions = GenerateGridPositions();
                break;
            case DistributionMethod.PoissonDisk:
                positions = GeneratePoissonDiskPositions();
                break;
            case DistributionMethod.Random:
                positions = GenerateRandomPositions();
                break;
        }
        
        // Ограничиваем количество до нужного
        int spawnCount = Mathf.Min(cubeCount, positions.Count);
        
        for (int i = 0; i < spawnCount; i++)
        {
            GameObject cube = Instantiate(cubePrefab, positions[i], Quaternion.identity);
            cube.transform.parent = transform;
            cube.name = $"Cube_{i}";
            
            // Добавляем коллайдер если нужно
            if (addColliders)
            {
                BoxCollider collider = cube.GetComponent<BoxCollider>();
                if (collider == null)
                {
                    collider = cube.AddComponent<BoxCollider>();
                }
                
                // Добавляем Rigidbody для физики
                if (makeKinematic)
                {
                    Rigidbody rb = cube.GetComponent<Rigidbody>();
                    if (rb == null)
                    {
                        rb = cube.AddComponent<Rigidbody>();
                    }
                    rb.isKinematic = true; // Кубы не падают и не двигаются
                    rb.useGravity = false;
                }
            }
            
            // Добавляем NavMesh Obstacle для NPC
            if (addNavMeshObstacle)
            {
                NavMeshObstacle obstacle = cube.GetComponent<NavMeshObstacle>();
                if (obstacle == null)
                {
                    obstacle = cube.AddComponent<NavMeshObstacle>();
                }
                obstacle.carving = carveNavMesh; // Вырезать из NavMesh
                obstacle.shape = NavMeshObstacleShape.Box;
            }
        }
        
        Debug.Log($"Создано {spawnCount} кубов методом {distributionMethod}");
    }
    
    // Метод 1: Равномерная сетка на поверхности
    List<Vector3> GenerateGridPositions()
    {
        List<Vector3> positions = new List<Vector3>();
        
        // Вычисляем количество кубов по каждой оси (только X и Z)
        int cubesPerSide = Mathf.CeilToInt(Mathf.Sqrt(cubeCount));
        
        float stepX = surfaceWidth / (cubesPerSide + 1);
        float stepZ = surfaceDepth / (cubesPerSide + 1);
        
        float startX = -surfaceWidth / 2f + stepX;
        float startZ = -surfaceDepth / 2f + stepZ;
        
        for (int x = 0; x < cubesPerSide && positions.Count < cubeCount; x++)
        {
            for (int z = 0; z < cubesPerSide && positions.Count < cubeCount; z++)
            {
                Vector3 pos = new Vector3(
                    startX + x * stepX,
                    spawnHeight,
                    startZ + z * stepZ
                );
                positions.Add(pos);
            }
        }
        
        return positions;
    }
    
    // Метод 2: Poisson Disk Sampling на поверхности
    List<Vector3> GeneratePoissonDiskPositions()
    {
        List<Vector3> positions = new List<Vector3>();
        List<Vector3> activeList = new List<Vector3>();
        
        // Первая точка
        Vector3 firstPoint = new Vector3(
            Random.Range(-surfaceWidth / 2f, surfaceWidth / 2f),
            spawnHeight,
            Random.Range(-surfaceDepth / 2f, surfaceDepth / 2f)
        );
        
        positions.Add(firstPoint);
        activeList.Add(firstPoint);
        
        int maxAttempts = 30;
        
        while (activeList.Count > 0 && positions.Count < cubeCount)
        {
            int randomIndex = Random.Range(0, activeList.Count);
            Vector3 point = activeList[randomIndex];
            bool found = false;
            
            for (int i = 0; i < maxAttempts; i++)
            {
                // Генерируем только в плоскости XZ
                Vector2 randomCircle = Random.insideUnitCircle * minDistance * 2f;
                Vector3 newPoint = new Vector3(
                    point.x + randomCircle.x,
                    spawnHeight,
                    point.z + randomCircle.y
                );
                
                // Проверяем границы
                if (Mathf.Abs(newPoint.x) > surfaceWidth / 2f ||
                    Mathf.Abs(newPoint.z) > surfaceDepth / 2f)
                    continue;
                
                // Проверяем минимальное расстояние
                bool valid = true;
                foreach (Vector3 existingPoint in positions)
                {
                    float distance = Vector2.Distance(
                        new Vector2(newPoint.x, newPoint.z),
                        new Vector2(existingPoint.x, existingPoint.z)
                    );
                    if (distance < minDistance)
                    {
                        valid = false;
                        break;
                    }
                }
                
                if (valid)
                {
                    positions.Add(newPoint);
                    activeList.Add(newPoint);
                    found = true;
                    break;
                }
            }
            
            if (!found)
            {
                activeList.RemoveAt(randomIndex);
            }
        }
        
        return positions;
    }
    
    // Метод 3: Полностью случайное распределение на поверхности
    List<Vector3> GenerateRandomPositions()
    {
        List<Vector3> positions = new List<Vector3>();
        
        for (int i = 0; i < cubeCount; i++)
        {
            Vector3 randomPos = new Vector3(
                Random.Range(-surfaceWidth / 2f, surfaceWidth / 2f),
                spawnHeight,
                Random.Range(-surfaceDepth / 2f, surfaceDepth / 2f)
            );
            positions.Add(randomPos);
        }
        
        return positions;
    }
    
    // Визуализация границ в редакторе
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(
            transform.position + new Vector3(0, spawnHeight, 0), 
            new Vector3(surfaceWidth, 0.1f, surfaceDepth)
        );
    }
}