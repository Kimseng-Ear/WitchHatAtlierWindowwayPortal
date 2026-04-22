using UnityEngine;
using TMPro;

public class DamagePopup : MonoBehaviour
{
    public float moveSpeed = 1.5f;
    public float fadeSpeed = 2f;
    
    private TextMeshPro textMesh;
    private Color textColor;
    private Transform mainCamera;

    void Awake()
    {
        textMesh = GetComponentInChildren<TextMeshPro>();
        textColor = textMesh.color;
        mainCamera = Camera.main.transform;
    }

    void Update()
    {
        // 1. Float Up
        transform.position += Vector3.up * moveSpeed * Time.deltaTime;

        // 2. Face Camera (Billboard)
        transform.LookAt(transform.position + mainCamera.forward);

        // 3. Fade Out
        textColor.a -= fadeSpeed * Time.deltaTime;
        textMesh.color = textColor;

        if (textColor.a <= 0) Destroy(gameObject);
    }
}
