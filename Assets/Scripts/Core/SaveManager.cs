using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// One saved inventory slot. The slot index keeps the hotbar layout.
[Serializable]
public class SavedItemStack
{
    public int slotIndex;
    public string itemId;
    public int amount;
}

// One saved farm cell. Crops are stored by asset name so the file stays small.
[Serializable]
public class SavedFarmCell
{
    public int x;
    public int y;
    public int z;
    public string cropId;
    public int daysGrown;
    public bool wateredToday;
}

// One cleared farm prop. Only the cell is needed because the spawner is
// deterministic, so a cleared cell is simply skipped on the next load.
[Serializable]
public class SavedFarmProp
{
    public string sceneName;
    public int x;
    public int y;
    public int z;
}

// Everything written to the save file at the end of a day.
[Serializable]
public class SaveData
{
    public int day = 1;
    public int hour = 6;
    public int minute = 0;
    public string sceneName = "FarmScene";
    public int money;
    public int energy;
    public bool hasPlayerPosition;
    public float playerX;
    public float playerY;
    public List<SavedItemStack> inventory = new List<SavedItemStack>();
    public List<SavedFarmCell> farmCells = new List<SavedFarmCell>();
    public List<SavedFarmProp> clearedProps = new List<SavedFarmProp>();
}

// Persistent save manager: saves at day end, restores a slot, and returns to the title screen.
public class SaveManager : MonoBehaviour
{
    // Single persistent instance shared by the title screen and gameplay.
    public static SaveManager Instance { get; private set; }

    private const string FileName = "alderbrook_save.json";
    private const string TitleSceneName = "TitleScene";

    [Header("Save Slot")]
    [Tooltip("Scene loaded when starting or resuming a game.")]
    [SerializeField] private string gameSceneName = "FarmScene";

    [Header("Asset Catalogs")]
    [Tooltip("Item assets used to look up saved inventory ids.")]
    [SerializeField] private List<ItemData> itemCatalog = new List<ItemData>();

    [Tooltip("Crop assets used to look up saved farm crop ids.")]
    [SerializeField] private List<CropData> cropCatalog = new List<CropData>();

    private readonly Dictionary<string, ItemData> itemLookup = new Dictionary<string, ItemData>();
    private readonly Dictionary<string, CropData> cropLookup = new Dictionary<string, CropData>();
    private SaveData pendingLoad;
    private bool isReturningToTitle;
    private bool isDuplicate;

    // Static path so the title screen can check for a save before loading.
    private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    // Keeps one manager alive, builds the lookups, and listens for scene loads.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            isDuplicate = true;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildLookups();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Listens for the new-day event so saving stays separate from DayManager.
    private void OnEnable()
    {
        if (isDuplicate) return;
        GameEvents.NewDay.AddListener(OnNewDay);
    }

    private void OnDisable()
    {
        if (isDuplicate) return;
        GameEvents.NewDay.RemoveListener(OnNewDay);
    }

    // Removes the scene callback when the manager is destroyed.
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Starts the delayed save when the day changes.
    private void OnNewDay(int day)
    {
        if (isReturningToTitle) return;
        StartCoroutine(SaveAfterNewDay());
    }

    // Waits a frame so crop growth and energy refill finish before saving.
    private IEnumerator SaveAfterNewDay()
    {
        yield return null;
        SaveGame();
    }

    // True when a save file exists on disk.
    public static bool HasSave()
    {
        return File.Exists(SavePath);
    }

    // Starts a fresh game without the old save file.
    public void StartNewGame()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
        catch (IOException exception)
        {
            Debug.LogWarning("Could not delete the old save: " + exception.Message);
        }

        FarmStateStore.ClearAll();
        FarmPropStateStore.ClearAll();
        pendingLoad = null;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    // Leaves gameplay and returns to the title screen with a clean UI.
    public void QuitToTitle()
    {
        if (isReturningToTitle) return;
        StartCoroutine(QuitToTitleRoutine());
    }

    // Removes persistent gameplay objects before loading the title scene.
    private IEnumerator QuitToTitleRoutine()
    {
        isReturningToTitle = true;
        Time.timeScale = 1f;
        SceneTransitionState.NextSpawnId = null;

        PersistentUI.ResetRegistry();
        PersistentUI[] markers = FindObjectsByType<PersistentUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (PersistentUI marker in markers) Destroy(marker.gameObject);

        if (PlayerController.Instance != null) Destroy(PlayerController.Instance.gameObject);
        if (DayManager.Instance != null) Destroy(DayManager.Instance.gameObject);

        yield return null;

        Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameEvents.NewDay.RemoveListener(OnNewDay);
        SceneManager.LoadScene(TitleSceneName);
        Destroy(gameObject);
    }

    // Reads the save file, prepares the farm state, then loads the saved scene.
    public bool LoadGame()
    {
        SaveData data = ReadFile();
        if (data == null) return false;

        pendingLoad = data;
        FarmStateStore.ClearAll();
        FarmStateStore.Save(gameSceneName, BuildFarmCells(data));
        FarmPropStateStore.ClearAll();
        RestoreProps(data);

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
        return true;
    }

    // Gathers the current game state and writes it to disk.
    public void SaveGame()
    {
        if (DayManager.Instance == null) return;

        string activeSceneName = SceneManager.GetActiveScene().name;
        SaveData data = new SaveData
        {
            day = DayManager.Instance.CurrentDay,
            hour = DayManager.Instance.CurrentHour,
            minute = DayManager.Instance.CurrentMinute,
            sceneName = gameSceneName,
            money = PlayerWallet.Instance != null ? PlayerWallet.Instance.Money : 0,
            energy = PlayerEnergy.Instance != null ? PlayerEnergy.Instance.CurrentEnergy : 0
        };

        SaveInventory(data);

        // The player position only restores into the main gameplay scene.
        if (activeSceneName == gameSceneName)
        {
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                data.hasPlayerPosition = true;
                data.playerX = player.transform.position.x;
                data.playerY = player.transform.position.y;
            }
        }

