using System;
using System.Collections.Generic;
using UnityEngine;

namespace FuckThisStash.UI;

/// <summary>A row of buttons of which exactly one is selected.</summary>
internal sealed class ChoiceRow<T>
{
    private readonly (T Value, TextButton Button)[] _choices;

    internal ChoiceRow(Transform parent, float x, float y, float width, (T Value, string Text)[] choices, Action<T> onChosen)
    {
        const float height = 28f;
        const float gap = 2f;
        var buttonWidth = (width - gap * (choices.Length - 1)) / choices.Length;
        _choices = new (T, TextButton)[choices.Length];
        for (var i = 0; i < choices.Length; i++)
        {
            var value = choices[i].Value;
            var rect = UiFactory.CreateRect(choices[i].Text, parent, x + i * (buttonWidth + gap), y, buttonWidth, height);
            _choices[i] = (value, UiFactory.AddButton(rect, choices[i].Text, () => onChosen(value), 13f));
        }
    }

    internal void Show(T value)
    {
        foreach (var choice in _choices) choice.Button.SetSelected(EqualityComparer<T>.Default.Equals(choice.Value, value));
    }
}
