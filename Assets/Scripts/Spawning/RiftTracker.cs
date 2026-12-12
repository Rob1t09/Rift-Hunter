using UnityEngine;
using System;

public class RiftTracker : MonoBehaviour
{
    private int totalRifts = 0;
    private int closedRifts = 0;

    public static event Action<int, int> OnProgressChanged;
    public static event Action OnAllRiftsClosed;

    public int TotalRifts => totalRifts;
    public int ClosedRifts => closedRifts;

    private void OnEnable()
    {
        Rift.OnClose += HandleRiftClosed;
    }

    private void OnDisable()
    {
        Rift.OnClose -= HandleRiftClosed;
    }

    public void SetTotal(int total)
    {
        totalRifts = total;
        closedRifts = 0;
        OnProgressChanged?.Invoke(closedRifts, totalRifts);
    }

    private void HandleRiftClosed()
    {
        closedRifts++;
        OnProgressChanged?.Invoke(closedRifts, totalRifts);
        if (closedRifts >= totalRifts)
        {
            OnAllRiftsClosed?.Invoke();
        }
        Debug.Log(closedRifts + "/" + totalRifts);
    }
}
