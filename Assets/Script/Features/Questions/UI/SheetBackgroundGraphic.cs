using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// Mantém o desenho do topo na mesma altura enquanto o corpo do painel cresce.
public sealed class SheetBackgroundGraphic : Image
{
    public float HeaderFraction { get; set; } = 374f / 2048f;
    public float CornerPixels { get; set; } = 100f;
    private float headerHeight;

    public void SetHeaderHeight(float value)
    {
        if (Mathf.Approximately(headerHeight, value)) return;
        headerHeight = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        if (!sprite || headerHeight <= 0)
        {
            base.OnPopulateMesh(mesh);
            return;
        }

        mesh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0 || r.height <= 0) return;
        Vector4 uv = DataUtility.GetOuterUV(sprite);
        float fraction = Mathf.Clamp(HeaderFraction, .01f, .95f);
        float header = Mathf.Min(headerHeight, r.height);
        float cornerFraction = Mathf.Min(fraction, CornerPixels / Mathf.Max(1, sprite.rect.height));
        float corner = Mathf.Min(header, CornerPixels * r.width / Mathf.Max(1, sprite.rect.width));
        float uvHeader = Mathf.Lerp(uv.w, uv.y, fraction);
        float uvCorner = Mathf.Lerp(uv.w, uv.y, cornerFraction);
        float top = r.yMax;
        AddBand(mesh, r.xMin, r.xMax, top - corner, top, uv.x, uv.z, uvCorner, uv.w);
        AddBand(mesh, r.xMin, r.xMax, top - header, top - corner, uv.x, uv.z, uvHeader, uvCorner);
        AddBand(mesh, r.xMin, r.xMax, r.yMin, top - header, uv.x, uv.z, uv.y, uvHeader);
    }

    private void AddBand(VertexHelper mesh, float left, float right, float bottom, float top,
        float uMin, float uMax, float vMin, float vMax)
    {
        if (top <= bottom) return;
        int i = mesh.currentVertCount;
        Color32 tint = color;
        mesh.AddVert(new Vector3(left, bottom), tint, new Vector2(uMin, vMin));
        mesh.AddVert(new Vector3(left, top), tint, new Vector2(uMin, vMax));
        mesh.AddVert(new Vector3(right, top), tint, new Vector2(uMax, vMax));
        mesh.AddVert(new Vector3(right, bottom), tint, new Vector2(uMax, vMin));
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i + 2, i + 3, i);
    }
}
