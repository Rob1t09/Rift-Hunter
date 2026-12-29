using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public const int MaxItems = 100;

    public event System.Action OnInventoryChanged;

    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private ItemDatabase database;
    [SerializeField] private bool addNewItems = true; //jen na testovani, pred vydanim hry vypnout

    [Header("Default Items")]
    [SerializeField] private MeleeWeaponData defaultMelee;
    [SerializeField] private RangedWeaponData defaultRanged;

    private List<ItemInstance> items = new List<ItemInstance>();
    private bool canSave = false;

    public List<ItemInstance> Items => items;
    public PlayerEquipment Equipment => equipment;
    public bool IsFull => items.Count >= MaxItems;

    private void Start()
    {
        SaveManager.LoadIfNeeded();

        //bez databaze by se save prepsal prazdnym inventarem
        canSave = database != null && database.Items.Count > 0;
        if (!canSave) Debug.LogError("PlayerInventory nema ItemDatabase nebo je prazdna, inventar se nebude ukladat.");

        if (SaveManager.HasInventory && canSave) LoadInventory();
        if (addNewItems && canSave) AddNewItems();
        EquipDefaultWeapons();
        InventoryChanged();
    }

    //prida z databaze kazdy novy item, prodane itemy uz znovu neprida
    private void AddNewItems()
    {
        foreach (ItemData data in database.Items)
        {
            if (data == null || IsFull || SaveManager.KnownItemIds.Contains(data.Id)) continue;

            if (!HasItem(data))
            {
                ItemInstance item = new ItemInstance(data, 1);
                item.IsNew = true;
                items.Add(item);
            }
            SaveManager.KnownItemIds.Add(data.Id);
        }
    }

    private bool HasItem(ItemData data)
    {
        foreach (ItemInstance item in items)
        {
            if (item.Data == data) return true;
        }
        foreach (ItemInstance item in equipment.GetAllEquipped())
        {
            if (item.Data == data) return true;
        }
        return false;
    }

    //na zacatku dungeonu da zbran levelu 1, kdyz nejaka chybi
    private void EquipDefaultWeapons()
    {
        if (equipment.Melee == null && defaultMelee != null)
        {
            equipment.Equip(new ItemInstance(defaultMelee, 1));
        }
        if (equipment.Ranged == null && defaultRanged != null)
        {
            equipment.Equip(new ItemInstance(defaultRanged, 1));
        }
    }

    public bool AddItem(ItemInstance item)
    {
        if (item == null || IsFull) return false;

        item.IsNew = true;
        items.Add(item);
        InventoryChanged();
        return true;
    }

    //hrac na item klikl, uz neni novy
    public void MarkAsSeen(ItemInstance item)
    {
        if (item == null || !item.IsNew) return;

        item.IsNew = false;
        SaveInventory();
    }

    //nasadi item z batohu, stary item jde na jeho misto
    public bool EquipItem(ItemInstance item)
    {
        int index = items.IndexOf(item);
        if (index == -1) return false;

        ItemInstance oldItem = equipment.GetEquipped(item.Data.Type);
        if (!equipment.Equip(item)) return false;

        if (oldItem != null)
        {
            items[index] = oldItem;
        }
        else
        {
            items.RemoveAt(index);
        }

        InventoryChanged();
        return true;
    }

    //sunda item a da ho na konec batohu
    public bool UnequipItem(ItemInstance item)
    {
        if (IsFull) return false;
        if (!equipment.Unequip(item)) return false;

        items.Add(item);
        InventoryChanged();
        return true;
    }

    //zatim item jen smaze, pozdeji sem pridat penize
    public bool SellItem(ItemInstance item)
    {
        if (!items.Remove(item)) return false;

        InventoryChanged();
        return true;
    }

    private void InventoryChanged()
    {
        SaveInventory();
        OnInventoryChanged?.Invoke();
    }

    // ---------- Save ----------

    private void LoadInventory()
    {
        foreach (SavedItem savedItem in SaveManager.InventoryItems)
        {
            ItemInstance item = CreateItem(savedItem);
            if (item != null) items.Add(item);
        }
        foreach (SavedItem savedItem in SaveManager.EquippedItems)
        {
            ItemInstance item = CreateItem(savedItem);
            if (item != null) equipment.Equip(item);
        }
    }

    //najde item v databazi, kdyz uz tam neni, z inventare zmizi
    private ItemInstance CreateItem(SavedItem savedItem)
    {
        ItemData data = database.FindSavedItem(savedItem);
        if (data == null)
        {
            Debug.LogWarning($"Item '{savedItem.id}' uz neni v ItemDatabase, z inventare byl odebran.");
            return null;
        }

        ItemInstance item = new ItemInstance(data, savedItem.level);
        item.IsNew = savedItem.isNew;
        return item;
    }

    private void SaveInventory()
    {
        if (!canSave) return;

        List<SavedItem> savedItems = new List<SavedItem>();
        List<SavedItem> savedEquipped = new List<SavedItem>();
        if (!AddSavedItems(items, savedItems)) return;
        if (!AddSavedItems(equipment.GetAllEquipped(), savedEquipped)) return;

        SaveManager.SaveInventory(savedItems, savedEquipped);
    }

    //vrati false, kdyz by item nesel ze savu zase nacist
    private bool AddSavedItems(List<ItemInstance> source, List<SavedItem> target)
    {
        foreach (ItemInstance item in source)
        {
            if (database.GetItem(item.Data.Id) != item.Data)
            {
                Debug.LogError($"Inventar se neulozil: item '{item.Data.name}' neni v ItemDatabase, nebo ma prazdne ci stejne id jako jiny item.");
                return false;
            }

            SavedItem savedItem = new SavedItem();
            savedItem.id = item.Data.Id;
            savedItem.assetName = item.Data.name;
            savedItem.level = item.Level;
            savedItem.isNew = item.IsNew;
            target.Add(savedItem);
        }
        return true;
    }
}
