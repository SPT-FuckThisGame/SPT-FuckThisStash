using System;
using UnityEngine;

namespace FuckThisStash.UI;

/// <summary>White icons with a dark outline, drawn once so that no image files have to be shipped.</summary>
internal static class Icons
{
    private const int Size = 64;
    private const int Samples = 4;
    private const int Teeth = 8;

    /// <summary>The outline keeps an icon readable on light backgrounds.</summary>
    private const float Outline = 0.07f;

    private static Sprite _gear;
    private static Sprite _unload;
    private static Sprite _flatten;

    /// <summary>Tells whether a point of the icon is filled. Coordinates go from -1 to 1, upwards and to the right.</summary>
    /// <param name="grow">Distance by which the shape is enlarged.</param>
    private delegate bool Shape(float x, float y, float grow);

    internal static Sprite Gear => _gear != null ? _gear : _gear = Draw("Gear", IsGear);

    /// <summary>An arrow pointing down into a tray.</summary>
    internal static Sprite Unload => _unload != null ? _unload : _unload = Draw("Unload", IsUnload);

    /// <summary>An arrow pointing down onto a flat bar, and one pointing up from below.</summary>
    internal static Sprite Flatten => _flatten != null ? _flatten : _flatten = Draw("Flatten", IsFlatten);

    private static bool IsGear(float x, float y, float grow)
    {
        var radius = Mathf.Sqrt(x * x + y * y);
        var isTooth = Mathf.Cos(Mathf.Atan2(y, x) * Teeth) > -grow * 4f;
        return radius > 0.3f - grow && radius < (isTooth ? 0.9f : 0.66f) + grow;
    }

    private static bool IsUnload(float x, float y, float grow)
    {
        x = Math.Abs(x);
        var isShaft = x < 0.17f + grow && y > -0.05f - grow && y < 0.88f + grow;
        var isHead = y < 0.15f + grow && y > -0.4f - grow && x < (y + 0.4f) * 0.95f + grow * 1.5f;
        var isTray = y < -0.62f + grow && y > -0.85f - grow && x < 0.85f + grow;
        var isRim = x > 0.62f - grow && x < 0.85f + grow && y > -0.85f - grow && y < -0.2f + grow;
        return isShaft || isHead || isTray || isRim;
    }

    private static bool IsFlatten(float x, float y, float grow)
    {
        x = Math.Abs(x);
        y = Math.Abs(y);
        var isBar = y < 0.1f + grow && x < 0.85f + grow;
        var isHead = y > 0.25f - grow && y < 0.65f + grow && x < (y - 0.25f) * 1.1f + grow * 1.5f;
        var isShaft = x < 0.14f + grow && y > 0.5f - grow && y < 0.9f + grow;
        return isBar || isHead || isShaft;
    }

    private static Sprite Draw(string name, Shape shape)
    {
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: true) { name = "FuckThisStash." + name, hideFlags = HideFlags.HideAndDontSave };
        var pixels = new Color[Size * Size];
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var fill = Coverage(shape, x, y, 0f);
                var outline = Coverage(shape, x, y, Outline);
                pixels[y * Size + x] = outline > 0f ? new Color(fill / outline, fill / outline, fill / outline, Mathf.Max(fill, outline * 0.85f)) : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static float Coverage(Shape shape, int x, int y, float grow)
    {
        var hits = 0;
        for (var i = 0; i < Samples * Samples; i++)
        {
            var u = (x + (i % Samples + 0.5f) / Samples) / Size * 2f - 1f;
            var v = (y + (i / Samples + 0.5f) / Samples) / Size * 2f - 1f;
            if (shape(u, v, grow)) hits++;
        }

        return hits / (float)(Samples * Samples);
    }
}
