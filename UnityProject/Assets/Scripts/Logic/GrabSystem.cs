using UnityEngine;
using System.Collections.Generic;

public class GrabSystem : MonoBehaviour
{
    public GestureInterpreter handController;
    public float grabRadius = 2f;
    public LayerMask grabbableLayer;
    public float throwForceMultiplier = 10f;

    private Rigidbody grabbedObject;
    private Vector3 lastHandPos;
    private Vector3 handVelocity;

    void Update()
    {
        if (handController.currentData == null) return;

        Vector3 currentHandPos = handController.GetHandWorldPos(true);
        handVelocity = (currentHandPos - lastHandPos) / Time.deltaTime;
        lastHandPos = currentHandPos;

        bool isPinching = handController.currentData.gesture == "pinch";

        if (isPinching)
        {
            if (grabbedObject == null) TryGrab(currentHandPos);
            else MoveGrabbedObject(currentHandPos);
        }
        else if (grabbedObject != null)
        {
            Release();
        }
    }

    void TryGrab(Vector3 pos)
    {
        Collider[] hits = Physics.OverlapSphere(pos, grabRadius, grabbableLayer);
        if (hits.Length > 0)
        {
            grabbedObject = hits[0].GetComponent<Rigidbody>();
            if (grabbedObject != null)
            {
                grabbedObject.isKinematic = true;
                grabbedObject.useGravity = false;
            }
        }
    }

    void MoveGrabbedObject(Vector3 pos)
    {
        grabbedObject.MovePosition(pos);
    }

    void Release()
    {
        grabbedObject.isKinematic = false;
        grabbedObject.useGravity = true;
        
        // Apply throw force based on hand velocity at moment of release
        grabbedObject.AddForce(handVelocity * throwForceMultiplier, ForceMode.Impulse);
        
        grabbedObject = null;
    }
}
