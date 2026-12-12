using System;
using System.Globalization;
using BepInEx.Configuration;
using HarmonyLib;
using MTM101BaldAPI.OptionsAPI;
using MTM101BaldAPI.UI;
using TMPro;
using UnityEngine;

namespace PhontyPlus;

public sealed class PhontyMenu : CustomOptionsCategory {
    internal static void AddToMainMenu(OptionsMenu optionsMenu, CustomOptionsHandler handler) {
        if (BaseGameManager.Instance == null)
            handler.AddCategory<PhontyMenu>("Phonty Phonograph");
    }

    public override void Build() {
        var settings = Mod.Instance.Settings;
        AddToggle("NonLethal", "Non-Lethal", settings.NonLethal, new Vector2(60f, 70f),
            "If enabled, Phonty deafens the player instead of ending the game.");

        AddNumber("DeafTimeBtn", "Deaf Time: ", "s", 30f, "Deafness duration in seconds (1–3600). Default: 20.",
            () => settings.DeafTime.Value.ToString(CultureInfo.CurrentCulture),
            text => ReadDecimal(text, settings.DeafTime, 3600f), acceptDecimal: true);

        AddNumber("WindUpTimeBtn", "Wind Up: ", "s", -10f, "Wind-up time in seconds (1–3600). Default: 180.",
            () => settings.WindUpTime.Value.ToString(CultureInfo.InvariantCulture),
            text => ReadInteger(text, settings.WindUpTime));

        AddNumber("ChaseSpeedBtn", "Speed: ", "", -50f, "Chase speed (1–1000). Default: 20.",
            () => settings.ChaseSpeed.Value.ToString(CultureInfo.CurrentCulture),
            text => ReadDecimal(text, settings.ChaseSpeed, 1000f), acceptDecimal: true);

        AddToggle("GuaranteeSpawn", "Guarantee Spawn", settings.GuaranteeSpawn, new Vector2(90f, -90f),
            "Force Phonty to spawn on the selected floor and in Endless Mode. Restart the game to apply.");

        string FloorLabel() => $"First Spawn Floor: F{settings.FirstSpawnFloor.Value}";
        var floorButton = CreateTextButton(() => { }, "FirstSpawnFloor", FloorLabel(), new Vector3(0f, -130f, 0f),
            BaldiFonts.ComicSans24, TextAlignmentOptions.Center, new Vector2(400f, 40f), Color.black);
        floorButton.OnPress.AddListener(() => {
            settings.FirstSpawnFloor.Value = settings.FirstSpawnFloor.Value % PhontySettings.MaxSpawnFloor + 1;
            floorButton.text.text = FloorLabel();
            Mod.Instance.SaveSettings();
        });
        AddTooltip(floorButton, "Choose the first floor where Phonty can appear. Restart the game to apply.");
    }

    private void AddToggle(string name, string label, ConfigEntry<bool> setting, Vector2 position, string tooltip) {
        var toggle = CreateToggle(name, label, setting.Value, position, 300f);
        AddTooltip(toggle, tooltip);
        var button = Traverse.Create(toggle).Field<GameObject>("hotspot").Value.GetComponent<StandardMenuButton>();
        button.OnPress.AddListener(() => {
            setting.Value = toggle.Value;
            Mod.Instance.SaveSettings();
        });
    }

    private void AddNumber(string name, string label, string suffix, float y, string tooltip,
        Func<string> readValue, Action<string> writeValue, bool acceptDecimal = false) {
        var button = CreateTextButton(() => { }, name, "", new Vector3(0f, y, 0f), BaldiFonts.ComicSans24,
            TextAlignmentOptions.Center, new Vector2(400f, 40f), Color.black);
        button.gameObject.AddComponent<NumericOptionEditor>()
            .Bind(button, label, suffix, readValue, writeValue, acceptDecimal);
        AddTooltip(button, tooltip);
    }

    private static void ReadDecimal(string text, ConfigEntry<float> setting, float max) {
        if (text.Length == 0)
            text = "1";
        if (float.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float value))
            setting.Value = Mathf.Clamp(value, 1f, max);
    }

    private static void ReadInteger(string text, ConfigEntry<int> setting) {
        if (text.Length == 0)
            text = "1";
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
            setting.Value = Mathf.Clamp(value, 1, 3600);
    }
}
