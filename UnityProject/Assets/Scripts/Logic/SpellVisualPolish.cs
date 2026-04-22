using UnityEngine;

public class SpellVisualPolish : MonoBehaviour
{
    [Header("Glow Pulse")]
    public float pulseIntensity = 2f;
    public float pulseSpeed = 5f;
    
    private Light _light;
    private Material _mat;
    private float _baseIntensity;

    void Start()
    {
        _light = GetComponent<Light>();
        if (!_light) _light = gameObject.AddComponent<Light>();
        
        _light.range = 5f;
        _baseIntensity = _light.intensity;
        
        Renderer rend = GetComponent<Renderer>();
        if (rend) _mat = rend.material;
    }

    void Update()
    {
        float pulse = Mathf.PingPong(Time.time * pulseSpeed, pulseIntensity);
        
        if (_light) _light.intensity = _baseIntensity + pulse;
        if (_mat) _mat.SetColor("_EmissionColor", _mat.GetColor("_Color") * (pulse + 1f));
        
        // Add dimensional drift
        transform.position += transform.up * Mathf.Sin(Time.time * 10f) * 0.05f;
    }
}
