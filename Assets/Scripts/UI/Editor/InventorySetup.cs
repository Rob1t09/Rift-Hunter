using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

//vytvori inventar ve scene DungeonMap, nebo doplni co v nem chybi
//spousti se v menu: Tools -> Inventory -> Nastavit inventar
//bezi jen v editoru, do hry se nedostane
public static class InventorySetup
{
    private const string SpriteFolder = "Assets/Sprites/UI/Inventory/";
    private const string FontFolder = "Assets/Fonts/";
    private const string SlotPath = "Assets/Prefabs/UI/ItemSlot.prefab";
    private const string RowPath = "Assets/Prefabs/UI/StatRow.prefab";
    private const string TexturePath = "Assets/Sprites/UI/Inventory/PlayerView.renderTexture";
    private const string CanvasName = "InventoryCanvas";
    private const string ArmorIconFolder = "Assets/Sprites/UI/Inventory/Armor/";
    private const string CameraName = "InventoryCamera";

    private static readonly string[] TypeNames = { "TypeMelee", "TypeRanged", "TypeArmor", "TypeArtifact" };

    private static readonly string[] SortOptions = { "New", "Level", "Type" };

    private static TMP_FontAsset pixelFont;
    private static TMP_FontAsset titleFont;
    private static TMP_FontAsset textFont;

    private static readonly Color TextColor = new Color32(243, 237, 249, 255);
    private static readonly Color MutedColor = new Color32(195, 182, 216, 255);
    private static readonly Color GoldColor = new Color32(255, 217, 138, 255);
    private static readonly Color LineColor = new Color32(51, 38, 79, 255);

    //kdyz inventar neni, vytvori ho, kdyz uz je, jen doplni co chybi
    [MenuItem("Tools/Inventory/Nastavit inventar")]
    public static void Create()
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

        InventoryUI ui = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        if (ui == null && !SetupSprites()) return;

        pixelFont = GetFont("Silkscreen-Regular");
        titleFont = GetFont("Silkscreen-Bold");
        textFont = GetFont("NotoSans-Regular");
        if (pixelFont == null || titleFont == null || textFont == null) return;

        PlayerInventory inventory = SetupPlayer(equipment);
        RenderTexture texture = GetRenderTexture();
        Camera camera = GetCamera(equipment.transform, texture);

        if (ui == null)
        {
            ui = CreateCanvas(inventory, camera, texture, GetSlotPrefab(), GetRowPrefab());
            Debug.Log("Vytvoren novy inventar.");
        }
        SetField(ui, "inventory", inventory);
        SetField(ui, "playerCamera", camera);
        AddNewDot();
        FixStatRowFont();
        RemoveNameSort(ui);
        AddSortBar(ui);

