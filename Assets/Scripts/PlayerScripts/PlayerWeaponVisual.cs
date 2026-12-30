using UnityEngine;

//ukaze v ruce naposledy pouzitou zbran
public class PlayerWeaponVisual : MonoBehaviour
{
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private PlayerCombat combat;

    [Header("Mista v rukou")]
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform meleeHold;
    [SerializeField] private Transform bowHold;
    [SerializeField] private BowString bowString;

    [Header("Vsechny modely zbrani")]
    [SerializeField] private GameObject[] models;

    private bool holdsBow; //na zacatku ma hrac v ruce mec
    private GameObject meleePrefab;
    private GameObject bowPrefab;
    private GameObject meleeObject;
    private GameObject bowObject;
    private HandGrip rightGrip;
    private HandGrip leftGrip;

    private void Awake()
    {
        rightGrip = new HandGrip(rightHand, true);
        leftGrip = new HandGrip(leftHand, false);
    }

    private void OnEnable()
    {
        equipment.OnEquipmentChanged += UpdateVisual;
        combat.OnMeleeAttack += HoldMelee;
        combat.OnRangedAttack += HoldBow;
    }

    private void OnDisable()
    {
        equipment.OnEquipmentChanged -= UpdateVisual;
        combat.OnMeleeAttack -= HoldMelee;
        combat.OnRangedAttack -= HoldBow;
    }

    private void Start()
    {
        UpdateVisual();
    }

    private void HoldMelee()
    {
        holdsBow = false;
        UpdateVisual();
    }

    private void HoldBow()
    {
        holdsBow = true;
        UpdateVisual();
        bowString.Pull();
    }

    private void UpdateVisual()
    {
        MeleeWeaponData melee = null;
        if (equipment.Melee != null) melee = equipment.Melee.Data as MeleeWeaponData;
        GameObject newMelee = null;
        if (melee != null) newMelee = FindModel(melee.ModelName);
        if (newMelee != meleePrefab)
        {
            meleeObject = ReplaceModel(meleeObject, newMelee, meleeHold);
            meleePrefab = newMelee;
        }

        RangedWeaponData ranged = null;
        if (equipment.Ranged != null) ranged = equipment.Ranged.Data as RangedWeaponData;
        GameObject newBow = null;
        if (ranged != null) newBow = FindModel(ranged.ModelName);
        if (newBow != bowPrefab)
        {
            bowObject = ReplaceModel(bowObject, newBow, bowHold);
            bowPrefab = newBow;
            if (ranged != null) bowString.SetBow(ranged.BowModel);
        }

        meleeHold.gameObject.SetActive(!holdsBow && meleeObject != null);
        bowHold.gameObject.SetActive(holdsBow && bowObject != null);
    }

    private GameObject ReplaceModel(GameObject oldObject, GameObject prefab, Transform hold)
    {
        if (oldObject != null) Destroy(oldObject);
        if (prefab == null) return null;

        GameObject newObject = Instantiate(prefab, hold);
        newObject.layer = hold.gameObject.layer; //aby ji videla kamera v inventari
        return newObject;
    }

    private GameObject FindModel(string modelName)
    {
        foreach (GameObject model in models)
        {
            if (model != null && model.name == modelName) return model;
        }
        Debug.LogWarning("Chybi model zbrane " + modelName);
        return null;
    }

    //po animaci sevre prsty ruky, ktera drzi zbran
    private void LateUpdate()
    {
        if (meleeHold.gameObject.activeSelf) rightGrip.Close();
        if (bowHold.gameObject.activeSelf) leftGrip.Close();
    }
}
