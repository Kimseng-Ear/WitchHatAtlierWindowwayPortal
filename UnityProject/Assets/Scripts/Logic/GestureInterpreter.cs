using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class GestureInterpreter : MonoBehaviour
{
    public HandDataReceiver receiver;
    public float worldScale = 12f;
    
    private Vector3 lastPos;
    private float holdTimer = 0f;
    private List<Vector3> path = new List<Vector3>();

    void Start() => receiver.OnDataReceived += HandleData;

    void HandleData(string json)
    {
        var data = Newtonsoft.Json.JsonConvert.DeserializeObject<HandGestureData>(json);
        if (data == null) return;
        
        Vector3 pos = GetWorldPos(data.right_hand_pos);
        Vector3 vel = (pos - lastPos) / Time.deltaTime;

        // 1. Fireball (Fist + Thrust)
        if (data.right_gesture == "fist" && vel.z > 1.2f)
        {
            SpellManager.Instance.CastFireball(pos, vel.normalized * 30f);
        }

        // 2. Lightning (Point + Slash Down)
        // Note: 'point' usually means index. For 'two-fingers', we check custom landmark states if needed, 
        // but assuming the AI labels 'point' as the intention.
        if (data.right_gesture == "point" && vel.y < -1.5f)
        {
            SpellManager.Instance.CastLightning(pos, Vector3.forward);
        }

        // 3. Ice (Hold Open -> Close)
        if (data.right_gesture == "open")
        {
            holdTimer += Time.deltaTime;
        }
        else if (data.right_gesture == "fist" && holdTimer > 1.5f)
        {
            SpellManager.Instance.CastIce(pos);
            holdTimer = 0;
        }
        else { holdTimer = 0; }

        // 4. Gravity Pulse (Circular Wave)
        path.Add(pos);
        if (path.Count > 30) path.RemoveAt(0);
        if (CheckCircle(path) > 0.8f && path.Count > 20)
        {
            SpellManager.Instance.CastGravityPulse(pos);
            path.Clear();
        }

        lastPos = pos;
    }

    private Vector3 GetWorldPos(float[] p)
    {
        if (p == null || p.Length < 2) return Vector3.zero;
        return new Vector3((p[0] - 0.5f) * worldScale, (0.5f - p[1]) * worldScale, 5f);
    }

    private float CheckCircle(List<Vector3> pts)
    {
        if (pts.Count < 10) return 0;
        Vector3 c = Vector3.zero;
        foreach (var p in pts) c += p;
        c /= pts.Count;
        var ds = pts.Select(p => Vector3.Distance(p, c)).ToList();
        float avg = ds.Average();
        float std = Mathf.Sqrt(ds.Select(d => Mathf.Pow(d-avg, 2)).Average());
        return 1 - (std / (avg + 1e-6f));
    }
}