        ItemDetailUI detail = ui.GetComponentInChildren<ItemDetailUI>(true);
        if (detail == null)
        {
            Debug.LogError("V inventari chybi Item Detail. Smaz " + CanvasName + " a zkus to znovu.");
            return;
        }
        SetField(detail, "inventory", inventory);
        AddSellButton(detail);
        AddPlayerStats(ui, detail, equipment.gameObject);
        AddArmorIcons();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Inventar je hotovy. Uloz scenu (Ctrl+S).");
    }

    //doplni armorum obrazek podle setu a barvy, vlastni obrazky necha byt
    private static void AddArmorIcons()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:ArmorData"))
        {
            ArmorData armor = AssetDatabase.LoadAssetAtPath<ArmorData>(AssetDatabase.GUIDToAssetPath(guid));
            if (armor.Icon != null && !AssetDatabase.GetAssetPath(armor.Icon).StartsWith(ArmorIconFolder)) continue;

            Sprite icon = GetArmorIcon("Armor " + armor.ArmorSet + " Color " + armor.ArmorColor);
            if (icon == null || icon == armor.Icon) continue;

            SetField(armor, "icon", icon);
            EditorUtility.SetDirty(armor);
            Debug.Log("Obrazek nastaven: " + armor.name);
        }
    }

    private static Sprite GetArmorIcon(string name)
    {
        string path = ArmorIconFolder + name + ".png";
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

    private static void AddSellButton(ItemDetailUI detail)
    {
        Transform area = detail.transform.Find("Detail Content");
        if (area == null)
        {
            Debug.LogError("V objektu " + detail.name + " chybi Detail Content.");
            return;
        }

        Transform oldButton = area.Find("Sell Button");
        if (oldButton != null)
        {
            SetField(detail, "sellButton", oldButton.GetComponent<Button>());
            return;
        }

        GameObject buttonObject = CreateObject("Sell Button", area, 356f, 756f, 160f, 56f);
        Undo.RegisterCreatedObjectUndo(buttonObject, "Create inventory");
        Image image = AddBox(buttonObject, "BoxSlot");
        image.raycastTarget = true;
        Button button = AddButton(buttonObject, image);
        AddText(CreateObject("Text", buttonObject.transform, 0f, 0f, 160f, 56f), "Sell", titleFont, 22f, TextColor, TextAlignmentOptions.Center);

        SetField(detail, "sellButton", button);
        Debug.Log("Pridano tlacitko Sell.");
    }

    //prida do prefabu slotu tecku pro novy item
    private static void AddNewDot()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SlotPath) == null)
        {
            Debug.LogError("Chybi prefab " + SlotPath);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(SlotPath);
        Transform oldDot = root.transform.Find("New Dot");
        if (oldDot == null)
        {
            Color dotColor = Color.white;
            GameObject dot = CreateObject("New Dot", root.transform, 122f, 14f, 16f, 16f);
            AddImage(CreateObject("Part 1", dot.transform, 4f, 0f, 8f, 16f), null, dotColor);
            AddImage(CreateObject("Part 2", dot.transform, 0f, 4f, 16f, 8f), null, dotColor);
            dot.SetActive(false);

            SetField(root.GetComponent<ItemSlotUI>(), "newDot", dot);
            PrefabUtility.SaveAsPrefabAsset(root, SlotPath);
            Debug.Log("Pridana tecka pro novy item.");
        }
        else
        {
            //puvodni ruzovou tecku prebarvi na bilou
            Color32 oldColor = new Color32(255, 122, 217, 255);
            bool isChanged = false;
            foreach (Image image in oldDot.GetComponentsInChildren<Image>(true))
            {
                if (!oldColor.Equals((Color32)image.color)) continue;
                image.color = Color.white;
                isChanged = true;
            }

            if (isChanged)
            {
                PrefabUtility.SaveAsPrefabAsset(root, SlotPath);
                Debug.Log("Tecka je ted bila.");
            }
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    //rozdil ve statech bude ve stejnem fontu jako hodnota
    private static void FixStatRowFont()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RowPath) == null) return;

        GameObject root = PrefabUtility.LoadPrefabContents(RowPath);
        Transform difference = root.transform.Find("Difference");
        if (difference != null)
        {
            TMP_Text text = difference.GetComponent<TMP_Text>();
            if (text != null && text.font == textFont)
            {
                text.font = pixelFont;
                PrefabUtility.SaveAsPrefabAsset(root, RowPath);
                Debug.Log("Font rozdilu ve statech je opraveny.");
            }
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    //odebere z menu razeni podle jmena
    private static void RemoveNameSort(InventoryUI ui)
    {
        SerializedObject data = new SerializedObject(ui);
        GameObject menu = data.FindProperty("sortMenu").objectReferenceValue as GameObject;
        if (menu == null) return;
        Transform nameOption = menu.transform.Find("Sort Name");
        if (nameOption == null) return;

        List<Object> buttons = new List<Object>();
        foreach (string option in SortOptions)
        {
            Transform button = menu.transform.Find("Sort " + option);
            if (button != null) buttons.Add(button.GetComponent<Button>());
        }
        SetArray(ui, "sortButtons", buttons.ToArray());

        Undo.DestroyObjectImmediate(nameOption.gameObject);
        SetRect(menu.GetComponent<RectTransform>(), 0f, -164f, 280f, 160f);
        Debug.Log("Odebrano razeni podle jmena.");
    }

    //lista pod batohem: vlevo razeni, vpravo pocet itemu
    private static void AddSortBar(InventoryUI ui)
    {
        SerializedObject data = new SerializedObject(ui);
        if (data.FindProperty("sortButton").objectReferenceValue != null) return;

        SerializedProperty filters = data.FindProperty("filterButtons");
        TMP_Text count = data.FindProperty("countText").objectReferenceValue as TMP_Text;
        Transform slots = data.FindProperty("slotContainer").objectReferenceValue as Transform;
        ScrollRect list = null;
        if (slots != null) list = slots.GetComponentInParent<ScrollRect>(true);
        if (count == null || list == null)
        {
            Debug.LogError("V InventoryUI chybi Count Text nebo Slot Container, razeni nejde pridat.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, "Create inventory");

        //typy pres celou sirku batohu
        for (int i = 0; i < filters.arraySize; i++)
        {
            Button filter = filters.GetArrayElementAtIndex(i).objectReferenceValue as Button;
            if (filter == null) continue;

            SetRect(filter.GetComponent<RectTransform>(), 744f + i * 103f, 84f, 100f, 76f);
            WidenFilter(filter.transform);
            Transform selected = filter.transform.Find("Selected");
            if (selected != null)
            {
                SetRect(selected.GetComponent<RectTransform>(), 0f, 0f, 100f, 76f);
                WidenFilter(selected);
            }
        }

        //kratsi batoh, aby se pod nej vesla lista
        SetRect(list.GetComponent<RectTransform>(), 744f, 184f, 512f, 740f);
        SetRect(list.viewport, 0f, 0f, 488f, 740f);
        SetRect(list.verticalScrollbar.GetComponent<RectTransform>(), 500f, 0f, 12f, 740f);

        GameObject bar = CreateObject("Sort Bar", list.transform.parent, 744f, 940f, 512f, 56f);
        bar.transform.SetSiblingIndex(list.transform.GetSiblingIndex() + 1);

        count.transform.SetParent(bar.transform, false);
        SetRect(count.GetComponent<RectTransform>(), 300f, 0f, 212f, 56f);

        GameObject buttonObject = CreateObject("Sort Button", bar.transform, 0f, 0f, 280f, 56f);
        Image buttonImage = AddBox(buttonObject, "BoxSlot");
        buttonImage.raycastTarget = true;
        Button button = AddButton(buttonObject, buttonImage);
        TMP_Text sortText = AddText(CreateObject("Text", buttonObject.transform, 16f, 0f, 216f, 56f), "Sort: New", pixelFont, 22f, TextColor, TextAlignmentOptions.Left);

        //sipka nahoru ze tri obdelniku
        GameObject arrow = CreateObject("Arrow", buttonObject.transform, 240f, 22f, 20f, 12f);
        AddImage(CreateObject("Part 1", arrow.transform, 8f, 0f, 4f, 4f), null, MutedColor);
        AddImage(CreateObject("Part 2", arrow.transform, 4f, 4f, 12f, 4f), null, MutedColor);
        AddImage(CreateObject("Part 3", arrow.transform, 0f, 8f, 20f, 4f), null, MutedColor);

        //menu se otevira nahoru
        GameObject menu = CreateObject("Sort Menu", bar.transform, 0f, -164f, 280f, 160f);
        AddBox(menu, "BoxPanel").raycastTarget = true;
        Object[] optionButtons = new Object[SortOptions.Length];
        for (int i = 0; i < SortOptions.Length; i++)
        {
            GameObject option = CreateObject("Sort " + SortOptions[i], menu.transform, 8f, 8f + i * 48f, 264f, 48f);
            Image optionImage = AddImage(option, null, new Color32(31, 21, 56, 255));
            optionImage.raycastTarget = true;
            optionButtons[i] = AddButton(option, optionImage);

            GameObject selected = CreateObject("Selected", option.transform, 0f, 0f, 264f, 48f);
            AddImage(selected, null, new Color32(67, 41, 111, 255));
            selected.SetActive(i == 0);
            AddText(CreateObject("Text", option.transform, 12f, 0f, 240f, 48f), SortOptions[i], textFont, 24f, TextColor, TextAlignmentOptions.Left);
        }
        menu.SetActive(false);

        SetField(ui, "sortButton", button);
        SetField(ui, "sortText", sortText);
        SetField(ui, "sortMenu", menu);
        SetArray(ui, "sortButtons", optionButtons);
        Debug.Log("Pridano razeni itemu.");
    }

    private static void WidenFilter(Transform filter)
    {
        Transform line = filter.Find("Line");
        if (line != null) SetRect(line.GetComponent<RectTransform>(), 0f, 72f, 100f, 4f);
        Transform icon = filter.Find("Icon");
        if (icon != null) SetRect(icon.GetComponent<RectTransform>(), 30f, 16f, 40f, 40f);
    }

    //panel se staty hrace, je na stejnem miste jako detail itemu
    private static void AddPlayerStats(InventoryUI ui, ItemDetailUI detail, GameObject player)
    {
        PlayerStatsUI statsUI = detail.GetComponentInChildren<PlayerStatsUI>(true);
        if (statsUI == null)
        {
            statsUI = CreatePlayerStats(detail.transform);
            Debug.Log("Pridan panel Player Stats.");
        }

        SetField(statsUI, "stats", player.GetComponent<PlayerStats>());
        SetField(statsUI, "health", player.GetComponent<Health>());
        SetField(statsUI, "controller", player.GetComponent<PlayerController>());
        SetField(ui, "playerStats", statsUI);

        //poradi je stejne jako v enumu PlayerStatLine
        string[] rowNames = { "Melee Damage", "Melee Attack Speed", "Ranged Damage", "Ranged Attack Speed", "Projectiles", "Max Health", "Move Speed", "Damage Reduction", "Mana Gain" };
        for (int i = 0; i < rowNames.Length; i++)
        {
            AddStatHover(statsUI, rowNames[i], (PlayerStatLine)i);
        }

        StatTooltipUI tooltip = statsUI.GetComponentInChildren<StatTooltipUI>(true);
        if (tooltip == null)
        {
            tooltip = CreateStatTooltip(statsUI.transform);
            Debug.Log("Pridano okenko se zdroji statu.");
        }
        SetField(statsUI, "tooltip", tooltip);
    }

    //radek zacne reagovat na mys
    private static void AddStatHover(PlayerStatsUI statsUI, string rowName, PlayerStatLine line)
    {
        Transform row = statsUI.transform.Find(rowName);
        if (row == null)
        {
            Debug.LogWarning("V Player Stats chybi radek " + rowName + ", zdroje u nej nepujdou zobrazit.");
            return;
        }
        if (row.GetComponent<StatHoverUI>() != null) return;

        GameObject highlightObject = CreateObject("Highlight", row, -16f, 0f, 464f, 50f);
        Undo.RegisterCreatedObjectUndo(highlightObject, "Create inventory");
        highlightObject.transform.SetAsFirstSibling(); //aby byl za textem
        Image highlight = AddImage(highlightObject, null, Color.clear);
        highlight.raycastTarget = true;

        StatHoverUI hover = Undo.AddComponent<StatHoverUI>(row.gameObject);
        SetField(hover, "statsUI", statsUI);
        SetField(hover, "highlight", highlight);

        SerializedObject data = new SerializedObject(hover);
        data.FindProperty("line").enumValueIndex = (int)line;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static StatTooltipUI CreateStatTooltip(Transform parent)
    {
        GameObject root = CreateObject("Stat Tooltip", parent, -420f, 0f, 408f, 200f);
        Undo.RegisterCreatedObjectUndo(root, "Create inventory");
        Color borderColor = new Color32(106, 81, 153, 255);
        AddTooltipBox(root.transform, "Border 1", 4f, 0f, borderColor);
        AddTooltipBox(root.transform, "Border 2", 0f, 4f, borderColor);
        AddTooltipBox(root.transform, "Box", 4f, 4f, new Color32(31, 21, 56, 255));

        StatTooltipUI tooltip = root.AddComponent<StatTooltipUI>();
        AddTooltipHeader(tooltip, "Flat", "flatHeader", "flatTotalText");
        AddTooltipHeader(tooltip, "Multiplicative", "percentHeader", "percentTotalText");

        //vzor pro radky, ve hre se podle nej vytvori kopie
        GameObject rowObject = CreateObject("Row Template", root.transform, 28f, 0f, 352f, 40f);
        TMP_Text difference = AddText(CreateObject("Amount", rowObject.transform, 0f, 0f, 116f, 40f), "+5", pixelFont, 24f, TextColor, TextAlignmentOptions.Left);
        TMP_Text label = AddText(CreateObject("Name", rowObject.transform, 124f, 0f, 228f, 40f), "Item", textFont, 22f, TextColor, TextAlignmentOptions.Left);
        TMP_Text value = AddText(CreateObject("Value", rowObject.transform, 352f, 0f, 0f, 40f), "", pixelFont, 24f, TextColor, TextAlignmentOptions.Right);
        label.overflowMode = TextOverflowModes.Ellipsis; //moc dlouhe jmeno zkrati

        StatRowUI row = rowObject.AddComponent<StatRowUI>();
        SetField(row, "labelText", label);
        SetField(row, "differenceText", difference);
        SetField(row, "valueText", value);
        rowObject.SetActive(false);
        SetField(tooltip, "rowTemplate", row);

        root.SetActive(false);
        return tooltip;
    }

    private static void AddTooltipBox(Transform parent, string name, float spaceX, float spaceY, Color color)
    {
        GameObject box = CreateObject(name, parent, 0f, 0f, 0f, 0f);
        Stretch(box);
        RectTransform rect = box.GetComponent<RectTransform>();
        rect.offsetMin = new Vector2(spaceX, spaceY);
        rect.offsetMax = new Vector2(-spaceX, -spaceY);
        AddImage(box, null, color);
    }

    private static void AddTooltipHeader(StatTooltipUI tooltip, string text, string headerField, string totalField)
    {
        GameObject header = CreateObject(text + " Header", tooltip.transform, 28f, 0f, 352f, 41f);
        AddText(CreateObject("Text", header.transform, 0f, 0f, 240f, 30f), text, pixelFont, 24f, GoldColor, TextAlignmentOptions.Left);
        TMP_Text total = AddText(CreateObject("Total", header.transform, 240f, 0f, 112f, 30f), "0", pixelFont, 24f, GoldColor, TextAlignmentOptions.Right);
        AddImage(CreateObject("Line", header.transform, 0f, 37f, 352f, 4f), null, new Color32(74, 54, 114, 255));

        SetField(tooltip, headerField, header.GetComponent<RectTransform>());
        SetField(tooltip, totalField, total);
    }

    private static PlayerStatsUI CreatePlayerStats(Transform parent)
    {
        GameObject root = CreateObject("Player Stats", parent, -4f, 0f, 520f, 912f);
        Undo.RegisterCreatedObjectUndo(root, "Create inventory");
        AddBox(root, "BoxPanel");
        PlayerStatsUI statsUI = root.AddComponent<PlayerStatsUI>();
        Transform area = root.transform;

        AddText(CreateObject("Title", area, 44f, 36f, 432f, 48f), "Player Stats", titleFont, 40f, TextColor, TextAlignmentOptions.Left);

        AddStatHeader(area, "Melee", 122f);
        SetField(statsUI, "meleeDamageText", AddStatLine(area, "Melee Damage", "Damage", 179f));
        SetField(statsUI, "meleeSpeedText", AddStatLine(area, "Melee Attack Speed", "Attack Speed", 229f));

        AddStatHeader(area, "Ranged", 319f);
        SetField(statsUI, "rangedDamageText", AddStatLine(area, "Ranged Damage", "Damage", 376f));
        SetField(statsUI, "rangedSpeedText", AddStatLine(area, "Ranged Attack Speed", "Attack Speed", 426f));
        SetField(statsUI, "projectilesText", AddStatLine(area, "Projectiles", "Projectiles", 476f));

        AddStatHeader(area, "Player", 566f);
        SetField(statsUI, "maxHealthText", AddStatLine(area, "Max Health", "Max Health", 623f));
        SetField(statsUI, "moveSpeedText", AddStatLine(area, "Move Speed", "Move Speed", 673f));
        SetField(statsUI, "damageReductionText", AddStatLine(area, "Damage Reduction", "Damage Reduction", 723f));
        SetField(statsUI, "manaGainText", AddStatLine(area, "Mana Gain", "Mana Gain", 773f));

        root.SetActive(false); //zapne ho az InventoryUI
        return statsUI;
    }

    private static void AddStatHeader(Transform parent, string text, float y)
    {
        GameObject header = CreateObject(text + " Header", parent, 44f, y, 432f, 43f);
        AddText(CreateObject("Text", header.transform, 0f, 0f, 432f, 30f), text, pixelFont, 24f, GoldColor, TextAlignmentOptions.Left);
        AddImage(CreateObject("Line", header.transform, 0f, 39f, 432f, 4f), null, LineColor);
    }

    //vrati text s hodnotou
    private static TMP_Text AddStatLine(Transform parent, string name, string label, float y)
    {
        GameObject line = CreateObject(name, parent, 44f, y, 432f, 50f);
        AddText(CreateObject("Label", line.transform, 0f, 0f, 290f, 50f), label, textFont, 24f, TextColor, TextAlignmentOptions.Left);
        return AddText(CreateObject("Value", line.transform, 290f, 0f, 142f, 50f), "0", pixelFont, 30f, TextColor, TextAlignmentOptions.Right);
    }

    // ---------- Obrazky a fonty ----------

    private static bool SetupSprites()
    {
        AssetDatabase.Refresh();
        string[] names = { "Background", "BoxSlot", "BoxSelected", "BoxPanel", "BoxButton", "TypeAll", "TypeMelee", "TypeRanged", "TypeArmor", "TypeArtifact" };

        foreach (string name in names)
        {
            TextureImporter importer = AssetImporter.GetAtPath(SpriteFolder + name + ".png") as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Chybi obrazek: " + SpriteFolder + name + ".png");
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (name.StartsWith("Box")) settings.spriteBorder = Vector4.one;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }
        return true;
    }

    private static Sprite GetSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + name + ".png");
    }

    private static TMP_FontAsset GetFont(string name)
    {
        string path = FontFolder + name + " SDF.asset";
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fontAsset != null) return fontAsset;

        Font font = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + name + ".ttf");
        if (font == null)
        {
            Debug.LogError("Chybi font: " + FontFolder + name + ".ttf");
            return null;
        }

        fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        fontAsset.name = name + " SDF";
        AssetDatabase.CreateAsset(fontAsset, path);

        //material a textura musi byt ulozene uvnitr fontu
        fontAsset.material.name = name + " Material";
        fontAsset.atlasTexture.name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        AssetDatabase.SaveAssets();
        return fontAsset;
    }

    private static RenderTexture GetRenderTexture()
    {
        RenderTexture texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(TexturePath);
        if (texture != null) return texture;

        texture = new RenderTexture(1120, 1000, 24, RenderTextureFormat.ARGB32);
        texture.antiAliasing = 4;
        AssetDatabase.CreateAsset(texture, TexturePath);
        return texture;
    }

    // ---------- Prefaby ----------

    //hotovy prefab se neprepisuje, aby zustaly rucni upravy
    private static ItemSlotUI GetSlotPrefab()
    {
        ItemSlotUI prefab = AssetDatabase.LoadAssetAtPath<ItemSlotUI>(SlotPath);
        if (prefab != null) return prefab;
        return CreateSlotPrefab();
    }

    private static StatRowUI GetRowPrefab()
    {
        StatRowUI prefab = AssetDatabase.LoadAssetAtPath<StatRowUI>(RowPath);
        if (prefab != null) return prefab;
        return CreateRowPrefab();
    }

    private static ItemSlotUI CreateSlotPrefab()
    {
        GameObject root = CreateObject("ItemSlot", null, 0f, 0f, 152f, 152f);
        Image box = AddBox(root, "BoxSlot");
        box.raycastTarget = true;
        Button button = AddButton(root, box);

        GameObject selected = CreateObject("Selected", root.transform, 0f, 0f, 152f, 152f);
        AddBox(selected, "BoxSelected");
        selected.SetActive(false);

        Image itemIcon = AddImage(CreateObject("Item Icon", root.transform, 18f, 18f, 104f, 104f), null, Color.white);
        itemIcon.preserveAspect = true;
        itemIcon.enabled = false;

        Image typeIcon = AddImage(CreateObject("Type Icon", root.transform, 102f, 102f, 40f, 40f), GetSprite("TypeMelee"), Color.white);
        TMP_Text level = AddText(CreateObject("Level", root.transform, 12f, 6f, 60f, 32f), "1", pixelFont, 24f, GoldColor, TextAlignmentOptions.TopLeft);

        ItemSlotUI slot = root.AddComponent<ItemSlotUI>();
        SetField(slot, "button", button);
        SetField(slot, "itemIcon", itemIcon);
        SetField(slot, "typeIcon", typeIcon);
        SetField(slot, "levelText", level);
        SetField(slot, "selectedFrame", selected);

        return SavePrefab(root, SlotPath).GetComponent<ItemSlotUI>();
    }

    private static StatRowUI CreateRowPrefab()
    {
        GameObject root = CreateObject("StatRow", null, 0f, 0f, 512f, 44f);
        TMP_Text label = AddText(CreateObject("Label", root.transform, 0f, 0f, 290f, 44f), "Damage", textFont, 24f, TextColor, TextAlignmentOptions.Left);
        TMP_Text difference = AddText(CreateObject("Difference", root.transform, 290f, 0f, 106f, 44f), "+5", pixelFont, 24f, TextColor, TextAlignmentOptions.Right);
        TMP_Text value = AddText(CreateObject("Value", root.transform, 402f, 0f, 110f, 44f), "25", pixelFont, 30f, TextColor, TextAlignmentOptions.Right);

        StatRowUI row = root.AddComponent<StatRowUI>();
        SetField(row, "labelText", label);
        SetField(row, "differenceText", difference);
        SetField(row, "valueText", value);

        return SavePrefab(root, RowPath).GetComponent<StatRowUI>();
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ---------- Player a kamera ----------

    private static PlayerInventory SetupPlayer(PlayerEquipment equipment)
    {
        PlayerInventory inventory = equipment.GetComponent<PlayerInventory>();
        if (inventory != null) return inventory;

        inventory = Undo.AddComponent<PlayerInventory>(equipment.gameObject);
        SetField(inventory, "equipment", equipment);
        return inventory;
    }

    private static Camera GetCamera(Transform player, RenderTexture texture)
    {
        Transform oldCamera = player.Find(CameraName);
        if (oldCamera != null && oldCamera.GetComponent<Camera>() != null) return oldCamera.GetComponent<Camera>();
        return CreateCamera(player, texture);
    }

    //kamera pred hracem, vidi jen layer Player
    private static Camera CreateCamera(Transform player, RenderTexture texture)
    {
        GameObject cameraObject = new GameObject(CameraName);
        Undo.RegisterCreatedObjectUndo(cameraObject, "Create inventory");
        cameraObject.transform.SetParent(player, false);

        Vector3 center = new Vector3(0f, 1f, 0f);
        cameraObject.transform.localPosition = center + new Vector3(1.6f, 1.2f, 4f);
        cameraObject.transform.localRotation = Quaternion.LookRotation(center - cameraObject.transform.localPosition);

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 1.4f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 10f;
        camera.cullingMask = LayerMask.GetMask("Player");
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(22, 15, 39, 0);
        camera.allowHDR = false;
        camera.targetTexture = texture;
        camera.enabled = false;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        return camera;
    }

    // ---------- Canvas ----------

    private static InventoryUI CreateCanvas(PlayerInventory inventory, Camera camera, RenderTexture texture, ItemSlotUI slotPrefab, StatRowUI rowPrefab)
    {
        GameObject canvasObject = new GameObject(CanvasName, typeof(RectTransform));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create inventory");

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasObject.AddComponent<GraphicRaycaster>();

        //pozadi pres celou obrazovku
        GameObject panel = CreateObject("Panel", canvasObject.transform, 0f, 0f, 0f, 0f);
        Stretch(panel);
        Image background = AddImage(panel, GetSprite("Background"), Color.white);
        background.raycastTarget = true;

        GameObject content = CreateObject("Content", panel.transform, 0f, 0f, 1920f, 1080f);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0.5f, 0.5f);
        contentRect.anchorMax = new Vector2(0.5f, 0.5f);
        contentRect.pivot = new Vector2(0.5f, 0.5f);
        contentRect.anchoredPosition = Vector2.zero;
        Transform parent = content.transform;

        InventoryUI ui = canvasObject.AddComponent<InventoryUI>();
        SetField(ui, "inventory", inventory);
        SetField(ui, "panel", panel);
        SetField(ui, "playerCamera", camera);

        CreateEquipment(ui, parent, texture, slotPrefab);
        CreateFilters(ui, parent);
        CreateItemList(ui, parent, slotPrefab);
        SetField(ui, "detail", CreateDetail(parent, inventory, rowPrefab));

        List<Object> sprites = new List<Object>();
        foreach (string name in TypeNames)
        {
            sprites.Add(GetSprite(name));
        }
        SetArray(ui, "typeSprites", sprites.ToArray());
        return ui;
    }

    private static void CreateEquipment(InventoryUI ui, Transform parent, RenderTexture texture, ItemSlotUI slotPrefab)
    {
        SetField(ui, "meleeSlot", CreateSlot(parent, slotPrefab, "Melee", 92f, 84f));
        SetField(ui, "armorSlot", CreateSlot(parent, slotPrefab, "Armor", 300f, 84f));
        SetField(ui, "rangedSlot", CreateSlot(parent, slotPrefab, "Ranged", 508f, 84f));

        RawImage view = CreateObject("Player View", parent, 96f, 288f, 560f, 500f).AddComponent<RawImage>();
        view.texture = texture;
        view.raycastTarget = false;

        Object[] artifacts = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            artifacts[i] = CreateSlot(parent, slotPrefab, "Artifact " + (i + 1), 92f + i * 208f, 802f);
        }
        SetArray(ui, "artifactSlots", artifacts);
    }

    private static ItemSlotUI CreateSlot(Transform parent, ItemSlotUI prefab, string label, float x, float y)
    {
        ItemSlotUI slot = (ItemSlotUI)PrefabUtility.InstantiatePrefab(prefab, parent);
        slot.name = label + " Slot";
        SetRect(slot.GetComponent<RectTransform>(), x, y, 152f, 152f);
        AddText(CreateObject(label + " Label", parent, x - 20f, y + 160f, 192f, 30f), label, textFont, 20f, MutedColor, TextAlignmentOptions.Center);
        return slot;
    }

    private static void CreateFilters(InventoryUI ui, Transform parent)
    {
        string[] sprites = { "TypeAll", "TypeMelee", "TypeRanged", "TypeArmor", "TypeArtifact" };
        Object[] buttons = new Object[sprites.Length];

        for (int i = 0; i < sprites.Length; i++)
        {
            GameObject tab = CreateObject("Filter " + sprites[i].Replace("Type", ""), parent, 748f + i * 72f, 84f, 68f, 76f);
            Image hitArea = AddImage(tab, null, Color.clear);
            hitArea.raycastTarget = true;
            buttons[i] = AddButton(tab, hitArea);

            AddImage(CreateObject("Line", tab.transform, 0f, 72f, 68f, 4f), null, LineColor);
            AddImage(CreateObject("Icon", tab.transform, 14f, 16f, 40f, 40f), GetSprite(sprites[i]), new Color32(148, 132, 179, 255));

            //zobrazi se jen u vybraneho filtru
            GameObject selected = CreateObject("Selected", tab.transform, 0f, 0f, 68f, 76f);
            AddImage(selected, null, new Color32(67, 41, 111, 255));
            AddImage(CreateObject("Line", selected.transform, 0f, 72f, 68f, 4f), null, new Color32(255, 122, 217, 255));
            AddImage(CreateObject("Icon", selected.transform, 14f, 16f, 40f, 40f), GetSprite(sprites[i]), Color.white);
            selected.SetActive(i == 0);
        }
        SetArray(ui, "filterButtons", buttons);

        TMP_Text count = AddText(CreateObject("Count", parent, 1108f, 84f, 124f, 76f), "0 / 100", pixelFont, 22f, MutedColor, TextAlignmentOptions.Right);
        SetField(ui, "countText", count);
    }

    private static void CreateItemList(InventoryUI ui, Transform parent, ItemSlotUI slotPrefab)
    {
        GameObject list = CreateObject("Item List", parent, 744f, 184f, 512f, 812f);

        //viewport schova sloty, ktere se nevejdou
        GameObject viewport = CreateObject("Viewport", list.transform, 0f, 0f, 488f, 812f);
        AddImage(viewport, null, Color.clear).raycastTarget = true;
        viewport.AddComponent<RectMask2D>();

        GameObject slots = CreateObject("Slots", viewport.transform, 0f, 0f, 488f, 812f);
        GridLayoutGroup grid = slots.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(152f, 152f);
        grid.spacing = new Vector2(16f, 16f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        ContentSizeFitter fitter = slots.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject bar = CreateObject("Scrollbar", list.transform, 500f, 0f, 12f, 812f);
        AddImage(bar, null, new Color32(31, 21, 56, 255)).raycastTarget = true;
        GameObject handle = CreateObject("Handle", bar.transform, 0f, 0f, 0f, 0f);
        Stretch(handle);
        Image handleImage = AddImage(handle, null, new Color32(106, 81, 153, 255));
        handleImage.raycastTarget = true;

        Scrollbar scrollbar = bar.AddComponent<Scrollbar>();
        scrollbar.targetGraphic = handleImage;
        scrollbar.handleRect = handle.GetComponent<RectTransform>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = NoNavigation();

        ScrollRect scroll = list.AddComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = slots.GetComponent<RectTransform>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 60f;
        scroll.verticalScrollbar = scrollbar;

        SetField(ui, "slotContainer", slots.transform);
        SetField(ui, "slotPrefab", slotPrefab);
    }

    private static ItemDetailUI CreateDetail(Transform parent, PlayerInventory inventory, StatRowUI rowPrefab)
    {
        GameObject root = CreateObject("Item Detail", parent, 1312f, 84f, 512f, 912f);
        GameObject content = CreateObject("Detail Content", root.transform, 0f, 0f, 512f, 912f);
        Transform area = content.transform;

        GameObject box = CreateObject("Item Box", area, -4f, 0f, 520f, 328f);
        AddBox(box, "BoxPanel");
        Image icon = AddImage(CreateObject("Item Icon", box.transform, 132f, 36f, 256f, 256f), null, Color.white);
        icon.preserveAspect = true;
        icon.enabled = false;

        TMP_Text nameText = AddText(CreateObject("Name", area, 0f, 356f, 512f, 56f), "Item", titleFont, 44f, TextColor, TextAlignmentOptions.Left);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 24f;
        nameText.fontSizeMax = 44f;
        TMP_Text level = AddText(CreateObject("Level", area, 0f, 420f, 512f, 36f), "Level 1", textFont, 24f, GoldColor, TextAlignmentOptions.Left);

        GameObject stats = CreateObject("Stats", area, 0f, 480f, 512f, 320f);
        VerticalLayoutGroup layout = stats.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        TMP_Text info = AddText(CreateObject("Info", area, 0f, 786f, 512f, 30f), "", textFont, 20f, MutedColor, TextAlignmentOptions.Left);

        GameObject buttonObject = CreateObject("Action Button", area, -4f, 824f, 520f, 88f);
        Image buttonImage = AddBox(buttonObject, "BoxButton");
        buttonImage.raycastTarget = true;
        Button button = AddButton(buttonObject, buttonImage);
        TMP_Text action = AddText(CreateObject("Text", buttonObject.transform, 0f, 0f, 520f, 88f), "Equip", titleFont, 32f, new Color32(28, 10, 34, 255), TextAlignmentOptions.Center);

        ItemDetailUI detail = root.AddComponent<ItemDetailUI>();
        SetField(detail, "inventory", inventory);
        SetField(detail, "content", content);
        SetField(detail, "itemIcon", icon);
        SetField(detail, "nameText", nameText);
        SetField(detail, "levelText", level);
        SetField(detail, "infoText", info);
        SetField(detail, "statContainer", stats.transform);
        SetField(detail, "statRowPrefab", rowPrefab);
        SetField(detail, "actionButton", button);
        SetField(detail, "actionText", action);
        return detail;
    }

    // ---------- Pomocne funkce ----------

    //x a y se pocitaji od leveho horniho rohu
    private static GameObject CreateObject(string name, Transform parent, float x, float y, float width, float height)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        if (parent != null) gameObject.transform.SetParent(parent, false);
        SetRect(gameObject.GetComponent<RectTransform>(), x, y, width, height);
        return gameObject;
    }

    private static void SetRect(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(GameObject gameObject)
    {
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Image AddImage(GameObject gameObject, Sprite sprite, Color color)
    {
        Image image = gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image AddBox(GameObject gameObject, string spriteName)
    {
        Image image = AddImage(gameObject, GetSprite(spriteName), Color.white);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 0.25f; //1 pixel obrazku = 4 pixely na obrazovce
        return image;
    }

    private static Button AddButton(GameObject gameObject, Image image)
    {
        Button button = gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = NoNavigation();

        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
        button.colors = colors;
        return button;
    }

    private static Navigation NoNavigation()
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.None;
        return navigation;
    }

    private static TMP_Text AddText(GameObject gameObject, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI label = gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    //nastavi private field, jako kdyz ho pretahnes v Inspectoru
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

    private static void SetArray(Object target, string fieldName, Object[] values)
    {
        SerializedObject data = new SerializedObject(target);
        SerializedProperty property = data.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError(target.GetType().Name + " nema field " + fieldName);
            return;
        }
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
