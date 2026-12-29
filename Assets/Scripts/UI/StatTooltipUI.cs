using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

//okenko se zdroji jednoho statu
public class StatTooltipUI : MonoBehaviour
{
    [SerializeField] private RectTransform flatHeader;
    [SerializeField] private TMP_Text flatTotalText;
    [SerializeField] private RectTransform percentHeader;
    [SerializeField] private TMP_Text percentTotalText;
    [SerializeField] private StatRowUI rowTemplate;

    [Header("Rozmery")]
    [SerializeField] private float padding = 24f;
    [SerializeField] private float headerHeight = 41f;
    [SerializeField] private float rowHeight = 40f;
    [SerializeField] private float blockSpace = 20f;

    private List<StatRowUI> rows = new List<StatRowUI>();
    private int usedRows;
    private float currentY; //kam prijde dalsi radek

    public void Show(List<PlayerStats.StatSource> flat, List<PlayerStats.StatSource> percent, string flatFormat, RectTransform statRow)
    {
        if (flat.Count == 0 && percent.Count == 0)
        {
            Hide();
            return;
        }

        usedRows = 0;
        currentY = padding;
        ShowBlock(flat, flatHeader, flatTotalText, flatFormat);
        if (flat.Count > 0 && percent.Count > 0) currentY += blockSpace;
        ShowBlock(percent, percentHeader, percentTotalText, "0%");

        //schova radky, ktere zbyly z minula
        for (int i = usedRows; i < rows.Count; i++)
        {
            rows[i].gameObject.SetActive(false);
        }

        SetPosition(statRow, currentY + padding);
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    //nadpis se souctem a pod nim zdroje od nejvetsiho
    private void ShowBlock(List<PlayerStats.StatSource> sources, RectTransform header, TMP_Text totalText, string format)
    {
        header.gameObject.SetActive(sources.Count > 0);
        if (sources.Count == 0) return;

        sources.Sort((a, b) => b.value.CompareTo(a.value));

        MoveDown(header, headerHeight);

        float total = 0f;
        foreach (PlayerStats.StatSource source in sources)
        {
            total += source.value;

            string valueText = Format(source.value, format);
            if (source.value > 0f) valueText = "+" + valueText;

            StatRowUI row = GetRow();
            row.Setup(source.name, "", valueText, source.value > 0f);
            MoveDown(row.GetComponent<RectTransform>(), rowHeight);
        }
        totalText.text = Format(total, format);
    }

    private StatRowUI GetRow()
    {
        if (usedRows == rows.Count) rows.Add(Instantiate(rowTemplate, transform));

        StatRowUI row = rows[usedRows];
        row.gameObject.SetActive(true);
        usedRows++;
        return row;
    }

    private void MoveDown(RectTransform rect, float height)
    {
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -currentY);
        currentY += height;
    }

    //v horni pulce panelu jde okenko od radku dolu, v dolni pulce nahoru
    private void SetPosition(RectTransform statRow, float height)
    {
        RectTransform rect = GetComponent<RectTransform>();
        RectTransform panel = transform.parent.GetComponent<RectTransform>();

        float y = statRow.anchoredPosition.y;
        if (-y > panel.rect.height / 2f) y += height - statRow.rect.height;

        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
    }

    private string Format(float value, string format)
    {
        return value.ToString(format, CultureInfo.InvariantCulture);
    }
}
