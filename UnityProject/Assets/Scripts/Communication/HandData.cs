using System;
using UnityEngine;

[Serializable]
public class HandGestureData
{
    public string gesture;
    public int hands;
    public float[] right_hand_pos;
    public float hand_distance;
    public float rotation;
    public float rotation_velocity;
    public string dimension;
    public float stability;
    public float confidence;

    public Vector3 GetRightWorldPos(float scale)
    {
        return new Vector3((right_hand_pos[0] - 0.5f) * scale, (0.5f - right_hand_pos[1]) * scale, 5f);
    }
}
