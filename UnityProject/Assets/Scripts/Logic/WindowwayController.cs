using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Controls the Windowway mechanical clockwork portal device.
/// Handles the depth offsets, hand-tracking rotation, puzzle alignment,
/// and the final expanding portal tear shader effect.
/// </summary>
public class WindowwayController : MonoBehaviour
{
    [Header("Core Ring Components")]
    [Tooltip("The static frame containing the 4 alignment gems.")]
    public Transform coreFrame;
    [Tooltip("Controls the 'pull' of the portal (Inward/Outward).")]
    public Transform innerDirectionalRing;
    [Tooltip("The selector ring with pictograms (Shell, Eye, Mountains).")]
    public Transform passcodeRing;
    [Tooltip("The power layer with lightning bolts.")]
    public Transform outerBoltRing;
    
    [Header("Glow & Notching Visuals")]
    [Tooltip("List of pictogram renderers on the Passcode Ring to control glow/opacity.")]
    public List<SpriteRenderer> passcodeIcons = new List<SpriteRenderer>();
    [Tooltip("The angle threshold to snap/notch an icon into the 12 o'clock position.")]
    public float notchTolerance = 15f;
    [Tooltip("The angle step between icons on the passcode ring.")]
    public float iconAngleStep = 45f;

    [Header("UI & Objective Tracker")]
    public TextMeshProUGUI astralCoreStatusText;
    [Tooltip("The currently required destination index (e.g., 0 = Shell, 1 = Eye).")]
    public int targetObjectiveIndex = 0;
    public Image objectiveTargetSigilIcon;

    [Header("Portal View Integration")]
    [Tooltip("The Renderer holding the PortalVisualsV2 Shader.")]
    public Renderer portalRenderer;
    [Tooltip("How fast the portal tear expands when solved.")]
    public float portalExpansionSpeed = 0.5f;

    [Header("Settings & Feedback")]
    public float mouseRotationSpeed = 150f;
    public UnityEvent OnCircuitComplete;
    public UnityEvent OnInkPouredSuccess;
    public UnityEvent OnInkPouredFailure;

    private bool isDraggingPasscode = false;
    private bool isDraggingOuter = false;
    private bool isDraggingInner = false;
    private bool isAligned = false;
    private bool isPortalOpen = false;

    private Material portalMat;

    private void Start()
    {
        SetupDepthOffsets();

        if (portalRenderer != null)
        {
            // Instantiate the material so we don't modify the shared asset
            portalMat = portalRenderer.material;
            // Ensure portal starts closed (dark void)
            portalMat.SetFloat("_MaskRadius", 0f);
        }

        UpdateObjectiveTrackerUI();
    }

    private void Update()
    {
        if (isPortalOpen) return; // Stop interactions if already open

        HandleMouseInteractions();
        CheckAlignments();
        UpdatePasscodeGlow();
    }

    /// <summary>
    /// Applies the specific Z-index Depth Offsets so rings overlap correctly.
    /// Outer Bolt Ring must be 'behind' the Passcode Ring.
    /// </summary>
    private void SetupDepthOffsets()
    {
        if (coreFrame != null)
            coreFrame.localPosition = new Vector3(coreFrame.localPosition.x, coreFrame.localPosition.y, 0f);

        if (innerDirectionalRing != null)
            innerDirectionalRing.localPosition = new Vector3(innerDirectionalRing.localPosition.x, innerDirectionalRing.localPosition.y, 0.1f);

        if (passcodeRing != null)
            passcodeRing.localPosition = new Vector3(passcodeRing.localPosition.x, passcodeRing.localPosition.y, 0.2f);

        if (outerBoltRing != null) // Behind the passcode ring
            outerBoltRing.localPosition = new Vector3(outerBoltRing.localPosition.x, outerBoltRing.localPosition.y, 0.3f);
    }

