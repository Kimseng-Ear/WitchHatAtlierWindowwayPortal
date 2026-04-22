using UnityEngine;
using UnityEngine.Events;

public class TargetZone : MonoBehaviour
{
    public DimensionType requiredDimension = DimensionType.Normal;
    public UnityEvent onPuzzleSolved;

    private void OnTriggerEnter(Collider other)
    {
        var dimPhysics = other.GetComponent<DimensionPhysicsController>();
        if (dimPhysics != null)
        {
            if (dimPhysics.currentDimension == requiredDimension)
            {
                Debug.Log("Puzzle Solved: Object with correct dimension entered zone!");
                onPuzzleSolved?.Invoke();
                
                // Visual feedback (Success color)
                GetComponent<Renderer>().material.color = Color.green;
            }
            else
            {
                Debug.Log("Wrong Dimension! Required: " + requiredDimension + " but got: " + dimPhysics.currentDimension);
                GetComponent<Renderer>().material.color = Color.red;
            }
        }
    }
}
