using UnityEngine;
using UnityEngine.UI;

public class ManaSystem : MonoBehaviour
{
    [Header("Mana Settings")]
    public float maxMana = 100f;
    public float currentMana = 100f;
    public float regenRate = 5f;

    [Header("UI Feedback")]
    public Image manaBarFill;
    public Graphic colorOverlay; // For screen-flash effects

    void Start()
    {
        currentMana = maxMana;
    }

    void Update()
    {
        if (currentMana < maxMana)
        {
            currentMana += regenRate * Time.deltaTime;
            currentMana = Mathf.Min(currentMana, maxMana);
        }

        UpdateUI();
    }

    public bool CanConsume(float amount)
    {
        return currentMana >= amount;
    }

    public void Consume(float amount)
    {
        currentMana -= amount;
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (manaBarFill != null)
        {
            manaBarFill.fillAmount = currentMana / maxMana;
        }
    }

    public void TriggerManaFlash(Color flashColor)
    {
        if (colorOverlay != null)
        {
            StartCoroutine(FlashEffect(flashColor));
        }
    }

    private System.Collections.IEnumerator FlashEffect(Color color)
    {
        colorOverlay.color = color;
        float t = 0;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            colorOverlay.color = Color.Lerp(color, new Color(color.r, color.g, color.b, 0), t / 0.2f);
            yield return null;
        }
    }
}
