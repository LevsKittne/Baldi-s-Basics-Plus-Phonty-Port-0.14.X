using System;
using UnityEngine;

namespace PhontyPlus;

public sealed class NumericOptionEditor : MonoBehaviour {
    private StandardMenuButton _button;
    private Func<string> _readValue;
    private Action<string> _writeValue;
    private string _label;
    private string _suffix;
    private string _buffer;
    private Color _normalColor;
    private bool _acceptDecimal;
    private bool _editing;
    private int _caret;
    private int _startedFrame;

    internal void Bind(StandardMenuButton button, string label, string suffix,
        Func<string> readValue, Action<string> writeValue, bool acceptDecimal) {
        _button = button;
        _label = label;
        _suffix = suffix;
        _readValue = readValue;
        _writeValue = writeValue;
        _acceptDecimal = acceptDecimal;
        _normalColor = _button.text.color;
        _button.OnPress.AddListener(BeginEdit);
        ShowValue();
    }

    private void BeginEdit() {
        if (_editing)
            return;

        _editing = true;
        _startedFrame = Time.frameCount;
        _buffer = _readValue();
        _caret = _buffer.Length;
        _button.text.color = Color.red;
    }

    private void Update() {
        if (!_editing || Time.frameCount == _startedFrame)
            return;

        foreach (char character in Input.inputString) {
            if (character == '\r' || character == '\n') {
                Commit();
                return;
            }

            if (character == '\b') {
                if (_caret > 0)
                    _buffer = _buffer.Remove(--_caret, 1);
            } else if (char.IsDigit(character) || CanInsertDecimal(character)) {
                _buffer = _buffer.Insert(_caret++, character.ToString());
            }
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow))
            _caret = Mathf.Max(0, _caret - 1);
        if (Input.GetKeyDown(KeyCode.RightArrow))
            _caret = Mathf.Min(_buffer.Length, _caret + 1);

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || (InputManager.Instance.GetDigitalInput("Interact", onDown: true)
                && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, Input.mousePosition))) {
            Commit();
            return;
        }

        string caret = Time.unscaledTime % 1f < 0.5f ? "|" : " ";
        _button.text.text = _label + _buffer.Insert(_caret, caret) + _suffix;
    }

    private bool CanInsertDecimal(char character) =>
        _acceptDecimal && (character == '.' || character == ',') && !_buffer.Contains(".") && !_buffer.Contains(",");

    private void Commit() {
        _writeValue(_buffer);
        ShowValue();
        Mod.Instance.SaveSettings();
    }

    private void OnDisable() {
        if (_editing)
            ShowValue();
    }

    private void ShowValue() {
        _editing = false;
        _button.text.color = _normalColor;
        _button.text.text = _label + _readValue() + _suffix;
    }
}
