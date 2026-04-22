using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class PortalDrawingEngine : MonoBehaviour
{
    public static PortalDrawingEngine Instance;

    [Header("Drawing Settings")]
    public float minPointDistance = 0.1f;
    public float recognitionThreshold = 0.9f; // Increased to 90%
    public int smoothingWindow = 3;
    public LineRenderer drawTrail;
    
    [Header("Visual Feedback")]
    public GameObject drawingParticles;
    public Color circleColor = Color.cyan;
    public Color triangleColor = Color.magenta;
    public Color squareColor = Color.blue;

    private List<Vector2> _points = new List<Vector2>();
    private List<Vector3> _worldPoints = new List<Vector3>();
    private bool _isDrawing = false;
    private float _lastTriggerTime;
    private Plane _drawPlane;

    void Awake() => Instance = this;

    public void StartDrawing(Vector3 handPos)
    {
        _isDrawing = true;
        _points.Clear();
        _worldPoints.Clear();
        
        // Define a plane facing the camera for stable 2D-in-3D drawing
        _drawPlane = new Plane(-Camera.main.transform.forward, handPos);
        
        if (drawTrail) {
            drawTrail.positionCount = 0;
            drawTrail.enabled = true;
        }
        if (drawingParticles) drawingParticles.SetActive(true);
    }

    public void UpdateDrawing(Vector3 handPos)
    {
        if (!_isDrawing) return;

        // Project 3D point onto the drawing plane
        float dist;
        Ray ray = new Ray(Camera.main.transform.position, (handPos - Camera.main.transform.position).normalized);
        if (_drawPlane.Raycast(ray, out dist))
        {
            Vector3 planePoint = ray.GetPoint(dist);
            
            // Path Smoothing (Moving Average)
            if (_worldPoints.Count > smoothingWindow) {
                Vector3 sum = Vector3.zero;
                for(int i = 1; i <= smoothingWindow; i++) sum += _worldPoints[_worldPoints.Count - i];
                planePoint = (planePoint + sum) / (smoothingWindow + 1);
            }

            if (_worldPoints.Count == 0 || Vector3.Distance(_worldPoints.Last(), planePoint) > minPointDistance)
            {
                _worldPoints.Add(planePoint);
                if (drawTrail) {
                    drawTrail.positionCount = _worldPoints.Count;
                    drawTrail.SetPosition(_worldPoints.Count - 1, planePoint);
                }
                
                _points.Add(new Vector2(planePoint.x, planePoint.y));
            }
        }
    }

    public void StopDrawing()
    {
        if (!_isDrawing || Time.time - _lastTriggerTime < 1.5f) return; // Debounce
        _isDrawing = false;
        _lastTriggerTime = Time.time;
        
        if (drawingParticles) drawingParticles.SetActive(false);
        RecognizeShape();
        
        if (drawTrail) drawTrail.enabled = false;
    }

    private void RecognizeShape()
    {
        if (_points.Count < 15) return; // Ignore incomplete/tiny shapes

        Vector2 center = CalculateCenter();
        float avgDist = _points.Average(p => Vector2.Distance(p, center));
        float variance = _points.Average(p => Mathf.Abs(Vector2.Distance(p, center) - avgDist));

        // Strict Circle Check (90% Confidence)
        if (variance < avgDist * (1.0f - recognitionThreshold))
        {
            Debug.Log("STABLE CIRCLE DETECTED - Normal Dimension");
            SpawnPortal(PortalType.Normal);
            return;
        }

        // Polygon Check (Bounding Box vs Area)
        float area = CalculateArea();
        float boundsArea = CalculateBoundsArea();
        float ratio = area / boundsArea;

        if (ratio < 0.6f) // Triangle-ish
        {
            Debug.Log("TRIANGLE DETECTED - Chaos Dimension");
            SpawnPortal(PortalType.Gravity);
        }
        else // More like a square/rectangle
        {
            Debug.Log("SQUARE DETECTED - Ice Dimension");
            SpawnPortal(PortalType.Ice);
        }
    }

    private void SpawnPortal(PortalType type)
    {
        Vector3 spawnPos = _worldPoints.Aggregate(Vector3.zero, (acc, v) => acc + v) / _worldPoints.Count;
        PortalManager.Instance.RequestPortalCreation(spawnPos, type);
    }

    private Vector2 CalculateCenter() => _points.Aggregate(Vector2.zero, (acc, p) => acc + p) / _points.Count;
    
    private float CalculateArea() {
        float area = 0;
        for (int i = 0; i < _points.Count; i++) {
            Vector2 p1 = _points[i];
            Vector2 p2 = _points[(i + 1) % _points.Count];
            area += (p1.x * p2.y) - (p2.x * p1.y);
        }
        return Mathf.Abs(area) * 0.5f;
    }

    private float CalculateBoundsArea() {
        float minX = _points.Min(p => p.x);
        float maxX = _points.Max(p => p.x);
        float minY = _points.Min(p => p.y);
        float maxY = _points.Max(p => p.y);
        return (maxX - minX) * (maxY - minY);
    }
}
