using UnityEngine;
using UnityEngine.UI;

public sealed class AnswerPanelImage : Image
{
    public float Radius { get; set; }
    public bool RoundTop { get; set; }
    private const float EdgeHeight = 6f;
    private const int Segments = 24;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        DrawPanel(mesh, bounds, new Color32(175, 154, 220, 255));
        bounds.yMin += EdgeHeight;
        DrawPanel(mesh, bounds, color);
    }

    private void DrawPanel(VertexHelper mesh, Rect bounds, Color32 tint)
    {
        if (bounds.width <= 0 || bounds.height <= 0) return;
        float radius = Mathf.Min(Radius, Mathf.Min(bounds.width / 2, bounds.height));
        int start = mesh.currentVertCount;
        float straightY = RoundTop ? bounds.yMin : bounds.yMax;
        mesh.AddVert(new Vector2(bounds.xMin, straightY), tint, Vector2.zero);
        mesh.AddVert(new Vector2(bounds.xMax, straightY), tint, Vector2.zero);

        // Percorre a base da direita para a esquerda, mantendo o topo reto.
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? bounds.xMax - radius : bounds.xMin + radius;
            var center = new Vector2(x, bounds.yMin + radius);
            for (int i = 0; i <= Segments; i++)
            {
                float angle = (side + (float)i / Segments) * Mathf.PI / 2;
                var point = center + radius * new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                if (RoundTop) point.y = bounds.yMin + bounds.yMax - point.y;
                int index = mesh.currentVertCount;
                mesh.AddVert(point, tint, Vector2.zero);
                mesh.AddTriangle(start, index - 1, index);
            }
        }
    }
}
