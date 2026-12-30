using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

//da hraci do ruky zbrane ve scene DungeonMap a doplni zbranim obrazky
//spousti se v menu: Tools -> Weapons -> Nastavit zbrane
//bezi jen v editoru, do hry se nedostane
public static class WeaponSetup
{
    private const string ModelFolder = "Assets/URP GanzSe Free Modular Character Pack/Prefabs";
    private const string IconFolder = "Assets/Sprites/UI/Inventory/Weapons/";

    [MenuItem("Tools/Weapons/Nastavit zbrane")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Nejdriv vypni Play mode.");
            return;
        }

        PlayerEquipment equipment = Object.FindAnyObjectByType<PlayerEquipment>();
        if (equipment == null)
        {
            Debug.LogError("Ve scene neni Player. Otevri scenu DungeonMap a zkus to znovu.");
            return;
        }

        if (!AddWeapons(equipment.gameObject)) return;
        AddIcons();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Zbrane jsou nastavene. Uloz scenu (Ctrl+S).");
    }

    private static bool AddWeapons(GameObject player)
    {
        Transform rightHand = FindChild(player.transform, "hand_r");
        Transform leftHand = FindChild(player.transform, "hand_l");
        if (rightHand == null || leftHand == null)
        {
            Debug.LogError("Postava nema ruce. Nejdriv spust Tools > Player > Nastavit postavu.");
            return false;
        }

        List<GameObject> models = FindModels();
        if (models.Count == 0)
        {
            Debug.LogError("Chybi modely zbrani ve slozce " + ModelFolder);
            return false;
        }

        Transform meleeHold = GetHold(rightHand, "MeleeHold", true, 15f, 1f);
        Transform bowHold = GetHold(leftHand, "BowHold", false, 0f, 0.65f); //luky jsou vetsi nez postava
        BowString bowString = GetBowString(bowHold, rightHand);

        PlayerWeaponVisual visual = player.GetComponent<PlayerWeaponVisual>();
        if (visual == null) visual = Undo.AddComponent<PlayerWeaponVisual>(player);
        SetField(visual, "equipment", player.GetComponent<PlayerEquipment>());
        SetField(visual, "combat", player.GetComponent<PlayerCombat>());
        SetField(visual, "rightHand", rightHand);
        SetField(visual, "leftHand", leftHand);
        SetField(visual, "meleeHold", meleeHold);
        SetField(visual, "bowHold", bowHold);
        SetField(visual, "bowString", bowString);
        SetArray(visual, "models", models);
        return true;
    }

    private static List<GameObject> FindModels()
    {
        List<GameObject> models = new List<GameObject>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new string[] { ModelFolder }))
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            string name = model.name;
            if (!name.StartsWith("FREE ")) continue;
            if (name.Contains(" SWORD ") || name.Contains(" HAMMER ") || name.Contains(" BOW ")) models.Add(model);
        }
        return models;
    }

    //misto pro zbran v dlani, kdyz uz existuje, necha ho byt
    private static Transform GetHold(Transform hand, string name, bool isRight, float tilt, float scale)
    {
        Transform oldHold = hand.Find(name);
        if (oldHold != null) return oldHold;

        string side = "_l";
        if (isRight) side = "_r";
        Vector3 index = FindChild(hand, "index_01" + side).position;
        Vector3 middle = FindChild(hand, "middle_01" + side).position;
        Vector3 pinky = FindChild(hand, "pinky_01" + side).position;

        Vector3 grip = (index - pinky).normalized; //smer cepele
        Vector3 fingers = (middle - hand.position).normalized;
        Vector3 up = Vector3.Cross(grip, fingers).normalized;
        Vector3 palm = up;
        if (isRight) palm = -up;

        GameObject holdObject = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(holdObject, "Setup weapons");
        holdObject.layer = hand.gameObject.layer;

        Transform hold = holdObject.transform;
        hold.SetParent(hand, false);
        float size = hand.lossyScale.x;
        hold.position = (index + pinky) / 2f + (palm * 0.042f - fingers * 0.012f) * size;
        hold.rotation = Quaternion.AngleAxis(tilt, up) * Quaternion.LookRotation(grip, up);
        hold.localScale = Vector3.one * scale;
        return hold;
    }

    private static BowString GetBowString(Transform bowHold, Transform rightHand)
    {
        BowString bowString = bowHold.GetComponent<BowString>();
        if (bowString == null)
        {
            LineRenderer line = Undo.AddComponent<LineRenderer>(bowHold.gameObject);
            line.useWorldSpace = false;
            line.positionCount = 3;
            line.startWidth = 0.02f;
            line.endWidth = 0.02f;
            line.startColor = new Color32(217, 209, 191, 255);
            line.endColor = new Color32(217, 209, 191, 255);
            line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bowString = Undo.AddComponent<BowString>(bowHold.gameObject);
        }
        SetField(bowString, "pullHand", rightHand);
        return bowString;
    }

    //doplni zbranim obrazek podle modelu a barvy, vlastni obrazky necha byt
    private static void AddIcons()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:MeleeWeaponData"))
        {
            MeleeWeaponData melee = AssetDatabase.LoadAssetAtPath<MeleeWeaponData>(AssetDatabase.GUIDToAssetPath(guid));
            SetIcon(melee, melee.ModelName);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:RangedWeaponData"))
        {
            RangedWeaponData ranged = AssetDatabase.LoadAssetAtPath<RangedWeaponData>(AssetDatabase.GUIDToAssetPath(guid));
            SetIcon(ranged, ranged.ModelName);
        }
    }

    private static void SetIcon(ItemData item, string modelName)
    {
        if (item.Icon != null && !AssetDatabase.GetAssetPath(item.Icon).StartsWith(IconFolder)) return;

        Sprite icon = GetIcon(modelName);
        if (icon == null || icon == item.Icon) return;

        SetField(item, "icon", icon);
        EditorUtility.SetDirty(item);
        Debug.Log("Obrazek nastaven: " + item.name);
    }

    private static Sprite GetIcon(string name)
    {
        string path = IconFolder + name + ".png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("Chybi obrazek: " + path);
            return null;
        }

        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || !importer.mipmapEnabled)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true; //ve slotu je obrazek mnohem mensi
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name) return child;
        }
        return null;
    }

    private static void SetArray(Object target, string fieldName, List<GameObject> values)
    {
        SerializedObject data = new SerializedObject(target);
        SerializedProperty property = data.FindProperty(fieldName);
        property.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetField(Object target, string fieldName, Object value)
    {
        SerializedObject data = new SerializedObject(target);
        SerializedProperty property = data.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError(target.GetType().Name + " nema field " + fieldName);
            return;
        }
        property.objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
