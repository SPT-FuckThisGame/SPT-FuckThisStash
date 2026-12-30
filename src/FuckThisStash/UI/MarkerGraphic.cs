using System;
using UnityEngine;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>Draws the cogwheel and its exclamation mark somewhere inside a rect that covers the whole tile.</summary>
/// <remarks>
/// SPT-FreeSpace keeps its counter clear of small graphics and hides it on tiles that have no room left. Graphics that
/// cover most of the tile count as background there, so a tile-sized one can never cost a tile its counter.
/// <para>Objects of this class are never collected, because of its base. Tiles are pooled, which keeps their number small.</para>
/// </remarks>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class MarkerGraphic : MaskableGraphic
{
    /// <summary>A point inside the ring of the cogwheel, where the texture is plain white.</summary>
    private static readonly Vector2 WhiteUv = new(0.75f, 0.5f);

    private float _size;
    private float _shiftDown;
    private bool _hasWarning;

    public MarkerGraphic(IntPtr pointer)
        : base(pointer)
    {
    }

    public override Texture mainTexture => Icons.Gear.texture;

    /// <param name="size">Width and height of the cogwheel.</param>
    /// <param name="shiftDown">Distance from the center of the tile.</param>
    internal void Show(Color gear, float size, float shiftDown, bool hasWarning)
    {
        color = gear;
        _size = size;
        _shiftDown = shiftDown;
        _hasWarning = hasWarning;
        SetVerticesDirty();
    }

    public override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var center = rectTransform.rect.center + Vector2.down * _shiftDown;
        AddQuad(mesh, center, new Vector2(_size, _size), color, Vector2.zero, Vector2.one);
        if (!_hasWarning) return;

        // Top right of the cogwheel, a bar above a dot; the darker, larger copy behind them is the outline.
        var warning = center + new Vector2(_size * 0.5f, _size * 0.2f);
        AddWarning(mesh, warning, 1f, Color.black);
        AddWarning(mesh, warning, 0f, Palette.Error);
    }

    private static void AddWarning(VertexHelper mesh, Vector2 position, float outline, Color tint)
    {
        var grow = new Vector2(outline, outline) * 2f;
        AddQuad(mesh, position + new Vector2(0, 3), new Vector2(3, 10) + grow, tint, WhiteUv, WhiteUv);
        AddQuad(mesh, position + new Vector2(0, -5.5f), new Vector2(3, 3) + grow, tint, WhiteUv, WhiteUv);
    }

    private static void AddQuad(VertexHelper mesh, Vector2 center, Vector2 size, Color tint, Vector2 uvMin, Vector2 uvMax)
    {
        var first = mesh.currentVertCount;
        var min = center - size / 2;
        var max = center + size / 2;
        mesh.AddVert(new Vector3(min.x, min.y), tint, new Vector4(uvMin.x, uvMin.y));
        mesh.AddVert(new Vector3(min.x, max.y), tint, new Vector4(uvMin.x, uvMax.y));
        mesh.AddVert(new Vector3(max.x, max.y), tint, new Vector4(uvMax.x, uvMax.y));
        mesh.AddVert(new Vector3(max.x, min.y), tint, new Vector4(uvMax.x, uvMin.y));
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
