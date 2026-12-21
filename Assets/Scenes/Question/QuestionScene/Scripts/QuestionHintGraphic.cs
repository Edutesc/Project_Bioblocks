using UnityEngine;
using UnityEngine.UI;

/// <summary>Faixa vetorial com lâmpada e seta, sem dependência de glifos da fonte.</summary>
public sealed class QuestionHintGraphic : MaskableGraphic
{
    public static readonly Color32 Ink = new Color32(84, 52, 141, 255);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        Rounded(mesh, r, 32, color);
        Vector2 bulb = new Vector2(r.xMin + 84, r.center.y + 6);
        Rounded(mesh, new Rect(bulb.x - 23, bulb.y - 23, 46, 46), 23, Ink);
        Rounded(mesh, new Rect(bulb.x - 18, bulb.y - 18, 36, 36), 18, new Color32(255, 221, 114, 255));
        for (int i = 0; i <= 4; i++)
        {
            float angle = i * Mathf.PI / 4;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Stroke(mesh, bulb + direction * 30, bulb + direction * 39, 5);
        }
        Stroke(mesh, bulb + new Vector2(-10, -24), bulb + new Vector2(10, -24), 6);
        Stroke(mesh, bulb + new Vector2(-6, -33), bulb + new Vector2(6, -33), 5);
        Vector2 tip = new Vector2(r.xMax - 54, r.center.y);
        Stroke(mesh, tip + new Vector2(-16, 17), tip, 7);
        Stroke(mesh, tip, tip + new Vector2(-16, -17), 7);
    }

    private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width)
    {
        var tangent = (b - a).normalized * (width / 2);
        var normal = Vector2.Perpendicular(tangent);
        int start = mesh.currentVertCount;
        mesh.AddVert(a - tangent + normal, Ink, Vector2.zero);
        mesh.AddVert(b + tangent + normal, Ink, Vector2.zero);
        mesh.AddVert(b + tangent - normal, Ink, Vector2.zero);
        mesh.AddVert(a - tangent - normal, Ink, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }

    private static void Rounded(VertexHelper mesh, Rect rect, float radius, Color32 fill)
    {
        int center = mesh.currentVertCount;
        mesh.AddVert(rect.center, fill, Vector2.zero);
        var inset = rect.size / 2 - Vector2.one * radius;
        for (int corner = 0; corner < 4; corner++)
        {
            var offset = new Vector2(corner == 0 || corner == 3 ? inset.x : -inset.x,
                                     corner < 2 ? inset.y : -inset.y);
            for (int step = 0; step <= 10; step++)
            {
                float angle = (corner + step / 10f) * Mathf.PI / 2;
                var point = rect.center + offset + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                int index = mesh.currentVertCount;
                mesh.AddVert(point, fill, Vector2.zero);
                if (index > center + 1) mesh.AddTriangle(center, index, index - 1);
            }
        }
        mesh.AddTriangle(center, center + 1, mesh.currentVertCount - 1);
    }
}
