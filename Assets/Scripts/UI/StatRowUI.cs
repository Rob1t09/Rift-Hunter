using TMPro;
using UnityEngine;

public class StatRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private TMP_Text differenceText;
    [SerializeField] private TMP_Text valueText;

    [SerializeField] private Color betterColor = new Color(0.56f, 0.88f, 0.48f);
    [SerializeField] private Color worseColor = new Color(1f, 0.58f, 0.52f);

    public void Setup(string label, string value, string difference, bool isBetter)
    {
        labelText.text = label;
        valueText.text = value;
        differenceText.text = difference;

        if (isBetter)
        {
            differenceText.color = betterColor;
        }
        else
        {
            differenceText.color = worseColor;
        }
    }
}
