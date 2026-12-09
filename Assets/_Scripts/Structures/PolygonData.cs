using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PolygonData
{
    public string shapeName;
    public Color fillColor;
    public Color borderColor;
    public float borderWidth;
    public List<Vector2> vertices = new List<Vector2>();

    public PolygonData(string name, IEnumerable<Vector2> points)
    {
        shapeName = name;
        if (points != null)
        {
            vertices.AddRange(points);
        }
    }
}
