using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

//da hraci postavu a animace ve scene DungeonMap, nebo doplni co chybi
//spousti se v menu: Tools -> Player -> Nastavit postavu
//bezi jen v editoru, do hry se nedostane
public static class PlayerSetup
{
    private const string CharacterPath = "Assets/URP GanzSe Free Modular Character Pack/Prefabs/Modular Character/GanzSe Free Modular Character Update 1_1.prefab";
    private const string AnimationFolder = "Assets/Animations/";
    private const string ControllerPath = "Assets/Animations/Player.controller";
    private const string MaskPath = "Assets/Animations/UpperBody.mask";

    [MenuItem("Tools/Player/Nastavit postavu")]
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

        AddCharacter(equipment);
        AddAnimations(equipment.gameObject);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Postava je nastavena. Uloz scenu (Ctrl+S).");
    }

    //da na Playera postavu misto kapsle
    private static void AddCharacter(PlayerEquipment equipment)
    {
        GameObject player = equipment.gameObject;
        Transform character = player.transform.Find("Character");
        bool isNew = character == null;
        if (isNew)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            if (prefab == null)
            {
                Debug.LogError("Chybi prefab postavy: " + CharacterPath);
                return;
            }

            GameObject characterObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player.transform);
            Undo.RegisterCreatedObjectUndo(characterObject, "Setup player");
            characterObject.name = "Character";
            character = characterObject.transform;
            character.localPosition = Vector3.zero;
            character.localRotation = Quaternion.identity;

            //stejny layer jako Player, jinak ji kamera v inventari nevidi
            foreach (Transform part in character.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = player.layer;

                //dokud nejsou animace, ruce jsou dole a ne do stran
                if (part.name == "upperarm_l") part.Rotate(character.forward, 70f, Space.World);
                if (part.name == "upperarm_r") part.Rotate(character.forward, -70f, Space.World);
            }

            //hrace hybe PlayerController, ne animace
            Animator animator = characterObject.GetComponent<Animator>();
            if (animator != null) animator.applyRootMotion = false;

            //stara kapsle zustane, jen se vypne
            Transform oldModel = player.transform.Find("Model");
            if (oldModel != null)
            {
                Undo.RecordObject(oldModel.gameObject, "Setup player");
                oldModel.gameObject.SetActive(false);
            }
            Debug.Log("Pridana postava hrace.");
        }

        PlayerArmorVisual visual = player.GetComponent<PlayerArmorVisual>();
        if (visual == null) visual = Undo.AddComponent<PlayerArmorVisual>(player);
        SetField(visual, "equipment", equipment);
        SetField(visual, "armorParts", character.Find("ARMOR PARTS"));
        SetField(visual, "faceParts", character.Find("FACE DETAILS PARTS"));
        if (isNew) visual.UpdateVisual();
    }

    //nastavi animace z Mixama a da je postave
    private static void AddAnimations(GameObject player)
    {
        Transform character = player.transform.Find("Character");
        if (character == null || character.GetComponent<Animator>() == null)
        {
            Debug.LogError("Animace nepridany, na Playerovi chybi Character s Animatorem.");
            return;
        }

        AssetDatabase.Refresh();
        AnimationClip idle = GetClip("Idle", true, 0, 0, true); //v animaci stoji bokem, srovna se dopredu
        AnimationClip run = GetClip("Run Forward", true);
        AnimationClip dodge = GetClip("Stand To Roll", false, 24, 52); //jen samotny kotoul
        AnimationClip melee = GetClip("Standing Melee Attack", false, 23, 40); //jen samotny svih
        AnimationClip ranged = GetClip("standing aim recoil", false);
        if (idle == null || run == null || dodge == null || melee == null || ranged == null) return;

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = CreateController(idle, run, dodge, melee, ranged);

        Animator animator = character.GetComponent<Animator>();
        Undo.RecordObject(animator, "Setup player");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime; //v inventari hra stoji, postava se ma hybat
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

        PlayerAnimator playerAnimator = player.GetComponent<PlayerAnimator>();
        if (playerAnimator == null) playerAnimator = Undo.AddComponent<PlayerAnimator>(player);
        SetField(playerAnimator, "animator", animator);
        SetField(playerAnimator, "characterController", player.GetComponent<CharacterController>());
        SetField(playerAnimator, "playerController", player.GetComponent<PlayerController>());
        SetField(playerAnimator, "combat", player.GetComponent<PlayerCombat>());
        SetField(playerAnimator, "stats", player.GetComponent<PlayerStats>());
        SetField(playerAnimator, "dodgeClip", dodge);
        SetField(playerAnimator, "meleeClip", melee);
        SetField(playerAnimator, "rangedClip", ranged);
    }

    //lastFrame 0 = cela animace
    private static AnimationClip GetClip(string fileName, bool loop, int firstFrame = 0, int lastFrame = 0, bool faceForward = false)
    {
        string path = AnimationFolder + fileName + ".fbx";
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("Chybi animace: " + path);
            return null;
        }

        bool isNew = importer.animationType != ModelImporterAnimationType.Human;
        if (isNew)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }

        ModelImporterClipAnimation[] source = importer.defaultClipAnimations;
        if (source.Length == 0)
        {
            Debug.LogError("V souboru neni animace: " + path);
            return null;
        }

        //vystrizene animace se nastavi jen poprve, aby zustala rucni uprava
        bool isWhole = lastFrame == 0;
        ModelImporterClipAnimation[] current = importer.clipAnimations;
        bool isLengthWrong = isWhole && current.Length > 0 && !Mathf.Approximately(current[0].lastFrame, source[0].lastFrame);
        bool isRotationWrong = current.Length > 0 && current[0].keepOriginalOrientation == faceForward;
        if (isNew || current.Length == 0 || isLengthWrong || isRotationWrong)
        {
            ModelImporterClipAnimation clip = source[0];
            clip.name = fileName;
            clip.loopTime = loop;
            if (!isWhole)
            {
                clip.firstFrame = firstFrame;
                clip.lastFrame = lastFrame;
            }

            //otoceni a vyska zustanou v animaci, posun do stran ne
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = !faceForward;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = false;

            importer.clipAnimations = new ModelImporterClipAnimation[] { clip };
            importer.SaveAndReimport();
        }

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip animation = asset as AnimationClip;
            if (animation != null && !animation.name.StartsWith("__preview__")) return animation;
        }
        Debug.LogError("Animace se nenacetla: " + path);
        return null;
    }

    private static AnimatorController CreateController(AnimationClip idle, AnimationClip run, AnimationClip dodge, AnimationClip melee, AnimationClip ranged)
    {
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("RunSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("DodgeSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);

        //cele telo: stani, beh, uhyb
        AnimatorStateMachine body = controller.layers[0].stateMachine;
        AnimatorState idleState = AddState(body, "Idle", idle, null);
        AnimatorState runState = AddState(body, "Run", run, "RunSpeed");
        AddState(body, "Dodge", dodge, "DodgeSpeed");
        body.defaultState = idleState;
        AddMoveTransition(idleState, runState, AnimatorConditionMode.If);
        AddMoveTransition(runState, idleState, AnimatorConditionMode.IfNot);

        //utoky hybou jen horni pulkou tela
        controller.AddLayer("Attack");
        AnimatorControllerLayer[] layers = controller.layers;
        layers[1].defaultWeight = 1f;
        layers[1].avatarMask = GetUpperBodyMask();
        controller.layers = layers;

        AnimatorStateMachine attack = controller.layers[1].stateMachine;
        AnimatorState empty = AddState(attack, "Empty", null, null);
        attack.defaultState = empty;
        AddEndTransition(AddState(attack, "Melee", melee, "AttackSpeed"), empty);
        AddEndTransition(AddState(attack, "Ranged", ranged, "AttackSpeed"), empty);

        EditorUtility.SetDirty(controller);
        Debug.Log("Vytvoren Animator Controller: " + ControllerPath);
        return controller;
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip, string speedParameter)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = clip;
        if (speedParameter != null)
        {
            state.speedParameterActive = true;
            state.speedParameter = speedParameter;
        }
        return state;
    }

    private static void AddMoveTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0.15f;
        transition.AddCondition(mode, 0f, "IsMoving");
    }

    private static void AddEndTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = 0.8f;
        transition.hasFixedDuration = true;
        transition.duration = 0.15f;
    }

    private static AvatarMask GetUpperBodyMask()
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if (mask != null) return mask;

        mask = new AvatarMask();
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
        {
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        }
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        AssetDatabase.CreateAsset(mask, MaskPath);
        return mask;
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
