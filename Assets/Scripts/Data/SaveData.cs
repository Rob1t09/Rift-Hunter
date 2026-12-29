using UnityEngine;
using System.Collections.Generic;


[System.Serializable]
public class SaveData
{
    public List<string> finishedLocationIds = new List<string>();
    public int highestFinishedDifficulty = 0;

    public bool hasInventory = false; //false = hrac jeste nema ulozeny inventar
    public List<SavedItem> inventoryItems = new List<SavedItem>();
    public List<SavedItem> equippedItems = new List<SavedItem>();
    public List<string> knownItemIds = new List<string>(); //itemy, ktere uz hrac nekdy dostal z databaze
}
