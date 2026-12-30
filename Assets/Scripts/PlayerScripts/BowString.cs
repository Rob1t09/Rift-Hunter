using UnityEngine;

//nakresli tetivu luku a pri vystrelu ji natahne k prave ruce
[DefaultExecutionOrder(100)] //az po natoceni zad v PlayerAnimator
[RequireComponent(typeof(LineRenderer))]
public class BowString : MonoBehaviour
{
    [SerializeField] private Transform pullHand;

    [Header("Konce luku podle modelu 1-3")]
    [SerializeField] private Vector3[] topPoints =
    {
        new Vector3(-0.257f, 0f, 1.064f),
        new Vector3(-0.406f, 0f, 1.282f),
        new Vector3(-0.279f, 0f, 1.163f)
    };
    [SerializeField] private Vector3[] bottomPoints =
    {
        new Vector3(-0.257f, 0f, -1.064f),
        new Vector3(-0.406f, 0f, -1.282f),
        new Vector3(-0.373f, 0f, -1.016f)
    };

    [Header("Natazeni (sekundy)")]
    [SerializeField] private float pullTime = 0.06f;
    [SerializeField] private float holdTime = 0.06f;
    [SerializeField] private float releaseTime = 0.05f;

    private LineRenderer line;
    private int bowIndex;
    private float timer = 100f; //dlouho po vystrelu

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 3;
    }

    public void SetBow(int bowModel)
    {
        bowIndex = bowModel - 1;
    }

    public void Pull()
    {
        timer = 0f;
    }

    private void LateUpdate()
    {
        timer += Time.deltaTime;

        Vector3 top = topPoints[bowIndex];
        Vector3 bottom = bottomPoints[bowIndex];
        Vector3 middle = (top + bottom) / 2f;

        Vector3 hand = transform.InverseTransformPoint(pullHand.position);
        hand.x = Mathf.Min(hand.x, middle.x); //tetiva se natahuje jen dozadu
        middle = Vector3.Lerp(middle, hand, GetPull());

        line.SetPosition(0, top);
        line.SetPosition(1, middle);
        line.SetPosition(2, bottom);
    }

    //0 = rovna tetiva, 1 = natazena az k ruce
    private float GetPull()
    {
        if (timer < pullTime) return timer / pullTime;
        if (timer < pullTime + holdTime) return 1f;
        return Mathf.Clamp01(1f - (timer - pullTime - holdTime) / releaseTime);
    }
}
