using UnityEngine;
using System.Collections.Generic;

public enum PortalType
{
    Normal,
    Fire,
    Ice,
    Gravity,
    Void
}

public class PortalDestinationManager : MonoBehaviour
{
    public static PortalDestinationManager Instance;

    [Header("Destination Mappings")]
    public Transform normalDestination;
    public Transform fireDestination;
    public Transform iceDestination;
    public Transform gravityDestination;
    public Transform voidDestination;

    [Header("Visual Presets")]
    public PortalVisualSettings normalSettings;
    public PortalVisualSettings fireSettings;
    public PortalVisualSettings iceSettings;
    public PortalVisualSettings gravitySettings;
    public PortalVisualSettings voidSettings;

    void Awake() => Instance = this;

    public Transform GetDestination(PortalType type)
    {
        switch (type)
        {
            case PortalType.Fire: return fireDestination;
            case PortalType.Ice: return iceDestination;
            case PortalType.Gravity: return gravityDestination;
            case PortalType.Void: return voidDestination;
            default: return normalDestination;
        }
    }

    public PortalVisualSettings GetSettings(PortalType type)
    {
        switch (type)
        {
            case PortalType.Fire: return fireSettings;
            case PortalType.Ice: return iceSettings;
            case PortalType.Gravity: return gravitySettings;
            case PortalType.Void: return voidSettings;
            default: return normalSettings;
        }
    }

    public void ApplyDimensionEffect(GameObject target, PortalType type)
    {
        var targetCtrl = target.GetComponent<TargetController>();
        if (targetCtrl == null) return;

        switch (type)
        {
            case PortalType.Fire:
                targetCtrl.ApplyBurnEffect(5f);
                break;
            case PortalType.Ice:
                targetCtrl.ApplyFreezeEffect(5f);
                break;
            case PortalType.Gravity:
                targetCtrl.ApplyGravityShift(0.2f, 5f);
                break;
            case PortalType.Void:
                targetCtrl.EnterVoidState();
                break;
        }
    }
}

[System.Serializable]
public class PortalVisualSettings
{
    public Color ringColor;
    public GameObject particlePrefab;
    public AudioClip ambientSound;
    public float refractionStrength = 1f;
}
