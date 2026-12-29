using System.Collections.Generic;
using UnityEngine;

//seznam vsech itemu ve hre, podle id se z nej nacita save
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Rift Hunter/Items/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [SerializeField] private List<ItemData> items = new List<ItemData>();
    public List<ItemData> Items => items;

    public ItemData GetItem(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        foreach (ItemData item in items)
        {
            if (item != null && item.Id == id) return item;
        }
        return null;
    }

    //hleda podle id, a kdyz se id zmenilo, tak podle jmena assetu
    public ItemData FindSavedItem(SavedItem savedItem)
    {
        ItemData found = GetItem(savedItem.id);
        if (found != null) return found;
        if (string.IsNullOrEmpty(savedItem.assetName)) return null;

        foreach (ItemData item in items)
        {
            if (item != null && item.name == savedItem.assetName) return item;
        }
        return null;
    }
}
