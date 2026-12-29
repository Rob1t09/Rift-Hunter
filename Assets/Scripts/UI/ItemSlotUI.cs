using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemSlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Button button;
    [SerializeField] private Image itemIcon;
    [SerializeField] private Image typeIcon;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private GameObject selectedFrame;
    [SerializeField] private GameObject newDot;
    [SerializeField] private Color typeColor = new Color(0.60f, 0.52f, 0.79f);
    [SerializeField] private Color emptyTypeColor = new Color(0.29f, 0.22f, 0.45f);

    private ItemInstance item;
    private InventoryUI inventoryUI;

    public void Setup(ItemInstance newItem, Sprite typeSprite, bool isSelected, InventoryUI ui)
    {
        item = newItem;
        inventoryUI = ui;

        bool hasItem = item != null;
        button.interactable = hasItem;
        selectedFrame.SetActive(hasItem && isSelected);
        if (newDot != null) newDot.SetActive(hasItem && item.IsNew);

        typeIcon.sprite = typeSprite;
        typeIcon.enabled = typeSprite != null;

        //prazdny slot nema level ani obrazek
        if (!hasItem)
        {
            levelText.text = "";
            itemIcon.enabled = false;
            typeIcon.color = emptyTypeColor;
            return;
        }

        levelText.text = item.Level.ToString();
        typeIcon.color = typeColor;
        itemIcon.sprite = item.Data.Icon;
        itemIcon.enabled = item.Data.Icon != null;
    }

    //klik vybere item, prazdny slot vyber zrusi, dvojklik item nasadi
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || inventoryUI == null) return;

        ItemInstance clickedItem = item;
        inventoryUI.SelectItem(clickedItem);
        if (clickedItem != null && eventData.clickCount == 2) inventoryUI.EquipItem(clickedItem);
    }
}