    /// <summary>
    /// Fallback mouse interaction. Allows grabbing and spinning the rings.
    /// </summary>
    private void HandleMouseInteractions()
    {
        // Simple example for testing. In production, use physics raycasts to detect which ring was clicked.
        if (Input.GetMouseButtonDown(0))
        {
            isDraggingPasscode = true;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            isDraggingPasscode = false;
        }

        if (isDraggingPasscode && passcodeRing != null)
        {
            float mouseDelta = Input.GetAxis("Mouse X");
            passcodeRing.Rotate(0, 0, -mouseDelta * mouseRotationSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// INTERACTION HINT: Hand Tracking hook.
    /// Connect your GestureInterpreter to this method. Drawing a circle in the air calls this,
    /// passing the delta angle to physically rotate the rings on screen.
    /// </summary>
    public void RotateRingsWithHand(float deltaAngle, int ringLayerIndex)
    {
        if (isPortalOpen) return;

        // Route the physical hand rotation to a specific ring layer
        switch (ringLayerIndex)
        {
            case 1:
                if (innerDirectionalRing) innerDirectionalRing.Rotate(0, 0, deltaAngle);
                break;
            case 2:
                if (passcodeRing) passcodeRing.Rotate(0, 0, deltaAngle);
                break;
            case 3:
                if (outerBoltRing) outerBoltRing.Rotate(0, 0, deltaAngle);
                break;
        }
    }

    private void UpdatePasscodeGlow()
    {
        if (passcodeRing == null || passcodeIcons == null || passcodeIcons.Count == 0) return;

        float currentZRot = passcodeRing.localEulerAngles.z;

        for (int i = 0; i < passcodeIcons.Count; i++)
        {
            float targetAngle = (i * iconAngleStep) % 360f;
            float diff = Mathf.Abs(Mathf.DeltaAngle(currentZRot, targetAngle));

            SpriteRenderer iconRenderer = passcodeIcons[i];
            if (iconRenderer != null)
            {
                // Brightens from 50% to 100% when hitting the 12 o'clock notch
                float opacity = (diff <= notchTolerance) ? 1.0f : 0.5f;
                Color c = iconRenderer.color;
                iconRenderer.color = new Color(c.r, c.g, c.b, Mathf.Lerp(c.a, opacity, Time.deltaTime * 10f));
            }
        }
    }

    /// <summary>
    /// Checks the alignment of the Directional Ring and Outer Bolt Ring,
    /// and updates the Astral_Core Status text on the top left.
    /// </summary>
    private void CheckAlignments()
    {
        if (innerDirectionalRing == null || outerBoltRing == null) return;

        float dirRot = innerDirectionalRing.localEulerAngles.z;
        float boltRot = outerBoltRing.localEulerAngles.z;
        float diff = Mathf.Abs(Mathf.DeltaAngle(dirRot, boltRot));

        bool isRingsSynced = (diff <= notchTolerance);
        bool isTargetNotched = IsObjectiveTargetNotched();

        // Update Astral Core Feedback
        if (astralCoreStatusText != null)
        {
            if (isRingsSynced && isTargetNotched)
            {
                astralCoreStatusText.text = "STABLE";
                astralCoreStatusText.color = Color.cyan;
            }
            else if (isRingsSynced || isTargetNotched)
            {
                astralCoreStatusText.text = "SYNCING...";
                astralCoreStatusText.color = Color.yellow;
            }
            else
            {
                astralCoreStatusText.text = "FADING SIGNAL";
                astralCoreStatusText.color = Color.red;
            }
        }

        bool wasAligned = isAligned;
        isAligned = isRingsSynced;

        // Play jumping sparks if bolts snap to directionals
        if (isAligned && !wasAligned)
        {
            Debug.Log("Windowway: Bolts and Directionals aligned! Sparks jumping.");
            OnCircuitComplete?.Invoke();
        }
    }

    private bool IsObjectiveTargetNotched()
    {
        if (passcodeRing == null) return false;
        
        float currentZRot = passcodeRing.localEulerAngles.z;
        float targetAngle = (targetObjectiveIndex * iconAngleStep) % 360f;
        float diff = Mathf.Abs(Mathf.DeltaAngle(currentZRot, targetAngle));
        
        return diff <= notchTolerance;
    }

    private void UpdateObjectiveTrackerUI()
    {
        // Replace this with your actual logic to swap the UI icon
        if (objectiveTargetSigilIcon != null && passcodeIcons.Count > targetObjectiveIndex)
        {
            objectiveTargetSigilIcon.sprite = passcodeIcons[targetObjectiveIndex].sprite;
        }
    }

    /// <summary>
    /// The "Ink Reservoir" Button Trigger. 
    /// Called when the player presses the Submit button.
    /// </summary>
    public void PourInk()
    {
        if (isPortalOpen) return;

        Debug.Log("Windowway: Pouring ink...");

        if (isAligned && IsObjectiveTargetNotched())
        {
            Debug.Log("Windowway: Alignment correct. Portal tearing open!");
            isPortalOpen = true;
            OnInkPouredSuccess?.Invoke();
            StartCoroutine(ExpandPortalTear());
        }
        else
        {
            Debug.Log("Windowway: Alignment failed! Ink splatters, resetting rings.");
            OnInkPouredFailure?.Invoke();
            StartCoroutine(ResetRingsVisual());
        }
    }

    private IEnumerator ExpandPortalTear()
    {
        if (portalMat == null) yield break;

        // Spin the rings rapidly to simulate the power surge
        float surgeTime = 0f;
        while (surgeTime < 1.0f)
        {
            surgeTime += Time.deltaTime;
            passcodeRing.Rotate(0, 0, 500f * Time.deltaTime);
            outerBoltRing.Rotate(0, 0, -500f * Time.deltaTime);
            yield return null;
        }

        // Expand the Circular Mask Radius on the PortalVisualsV2 Shader
        float radius = 0f;
        while (radius < 1.0f) // 0.5 is usually full screen in UV coords, but going to 1 is safe
        {
            radius += Time.deltaTime * portalExpansionSpeed;
            portalMat.SetFloat("_MaskRadius", radius);
            yield return null;
        }
    }

    private IEnumerator ResetRingsVisual()
    {
        // Screen shake or splatter VFX can be hooked into OnInkPouredFailure.
        // Spin the rings wildly to simulate malfunction reset.
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            if (innerDirectionalRing) innerDirectionalRing.Rotate(0, 0, Random.Range(-20f, 20f));
            if (outerBoltRing) outerBoltRing.Rotate(0, 0, Random.Range(-20f, 20f));
            yield return null;
        }
    }
}
