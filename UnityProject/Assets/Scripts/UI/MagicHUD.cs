using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MagicHUD : MonoBehaviour
{
    [Header("Mana UI")]
    public Slider manaSlider;
    public Image manaFillImage;
    
    [Header("Spell Indicators")]
    public TextMeshProUGUI activeSpellText;
    public Image spellIcon;
    public Image cooldownOverlay;

    [Header("Feedback")]
    public TextMeshProUGUI gestureFeedbackText;
    public GameObject comboNotification;

    private float currentCooldown = 0f;
    private float maxCooldown = 1f;

    void Update()
    {
        UpdateManaDisplay();
        UpdateCooldown();
    }

    void UpdateManaDisplay()
    {
        if (ManaSystem.Instance != null)
        {
            manaSlider.value = ManaSystem.Instance.currentMana / ManaSystem.Instance.maxMana;
        }
    }

    void UpdateCooldown()
    {
        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime;
            cooldownOverlay.fillAmount = currentCooldown / maxCooldown;
        }
    }

    public void TriggerGestureFeedback(string gestureName)
    {
        gestureFeedbackText.text = $"GESTURE: {gestureName.ToUpper()}";
        // Simple fade out animation trigger could go here
    }

    public void NotifyCombo(string comboName)
    {
        comboNotification.SetActive(true);
        activeSpellText.text = comboName;
        Invoke("HideCombo", 2f);
    }

    private void HideCombo()
    {
        comboNotification.SetActive(false);
    }
}
