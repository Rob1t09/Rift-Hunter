using UnityEngine;

//pousti animace postavy podle toho, co hrac dela
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private PlayerStats stats;

    [Header("Animace (kvuli delce)")]
    [SerializeField] private AnimationClip dodgeClip;
    [SerializeField] private AnimationClip meleeClip;
    [SerializeField] private AnimationClip rangedClip;

    [Header("Beh")]
    [SerializeField] private float runAnimationSpeed = 3.5f; //pri teto rychlosti hrace bezi animace normalne
    [SerializeField] private float maxRunMultiplier = 2f;

    [Header("Natoceni zad pri utoku (stupne)")]
    [SerializeField] private float meleeAngle = -40f;
    [SerializeField] private float rangedAngle = 90f;

    private const int AttackLayer = 1;
    private const float MinSpeed = 0.5f;
    private const float StopDelay = 0.05f;
    private const float AttackStopDelay = 0.2f; //aby kratky attack lock neprerusil beh

    private bool isMoving;
    private float standTime;
    private bool wasDodging;
    private Transform leftLeg;
    private Transform rightLeg;
    private Transform[] backBones;

    private void Awake()
    {
        leftLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        rightLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        backBones = new Transform[]
        {
            animator.GetBoneTransform(HumanBodyBones.Spine),
            animator.GetBoneTransform(HumanBodyBones.Chest),
            animator.GetBoneTransform(HumanBodyBones.UpperChest)
        };
    }

    private void OnEnable()
    {
        combat.OnMeleeAttack += PlayMelee;
        combat.OnRangedAttack += PlayRanged;
    }

    private void OnDisable()
    {
        combat.OnMeleeAttack -= PlayMelee;
        combat.OnRangedAttack -= PlayRanged;
    }

    private void Update()
    {
        UpdateRun();
        UpdateDodge();
    }

    private void UpdateRun()
    {
        float speed = 0f;
        if (Time.timeScale > 0f) //v inventari hra stoji
        {
            Vector3 velocity = characterController.velocity;
            velocity.y = 0f;
            speed = velocity.magnitude;
        }

        if (speed > MinSpeed)
        {
            isMoving = true;
            standTime = 0f;
            animator.SetFloat("RunSpeed", Mathf.Clamp(speed / runAnimationSpeed, 0.5f, maxRunMultiplier));
        }
        else
        {
            float delay = StopDelay;
            if (combat.IsAttackLocked) delay = AttackStopDelay;

            standTime += Time.unscaledDeltaTime;
            if (standTime > delay) isMoving = false;
        }
        animator.SetBool("IsMoving", isMoving);
    }

    private void UpdateDodge()
    {
        bool isDodging = playerController.IsDodging;

        if (isDodging && !wasDodging)
        {
            animator.SetFloat("DodgeSpeed", GetSpeed(dodgeClip, playerController.dodgeDuration));
            animator.CrossFadeInFixedTime("Dodge", 0.05f, 0, 0f);
            animator.CrossFadeInFixedTime("Empty", 0.05f, AttackLayer, 0f); //uhyb prerusi utok
        }
        if (!isDodging && wasDodging)
        {
            if (isMoving) animator.CrossFadeInFixedTime("Run", 0.1f, 0, 0f);
            else animator.CrossFadeInFixedTime("Idle", 0.1f, 0, 0f);
        }

        wasDodging = isDodging;
    }

    private void PlayMelee()
    {
        PlayAttack("Melee", meleeClip, stats.MeleeCooldown);
    }

    private void PlayRanged()
    {
        PlayAttack("Ranged", rangedClip, stats.RangedCooldown);
    }

    private void PlayAttack(string stateName, AnimationClip clip, float cooldown)
    {
        animator.SetFloat("AttackSpeed", Mathf.Max(1f, GetSpeed(clip, cooldown)));
        animator.CrossFadeInFixedTime(stateName, 0.05f, AttackLayer, 0f);
    }

    //jak rychle pustit animaci, aby se vesla do daneho casu
    private float GetSpeed(AnimationClip clip, float time)
    {
        if (clip == null || time <= 0f) return 1f;
        return clip.length / time;
    }

    //pri utoku se hybe jen horni pulka tela, zada ji natoci dopredu
    private void LateUpdate()
    {
        float meleeWeight = GetWeight("Melee");
        float rangedWeight = GetWeight("Ranged");
        if (meleeWeight <= 0f && rangedWeight <= 0f) return;

        Vector3 hipsForward = Vector3.Cross(rightLeg.position - leftLeg.position, Vector3.up);
        float hipsAngle = Vector3.SignedAngle(transform.forward, hipsForward, Vector3.up);

        float turn = Mathf.DeltaAngle(hipsAngle, meleeAngle) * meleeWeight;
        turn += Mathf.DeltaAngle(hipsAngle, rangedAngle) * rangedWeight;

        foreach (Transform bone in backBones)
        {
            if (bone != null) bone.Rotate(Vector3.up, turn / backBones.Length, Space.World);
        }
    }

    //0 = utok nehraje, 1 = hraje naplno
    private float GetWeight(string stateName)
    {
        float current = 0f;
        if (animator.GetCurrentAnimatorStateInfo(AttackLayer).IsName(stateName)) current = 1f;
        if (!animator.IsInTransition(AttackLayer)) return current;

        float next = 0f;
        if (animator.GetNextAnimatorStateInfo(AttackLayer).IsName(stateName)) next = 1f;
        return Mathf.Lerp(current, next, animator.GetAnimatorTransitionInfo(AttackLayer).normalizedTime);
    }
}