        SaveFarm(data, activeSceneName);
        SaveProps(data);
        WriteFile(data);
    }

    // Copies every non-empty inventory stack and its slot index.
    private void SaveInventory(SaveData data)
    {
        if (PlayerInventory.Instance == null) return;

        for (int i = 0; i < PlayerInventory.SlotCount; i++)
        {
            ItemStack stack = PlayerInventory.Instance.GetStack(i);
            if (stack == null || stack.item == null || stack.amount <= 0) continue;

            data.inventory.Add(new SavedItemStack
            {
                slotIndex = i,
                itemId = stack.item.name,
                amount = stack.amount
            });
        }
    }

    // Copies the main scene's tilled cells and crops into the save data.
    private void SaveFarm(SaveData data, string activeSceneName)
    {
        FarmGrid grid = FarmGrid.Instance;
        List<FarmCellState> states = activeSceneName == gameSceneName && grid != null
            ? grid.CreateSnapshot()
            : FarmStateStore.Load(gameSceneName);

        if (states == null) return;

        foreach (FarmCellState state in states)
        {
            data.farmCells.Add(new SavedFarmCell
            {
                x = state.cell.x,
                y = state.cell.y,
                z = state.cell.z,
                cropId = state.crop != null ? state.crop.name : string.Empty,
                daysGrown = state.daysGrown,
                wateredToday = state.wateredToday
            });
        }
    }

    // Copies cleared prop cells for the main scene into the save data.
    private void SaveProps(SaveData data)
    {
        List<Vector3Int> cleared = FarmPropStateStore.GetCleared(gameSceneName);
        foreach (Vector3Int cell in cleared)
        {
            data.clearedProps.Add(new SavedFarmProp
            {
                sceneName = gameSceneName,
                x = cell.x,
                y = cell.y,
                z = cell.z
            });
        }
    }

    // Turns saved farm cells back into runtime farm state.
    private List<FarmCellState> BuildFarmCells(SaveData data)
    {
        List<FarmCellState> cells = new List<FarmCellState>();
        if (data.farmCells == null) return cells;

        foreach (SavedFarmCell saved in data.farmCells)
        {
            cells.Add(new FarmCellState
            {
                cell = new Vector3Int(saved.x, saved.y, saved.z),
                crop = FindCrop(saved.cropId),
                daysGrown = saved.daysGrown,
                wateredToday = saved.wateredToday
            });
        }
        return cells;
    }

    // Restores cleared prop cells so the spawner skips them on load.
    private void RestoreProps(SaveData data)
    {
        if (data.clearedProps == null) return;

        foreach (SavedFarmProp saved in data.clearedProps)
        {
            if (string.IsNullOrEmpty(saved.sceneName)) continue;
            FarmPropStateStore.MarkCleared(saved.sceneName, new Vector3Int(saved.x, saved.y, saved.z));
        }
    }

    // Applies a pending save after the target scene has started.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (pendingLoad != null) StartCoroutine(ApplyPendingLoad());
    }

    // Waits one frame so scene Start methods run before values are restored.
    private IEnumerator ApplyPendingLoad()
    {
        yield return null;

        SaveData data = pendingLoad;
        pendingLoad = null;
        if (data == null) yield break;

        if (DayManager.Instance != null)
        {
            DayManager.Instance.RestoreTime(data.day, data.hour, data.minute);
        }

        if (PlayerWallet.Instance != null) PlayerWallet.Instance.SetMoney(data.money);
        if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.SetEnergy(data.energy);
        RestoreInventory(data);
        RestorePlayerPosition(data);
    }

    // Clears the starting inventory and restores the saved slots.
    private void RestoreInventory(SaveData data)
    {
        if (PlayerInventory.Instance == null) return;

        PlayerInventory.Instance.ClearAll();
        if (data.inventory == null) return;

        foreach (SavedItemStack saved in data.inventory)
        {
            ItemData item = FindItem(saved.itemId);
            if (item == null || saved.amount <= 0) continue;

            PlayerInventory.Instance.SetStack(saved.slotIndex, new ItemStack
            {
                item = item,
                amount = saved.amount
            });
        }
    }

    // Places the player where they were when the day ended.
    private void RestorePlayerPosition(SaveData data)
    {
        if (!data.hasPlayerPosition) return;

        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        Vector3 position = new Vector3(data.playerX, data.playerY, 0f);
        player.transform.position = position;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
        }
    }

    // Builds the id lookups once from the inspector catalogs.
    private void BuildLookups()
    {
        itemLookup.Clear();
        foreach (ItemData item in itemCatalog)
        {
            if (item != null) itemLookup[item.name] = item;
        }

        cropLookup.Clear();
        foreach (CropData crop in cropCatalog)
        {
            if (crop != null) cropLookup[crop.name] = crop;
        }
    }

    private ItemData FindItem(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return itemLookup.TryGetValue(id, out ItemData item) ? item : null;
    }

    private CropData FindCrop(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return cropLookup.TryGetValue(id, out CropData crop) ? crop : null;
    }

    // Reads the save file and returns null when it cannot be used.
    private SaveData ReadFile()
    {
        if (!File.Exists(SavePath)) return null;

        try
        {
            string json = File.ReadAllText(SavePath);
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Could not read the save file: " + exception.Message);
            return null;
        }
    }

    // Writes the save file as readable JSON.
    private void WriteFile(SaveData data)
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Could not write the save file: " + exception.Message);
        }
    }
}
