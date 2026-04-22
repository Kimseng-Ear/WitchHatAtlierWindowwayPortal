using UnityEngine;
using UnityEngine.UI;
using TMPro; // Assuming TextMeshPro is used

public class UIManager : MonoBehaviour
{
    public GestureInterpreter interpreter;
    public PortalManager portalManager;

    [Header("UI References")]
    public TextMeshProUGUI dimensionText;
    public TextMeshProUGUI gestureText;
    public Slider stabilitySlider;
    public Image dimensionIcon;

    void Update()
    {
        if (interpreter.currentData == null) return;

        var data = interpreter.currentData;

        // 1. Gesture Debug
        gestureText.text = "GESTURE: " + data.gesture.ToUpper();
        gestureText.color = data.confidence > 0.8f ? Color.green : Color.yellow;

        // 2. Dimension Indicator
        dimensionText.text = "DIMENSION: " + data.dimension.ToUpper();
        UpdateDimensionUI(data.dimension);

        // 3. Stability bar
        // Since we have two portals, we'll show the average or the lowest stability
        // For MVP, we'll assume the manager can provide this info
        // stabilitySlider.value = ... (Implementation depends on active portals)
    }

    void UpdateDimensionUI(string dim)
    {
        switch (dim.ToLower())
        {
            case "fire": dimensionIcon.color = Color.red; break;
            case "ice": dimensionIcon.color = Color.cyan; break;
            case "chaos": dimensionIcon.color = Color.magenta; break;
            default: dimensionIcon.color = Color.white; break;
        }
    }
}
