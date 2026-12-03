using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Controls the Stardew-style shop: a scrollable stock list on top and the
// player's inventory grid on the bottom for selling.
public class ShopUI : MonoBehaviour
{
    // Single shop UI that survives scene changes.
    public static ShopUI Instance { get; private set; }

    [Header("References")]
    [Tooltip("Root panel hidden while the shop is closed.")]
    [SerializeField] private GameObject panel;

    [Tooltip("Full-screen dimmer shown behind the shop panel.")]
    [SerializeField] private GameObject screenOverlay;

    [Tooltip("Content transform for the scrollable stock list.")]
    [SerializeField] private Transform shopContent;

    [Tooltip("Grid parent that holds the player's shop inventory slots.")]
    [SerializeField] private Transform inventoryGrid;

    [Tooltip("Prefab used for one buy row.")]
    [SerializeField] private ShopRowUI rowPrefab;

    [Tooltip("Player controller disabled while the shop is open.")]
    [SerializeField] private PlayerController playerController;

    [Header("HUD")]
    [Tooltip("Optional label showing the player's money.")]
    [SerializeField] private TMP_Text moneyText;

    private Shop activeShop;
    private ShopInventorySlotUI[] inventorySlots;
    private float previousTimeScale = 1f;

    // Finds and binds the scene-authored inventory slots.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (inventoryGrid == null) return;

        inventorySlots = inventoryGrid.GetComponentsInChildren<ShopInventorySlotUI>(true);
        for (int i = 0; i < inventorySlots.Length; i++)
        {
            inventorySlots[i].Bind(i, this);
        }
    }

    // Hides the panel when the scene starts.
    private void Start()
    {
        EnsurePlayerController();
        if (panel != null) panel.SetActive(false);
        if (screenOverlay != null) screenOverlay.SetActive(false);
    }

    // Re-finds the persistent player if the scene reference was replaced.
    private void EnsurePlayerController()
    {
        if (playerController != null) return;

        playerController = PlayerController.Instance;
        if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
    }

    // Opens the shop, fills the lists, and pauses the game.
    public void Open(Shop shop)
    {
        if (activeShop != null) return;

        activeShop = shop;
        previousTimeScale = Time.timeScale;
        EnsurePlayerController();
        if (screenOverlay != null) screenOverlay.SetActive(true);
        if (panel != null) panel.SetActive(true);
        if (playerController != null) playerController.SetInputEnabled(false);
        Time.timeScale = 0f;
        Refresh();
    }

    // Closes the shop and resumes the game.
    public void Close()
    {
        activeShop = null;
        if (panel != null) panel.SetActive(false);
        if (screenOverlay != null) screenOverlay.SetActive(false);
        if (playerController != null) playerController.SetInputEnabled(true);
        Time.timeScale = previousTimeScale;
    }

    // Rebuilds the stock list, inventory grid, and money label.
    public void Refresh()
    {
        if (activeShop == null) return;

        RefreshStock();
        RefreshInventory();

        if (moneyText != null && PlayerWallet.Instance != null)
        {
            moneyText.text = PlayerWallet.Instance.Money + "g";
        }
    }

    // Sells one item, or the whole stack while Shift is held.
    public void SellFromSlot(int index)
    {
        if (activeShop == null || PlayerInventory.Instance == null) return;

        ItemStack stack = PlayerInventory.Instance.GetStack(index);
        if (stack == null || stack.item == null) return;
        if (!CanSell(stack.item)) return;

        bool sellStack = Keyboard.current != null &&
                         (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        int amount = sellStack ? stack.amount : 1;

        if (activeShop.Sell(stack.item, amount)) Refresh();
    }

    // Tools are not sold; seeds and crops can be sold.
    private static bool CanSell(ItemData item)
    {
        if (item == null || item.sellPrice <= 0) return false;
        if (item is ToolData && !(item is SeedItemData)) return false;
        return true;
    }

    // Rebuilds the scrollable stock list.
    private void RefreshStock()
    {
        if (shopContent == null || rowPrefab == null) return;

        ClearChildren(shopContent);
        foreach (ShopStock entry in activeShop.Stock)
        {
            if (entry.item == null || entry.stockAmount <= 0) continue;

            ShopRowUI row = Instantiate(rowPrefab, shopContent);
            row.SetupForBuy(activeShop, entry.item, this);
        }
    }

    // Repaints every shop inventory slot from the player's inventory.
    private void RefreshInventory()
    {
        if (PlayerInventory.Instance == null || inventorySlots == null) return;

        for (int i = 0; i < inventorySlots.Length && i < PlayerInventory.SlotCount; i++)
        {
            ItemStack stack = PlayerInventory.Instance.GetStack(i);
            inventorySlots[i].Refresh(stack, stack != null && CanSell(stack.item));
        }
    }

    // Removes old rows before rebuilding.
    private void ClearChildren(Transform parent)
    {
        if (parent == null) return;

        foreach (Transform child in parent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }
}
