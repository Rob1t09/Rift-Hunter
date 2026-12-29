using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private GameObject panel;
    [SerializeField] private ItemDetailUI detail;
    [SerializeField] private PlayerStatsUI playerStats;
    [SerializeField] private Camera playerCamera;

    [Header("Nasazene itemy")]
    [SerializeField] private ItemSlotUI meleeSlot;
    [SerializeField] private ItemSlotUI armorSlot;
    [SerializeField] private ItemSlotUI rangedSlot;
    [SerializeField] private ItemSlotUI[] artifactSlots;

    [Header("Batoh")]
    [SerializeField] private Transform slotContainer;
    [SerializeField] private ItemSlotUI slotPrefab;
    [SerializeField] private int minSlots = 15;
    [SerializeField] private TMP_Text countText;

    [Header("Filtr (All, Melee, Ranged, Armor, Artifact)")]
    [SerializeField] private Button[] filterButtons;

    [Header("Razeni (New, Level, Type)")]
    [SerializeField] private Button sortButton;
    [SerializeField] private TMP_Text sortText;
    [SerializeField] private GameObject sortMenu;
    [SerializeField] private Button[] sortButtons;

    [Header("Ikonky typu (Melee, Ranged, Armor, Artifact)")]
    [SerializeField] private Sprite[] typeSprites;

    private InputAction inventoryAction;
    private InputActionMap playerMap;
    private List<ItemSlotUI> slots = new List<ItemSlotUI>();
    private ItemInstance selectedItem;
    private int filterIndex = 0; //0 = vsechno
    private int sortIndex = 0; //0 = od nejnovejsiho
    private bool isOpen = false;

    private void Awake()
    {
        inventoryAction = InputSystem.actions.FindAction("Inventory");
        playerMap = InputSystem.actions.FindActionMap("Player");

        for (int i = 0; i < filterButtons.Length; i++)
        {
            int index = i;
            filterButtons[i].onClick.AddListener(() => SetFilter(index));
        }

        if (sortButton != null)
        {
            sortButton.onClick.AddListener(ToggleSortMenu);
            for (int i = 0; i < sortButtons.Length; i++)
            {
                int index = i;
                sortButtons[i].onClick.AddListener(() => SetSort(index));
            }
        }

        panel.SetActive(false);
        playerCamera.enabled = false;
    }

    private void OnEnable()
    {
        inventory.OnInventoryChanged += UpdateUI;
    }

    private void OnDisable()
    {
        inventory.OnInventoryChanged -= UpdateUI;
        if (isOpen) Close();
    }

    private void Update()
    {
        if (inventoryAction == null || !inventoryAction.WasPressedThisFrame()) return;

        if (isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    //pauzne hru a vypne ovladani hrace
    private void Open()
    {
        isOpen = true;
        Time.timeScale = 0f;
        playerMap.Disable();
        inventoryAction.Enable(); //inventar musi jit zavrit
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        panel.SetActive(true);
        playerCamera.enabled = true;
        selectedItem = null; //po otevreni ukaze staty hrace
        UpdateUI();
    }

    private void Close()
    {
        isOpen = false;
        Time.timeScale = 1f;
        playerMap.Enable();

        if (panel != null) panel.SetActive(false);
        if (playerCamera != null) playerCamera.enabled = false;
    }

    public void SelectItem(ItemInstance item)
    {
        selectedItem = item;
        inventory.MarkAsSeen(item);
        UpdateUI();
    }

    //dvojklik, nasazeny item se tim nesunda
    public void EquipItem(ItemInstance item)
    {
        inventory.EquipItem(item);
    }

    //klik mimo item zrusi vyber
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isOpen || eventData.button != PointerEventData.InputButton.Left) return;

        CloseSortMenu();

        //klik na scrollbar nic nerusi
        GameObject pressed = eventData.pointerPressRaycast.gameObject;
        if (pressed != null && pressed.GetComponentInParent<Scrollbar>() != null) return;

        //klik na pravy panel taky ne
        RectTransform rightPanel = detail.GetComponent<RectTransform>();
        if (RectTransformUtility.RectangleContainsScreenPoint(rightPanel, eventData.position)) return;

        SelectItem(null);
    }

    private void SetFilter(int index)
    {
        filterIndex = index;
        UpdateUI();
    }

    private void SetSort(int index)
    {
        sortIndex = index;
        UpdateUI();
    }

    private void ToggleSortMenu()
    {
        sortMenu.SetActive(!sortMenu.activeSelf);
    }

    private void CloseSortMenu()
    {
        if (sortMenu != null) sortMenu.SetActive(false);
    }

    private void UpdateUI()
    {
        if (!isOpen) return;

        //prodany item uz neni vybrany
        if (!inventory.Items.Contains(selectedItem) && !inventory.Equipment.IsEquipped(selectedItem))
        {
            selectedItem = null;
        }

        UpdateEquipment();
        UpdateItems();
        UpdateFilters();
        UpdateSort();
        countText.text = $"{inventory.Items.Count} / {PlayerInventory.MaxItems}";
        detail.Show(selectedItem);

        //kdyz neni vybrany item, ukaze staty hrace
        if (playerStats != null) playerStats.Show(selectedItem == null);
    }

    private void UpdateEquipment()
    {
        PlayerEquipment equipment = inventory.Equipment;
        SetupSlot(meleeSlot, equipment.Melee, ItemType.Melee);
        SetupSlot(armorSlot, equipment.Armor, ItemType.Armor);
        SetupSlot(rangedSlot, equipment.Ranged, ItemType.Ranged);

        for (int i = 0; i < artifactSlots.Length; i++)
        {
            SetupSlot(artifactSlots[i], equipment.Artifacts[i], ItemType.Artifact);
        }
    }

    private void SetupSlot(ItemSlotUI slot, ItemInstance item, ItemType type)
    {
        slot.Setup(item, typeSprites[(int)type], item == selectedItem, this);
    }

    //New = naposledy ziskane, Level = nejvyssi, Type = podle typu
    private List<ItemInstance> SortItems(List<ItemInstance> source)
    {
        if (sortIndex == 1) return source.OrderByDescending(item => item.Level).ThenBy(item => item.Data.Type).ToList();
        if (sortIndex == 2) return source.OrderBy(item => item.Data.Type).ThenByDescending(item => item.Level).ToList();

        //novy item se pridava na konec, proto staci seznam otocit
        List<ItemInstance> newest = new List<ItemInstance>(source);
        newest.Reverse();
        return newest;
    }

    //ukaze itemy podle filtru a doplni prazdne sloty
    private void UpdateItems()
    {
        List<ItemInstance> shownItems = new List<ItemInstance>();
        foreach (ItemInstance item in inventory.Items)
        {
            if (filterIndex == 0 || (int)item.Data.Type == filterIndex - 1)
            {
                shownItems.Add(item);
            }
        }

        shownItems = SortItems(shownItems);

        int slotCount = Mathf.Max(minSlots, shownItems.Count);
        while (slots.Count < slotCount)
        {
            slots.Add(Instantiate(slotPrefab, slotContainer));
        }

        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].gameObject.SetActive(i < slotCount);

            if (i < shownItems.Count)
            {
                SetupSlot(slots[i], shownItems[i], shownItems[i].Data.Type);
            }
            else
            {
                slots[i].Setup(null, null, false, this);
            }
        }
    }

    private void UpdateFilters()
    {
        for (int i = 0; i < filterButtons.Length; i++)
        {
            filterButtons[i].transform.Find("Selected").gameObject.SetActive(i == filterIndex);
        }
    }

    private void UpdateSort()
    {
        if (sortButton == null) return;

        CloseSortMenu();
        for (int i = 0; i < sortButtons.Length; i++)
        {
            sortButtons[i].transform.Find("Selected").gameObject.SetActive(i == sortIndex);
        }
        sortText.text = "Sort: " + sortButtons[sortIndex].GetComponentInChildren<TMP_Text>(true).text;
    }
}
