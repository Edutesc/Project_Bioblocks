using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// Redimensiona as faixas retas sem esticar a arte dos cantos.
public sealed class SheetBackgroundGraphic : Image
{
    public float HeaderFraction { get; set; } = 390f / 2048f;
    public float CornerPixels { get; set; } = 100f;
    public float BottomCornerPixels { get; set; }
    private float headerHeight;

    // Contorno inferior da arte do Affinity, medido da base para cima.
    // A exportação contém branco opaco fora da borda.
    private static readonly Vector2[] BottomOutline =
    {
        new(0, 212), new(2, 185), new(4, 172), new(8, 156), new(12, 144),
        new(20, 124), new(32, 102), new(48, 79), new(64, 62), new(86, 44),
        new(110, 28), new(140, 15), new(170, 6), new(200, 3), new(240, 0)
    };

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
        float bodyTop = top - header;
        AddBand(mesh, r.xMin, r.xMax, top - corner, top, uv.x, uv.z, uvCorner, uv.w);
        AddBand(mesh, r.xMin, r.xMax, bodyTop, top - corner, uv.x, uv.z, uvHeader, uvCorner);

        float bottomPixels = Mathf.Clamp(BottomCornerPixels, 0f, sprite.rect.height * (1f - fraction));
        if (bottomPixels <= 0f)
        {
            AddBand(mesh, r.xMin, r.xMax, r.yMin, bodyTop, uv.x, uv.z, uv.y, uvHeader);
            return;
        }

        float bottomHeight = bottomPixels * r.width / sprite.rect.width;
        float uvBottom = Mathf.Lerp(uv.y, uv.w, bottomPixels / sprite.rect.height);
        AddBand(mesh, r.xMin, r.xMax, r.yMin + bottomHeight, bodyTop, uv.x, uv.z, uvBottom, uvHeader);
        AddBottomCorners(mesh, r, uv, bottomHeight, uvBottom, bodyTop);
    }

    private void AddBottomCorners(VertexHelper mesh, Rect rect, Vector4 uv, float height, float uvTop, float bodyTop)
    {
        float visible = Mathf.Clamp01((bodyTop - rect.yMin) / height);
        for (int i = 1; i < BottomOutline.Length; i++)
        {
            Vector2 lower = BottomOutline[i - 1];
            Vector2 upper = BottomOutline[i];
            float start = lower.x / 240f;
            float end = upper.x / 240f;
            if (start >= visible) break;

            float clippedEnd = Mathf.Min(end, visible);
            float lowerInset = lower.y / 1024f;
            float upperInset = Mathf.Lerp(lower.y, upper.y, Mathf.InverseLerp(start, end, clippedEnd)) / 1024f;
            AddBand(mesh, rect.xMin, rect.xMax, rect.yMin + start * height, rect.yMin + clippedEnd * height,
                uv.x, uv.z, Mathf.Lerp(uv.y, uvTop, start), Mathf.Lerp(uv.y, uvTop, clippedEnd), lowerInset, upperInset);
        }
    }

    private void AddBand(VertexHelper mesh, float left, float right, float bottom, float top,
        float uMin, float uMax, float vMin, float vMax, float lowerInset = 0f, float upperInset = 0f)
    {
        if (top <= bottom) return;
        int i = mesh.currentVertCount;
        Color32 tint = color;
        mesh.AddVert(new Vector3(Mathf.Lerp(left, right, lowerInset), bottom), tint, new Vector2(Mathf.Lerp(uMin, uMax, lowerInset), vMin));
        mesh.AddVert(new Vector3(Mathf.Lerp(left, right, upperInset), top), tint, new Vector2(Mathf.Lerp(uMin, uMax, upperInset), vMax));
        mesh.AddVert(new Vector3(Mathf.Lerp(right, left, upperInset), top), tint, new Vector2(Mathf.Lerp(uMax, uMin, upperInset), vMax));
        mesh.AddVert(new Vector3(Mathf.Lerp(right, left, lowerInset), bottom), tint, new Vector2(Mathf.Lerp(uMax, uMin, lowerInset), vMin));
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i + 2, i + 3, i);
    }
}
