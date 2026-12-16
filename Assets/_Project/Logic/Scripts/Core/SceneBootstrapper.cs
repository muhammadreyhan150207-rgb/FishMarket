using UnityEngine;
using UnityEngine.EventSystems;

public static class SceneBootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsurePersistentObjects()
    {
        // 1. Spawn _Managers jika belum ada
        if (Object.FindAnyObjectByType<InventoryManager>() == null)
        {
            GameObject managersPrefab = Resources.Load<GameObject>("_Managers");
            if (managersPrefab != null)
            {
                GameObject managersInstance = Object.Instantiate(managersPrefab);
                managersInstance.name = managersPrefab.name;
                Object.DontDestroyOnLoad(managersInstance);
            }
        }

        // 2. Spawn InventoryCanvas jika belum ada
        if (Object.FindAnyObjectByType<InventoryUI>() == null)
        {
            GameObject canvasPrefab = Resources.Load<GameObject>("InventoryCanvas");
            if (canvasPrefab != null)
            {
                GameObject canvasInstance = Object.Instantiate(canvasPrefab);
                canvasInstance.name = canvasPrefab.name;
                Object.DontDestroyOnLoad(canvasInstance);
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureEventSystem()
    {
        // Pastikan selalu ada minimal 1 EventSystem di scene mana pun
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<StandaloneInputModule>();
        }
    }
}