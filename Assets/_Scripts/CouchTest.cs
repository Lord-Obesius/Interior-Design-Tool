using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PolygonRenderer))]
public class CouchTest : MonoBehaviour
{
    private PolygonRenderer polygonRenderer;

    public Color fillColor;
    public Color borderColor;
    public float borderWidth;

    private void Awake()
    {
        polygonRenderer = GetComponent<PolygonRenderer>();
    }

    private void Start()
    {
        PolygonData couch = new PolygonData("L-Couch", new List<Vector2>
        {
            new Vector2(-1.10f,  0.45f),
            new Vector2( 1.10f,  0.45f),
            new Vector2( 1.10f, -1.15f),
            new Vector2( 0.25f, -1.15f),
            new Vector2( 0.25f, -0.35f),
            new Vector2(-1.10f, -0.35f)
        });
        couch.fillColor = fillColor;
        couch.borderColor = borderColor;
        couch.borderWidth = borderWidth;

        polygonRenderer.ApplyPolygonData(couch);
    }
}
