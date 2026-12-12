using TMPro;
using UnityEngine;

public class UIRiftCounter : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI counterText;
    [SerializeField] private RiftTracker tracker;

    private void OnEnable()
    {
        RiftTracker.OnProgressChanged += UpdateCounter;
    }

    private void OnDisable()
    {
        RiftTracker.OnProgressChanged -= UpdateCounter;
    }

    private void UpdateCounter(int closed, int total)
    {
        counterText.text = $"Rifty: {closed}/{total}";
    }

    private void Start()
    {
        UpdateCounter(tracker.ClosedRifts, tracker.TotalRifts);
    }

}
