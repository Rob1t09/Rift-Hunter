using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//radek v Player Stats, po najeti mysi ukaze zdroje statu
public class StatHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private PlayerStatsUI statsUI;
    [SerializeField] private PlayerStatLine line;
    [SerializeField] private Image highlight;
    [SerializeField] private Color highlightColor = new Color(0.20f, 0.15f, 0.33f);

    private void OnDisable()
    {
        highlight.color = Color.clear;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        highlight.color = highlightColor;
        statsUI.ShowSources(line, GetComponent<RectTransform>());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        highlight.color = Color.clear;
        statsUI.HideSources();
    }
}
