using UnityEngine;

//ukaze na postave armor, ktery ma hrac nasazeny
public class PlayerArmorVisual : MonoBehaviour
{
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private Transform armorParts;
    [SerializeField] private Transform faceParts;

    [Header("Oblicej (0 = nic)")]
    [SerializeField] [Range(0, 5)] private int hairType = 2;
    [SerializeField] [Range(0, 5)] private int faceHairType = 0;
    [SerializeField] [Range(1, 5)] private int hairColor = 1;
    [SerializeField] [Range(1, 5)] private int eyesType = 2;
    [SerializeField] [Range(1, 5)] private int eyesColor = 1;
    [SerializeField] [Range(1, 5)] private int eyebrowType = 2;
    [SerializeField] [Range(1, 5)] private int noseType = 1;
    [SerializeField] [Range(1, 2)] private int earsType = 1;

    private void OnEnable()
    {
        equipment.OnEquipmentChanged += UpdateVisual;
    }

    private void OnDisable()
    {
        equipment.OnEquipmentChanged -= UpdateVisual;
    }

    private void Start()
    {
        UpdateVisual();
    }

    public void UpdateVisual()
    {
        ArmorData armor = null;
        if (equipment.Armor != null) armor = equipment.Armor.Data as ArmorData;

        ShowArmorPart("HEADS", "Head", armor);
        ShowArmorPart("CHESTS", "Chest", armor);
        ShowArmorPart("ARMS", "Arm", armor);
        ShowArmorPart("BELTS", "Belt", armor);
        ShowArmorPart("LEGS", "Legs", armor);
        ShowArmorPart("FEET", "Feet", armor);

        UpdateFace(armor != null);
    }

    private void UpdateFace(bool hasHelmet)
    {
        //vlasy by z helmy trcely ven
        string hair = "";
        if (!hasHelmet) hair = $"Hair Type {hairType} Color {hairColor}";

        ShowPart(faceParts, "HAIRS", hair);
        ShowPart(faceParts, "FACE HAIRS", $"Face Hair Type {faceHairType} Color {hairColor}");
        ShowPart(faceParts, "EYEBROWS", $"Eyebrow Type {eyebrowType} Color {hairColor}");
        ShowPart(faceParts, "EYES", $"Eyes Type {eyesType} Color {eyesColor}");
        ShowPart(faceParts, "NOSES", $"Nose Type {noseType}");
        ShowPart(faceParts, "EARS", $"Ears Type {earsType}");
    }

    //bez armoru se dily schovaji
    private void ShowArmorPart(string groupName, string partName, ArmorData armor)
    {
        string wantedName = "";
        if (armor != null) wantedName = $"{partName} Armor Type {armor.ArmorSet} Color {armor.ArmorColor}";
        ShowPart(armorParts, groupName, wantedName);
    }

    //ve skupine zapne jen dil s danym jmenem
    private void ShowPart(Transform parent, string groupName, string wantedName)
    {
        Transform group = parent.Find(groupName);
        if (group == null)
        {
            Debug.LogWarning("Na postave chybi skupina " + groupName);
            return;
        }

        foreach (Transform part in group)
        {
            part.gameObject.SetActive(part.name == wantedName);
        }
    }
}
