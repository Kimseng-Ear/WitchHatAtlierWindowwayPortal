using UnityEngine;
using UnityEngine.Events;

public enum SpellPhase { Idle, Charging, Releasing, CoolDown }

public class CastingPhaseManager : MonoBehaviour
{
    [Header("Phase Settings")]
    public float chargeTime = 0.2f;
    public float releaseFlashDuration = 0.1f;
    
    [Header("Hooks")]
    public UnityEvent OnChargeStart;
    public UnityEvent OnCastRelease;
    public UnityEvent OnImpact;

    private SpellPhase _currentPhase = SpellPhase.Idle;
    private float _phaseTimer = 0;

    public void StartCharging(SpellType type)
    {
        if (_currentPhase != SpellPhase.Idle) return;
        _currentPhase = SpellPhase.Charging;
        _phaseTimer = chargeTime;
        
        // Visual Feedback Begin
        OnChargeStart?.Invoke();
        CinematicFeedbackManager.Instance?.RequestChargePulse(transform.position);
    }

    void Update()
    {
        if (_phaseTimer > 0)
        {
            _phaseTimer -= Time.deltaTime;
            if (_phaseTimer <= 0)
            {
                if (_currentPhase == SpellPhase.Charging)
                {
                    ExecuteRelease();
                }
                else if (_currentPhase == SpellPhase.Releasing)
                {
                    _currentPhase = SpellPhase.Idle;
                }
            }
        }
    }

    private void ExecuteRelease()
    {
        _currentPhase = SpellPhase.Releasing;
        _phaseTimer = releaseFlashDuration;
        
        OnCastRelease?.Invoke();
        CinematicFeedbackManager.Instance?.RequestReleaseFeedback(transform.position);
    }
}
