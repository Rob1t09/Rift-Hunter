using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIMana : MonoBehaviour
{
    [SerializeField] private ManaSystem mana;
    [SerializeField] private Image manaBar;
    [SerializeField] TMP_Text text;

    private void Start() { UpdateUI(); }
    private void OnEnable() { mana.OnManaChanged += UpdateUI; }
    private void OnDisable() { mana.OnManaChanged -= UpdateUI; }

    private void UpdateUI()
    {
        float fillAmount = mana.CurrentMana / mana.MaxMana;
        manaBar.fillAmount = fillAmount;
        text.text = $"{Mathf.CeilToInt(mana.CurrentMana)}/{Mathf.CeilToInt(mana.MaxMana)}";
    }

}
