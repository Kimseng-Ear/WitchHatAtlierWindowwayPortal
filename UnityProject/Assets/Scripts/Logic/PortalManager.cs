using UnityEngine;

public class PortalManager : MonoBehaviour
{
    public static PortalManager Instance;
    
    public GestureInterpreter handController;
    public GameObject portalPrefab;
    
    [Header("Scaling Settings")]
    public float scaleMultiplier = 15f;
    public float minScale = 0.5f;
    public float maxScale = 5f;
    public float stabilityDecayRate = 5f;

    private ObjectTeleporter entryPortal;
    private ObjectTeleporter exitPortal;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (handController.currentData == null) return;
        var data = handController.currentData;

        if (entryPortal != null)
        {
            // 1. Continuous Scaling
            if (data.gesture == "resize")
            {
                ApplyScaling(data.hand_distance);
            }

            // 2. Dimensional Sync
            UpdateDimension(data.dimension);

            // 3. Stability Management
            SyncStability(data);
        }
    }

    public void RequestPortalCreation(Vector3 pos, PortalType type = PortalType.Normal)
    {
        if(entryPortal != null) return; 
        CreatePortalPair(pos, type);
    }

    void CreatePortalPair(Vector3 pos, PortalType type)
    {
        var eObj = Instantiate(portalPrefab, pos, Quaternion.identity);
        var settings = PortalDestinationManager.Instance.GetSettings(type);
        
        entryPortal = eObj.GetComponent<ObjectTeleporter>();
        // exitPortal would be at the mapped destination
        Transform dest = PortalDestinationManager.Instance.GetDestination(type);
        
        if(dest != null) {
            var xObj = Instantiate(portalPrefab, dest.position, dest.rotation);
            exitPortal = xObj.GetComponent<ObjectTeleporter>();
            
            entryPortal.otherPortal = exitPortal.transform;
            exitPortal.otherPortal = entryPortal.transform;
        }

        ApplyVisualSettings(entryPortal.gameObject, settings);
        if(exitPortal) ApplyVisualSettings(exitPortal.gameObject, settings);
        
        entryPortal.portalType = type;
        
        Debug.Log($"Portal {type} Synthesized and Linked.");
    }

    void ApplyVisualSettings(GameObject portal, PortalVisualSettings settings)
    {
        var renderer = portal.GetComponentInChildren<Renderer>();
        if(renderer && renderer.material) {
            renderer.material.SetColor("_TintColor", settings.ringColor);
        }
        if(settings.particlePrefab) {
            Instantiate(settings.particlePrefab, portal.transform);
        }
    }

    void ApplyScaling(float handDist)
    {
        float targetScale = Mathf.Clamp(handDist * scaleMultiplier, minScale, maxScale);
        Vector3 scaleVec = Vector3.one * targetScale;
        
        entryPortal.transform.localScale = scaleVec;
        exitPortal.transform.localScale = scaleVec;

        if (targetScale > 4f)
        {
            entryPortal.stability -= stabilityDecayRate * Time.deltaTime;
            exitPortal.stability -= stabilityDecayRate * Time.deltaTime;
        }
    }

    void SyncStability(HandGestureData data)
    {
        if (data.stability < 0.6f || data.confidence < 0.7f)
        {
            entryPortal.stability -= stabilityDecayRate * Time.deltaTime;
            exitPortal.stability -= stabilityDecayRate * Time.deltaTime;
        }
    }

    void UpdateDimension(string dimRaw)
    {
        DimensionType type = DimensionType.Normal;
        switch (dimRaw.ToLower())
        {
            case "fire": type = DimensionType.Fire; break;
            case "ice": type = DimensionType.Ice; break;
            case "chaos": type = DimensionType.GravityChaos; break;
        }

        entryPortal.dimensionType = type;
        exitPortal.dimensionType = type;
    }
}
