using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.AssetTools;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;

namespace PhontyPlus;

internal sealed class PhontyAssets {
    private const float SpriteScale = 26f;

    internal Texture2D Poster { get; }
    internal Sprite Idle { get; }
    internal Sprite DeafIcon { get; }
    internal Sprite[] EmergeFrames { get; }
    internal Sprite[] ChaseFrames { get; }
    internal SoundObject[] Records { get; }
    internal SoundObject Intro { get; }
    internal SoundObject ChaseLoop { get; }
    internal SoundObject Shockwave { get; }
    internal SoundObject WindUp { get; }
    internal TMP_Text CounterPrefab { get; private set; }
    internal NoLateIcon MapIconPrefab { get; private set; }
    internal AudioMixer Mixer { get; private set; }

    private bool _presentationLoaded;

    internal PhontyAssets(Mod mod) {
        Texture2D Texture(string file) => AssetLoader.TextureFromMod(mod, "Textures", file);
        Sprite[] Sheet(string file, int rows) =>
            AssetLoader.SpritesFromSpritesheet(4, rows, SpriteScale, new Vector2(0.5f, 0.5f), Texture(file));
        SoundObject Sound(string file, string key, SoundType type, Color color) =>
            ObjectCreators.CreateSoundObject(AssetLoader.AudioClipFromMod(mod, "Audio", file), key, type, color);

        Poster = Texture("pri_phonty.png");
        Idle = AssetLoader.SpriteFromTexture2D(Texture("Phonty_Idle.png"), SpriteScale);
        var iconPath = Path.Combine(AssetLoader.GetModPath(mod), "Textures", "Player_Deaf_Icon.png");
        DeafIcon = File.Exists(iconPath)
            ? AssetLoader.SpriteFromTexture2D(Texture("Player_Deaf_Icon.png"), 50f)
            : Idle;
        EmergeFrames = Sheet("Phonty_Emerge0.png", 4)
            .Concat(Sheet("Phonty_Emerge1.png", 4))
            .Concat(Sheet("Phonty_Emerge2.png", 2).Take(6)).ToArray();
        ChaseFrames = Sheet("Phonty_Chase0.png", 4).Concat(Sheet("Phonty_Chase1.png", 1)).ToArray();
        Intro = Sound("PhontyIntro.ogg", "Phonty_Vfx_Intro", SoundType.Voice, Color.yellow);
        ChaseLoop = Sound("PhontyAngry.ogg", "Phonty_Vfx_Angry", SoundType.Voice, Color.yellow);
        Shockwave = Sound("PhontyShot.ogg", "Phonty_Sfx_Shot", SoundType.Effect, Color.yellow);
        WindUp = Sound("ClockWind.wav", "Vfx_Phonty_Wind", SoundType.Effect, Color.white);
        WindUp.subtitle = false;
        Records = Directory.EnumerateFiles(Path.Combine(AssetLoader.GetModPath(mod), "Audio", "Records"))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(path => ObjectCreators.CreateSoundObject(
                AssetLoader.AudioClipFromFile(path), "Phonty_Vfx_Record", SoundType.Voice, Color.yellow))
            .ToArray();
    }

    internal void LoadPresentation(Mod mod) {
        if (_presentationLoaded)
            return;

        _presentationLoaded = true;
        var machine = Resources.FindObjectsOfTypeAll<MathMachine>().FirstOrDefault(obj => obj.name == "MathMachine");
        CounterPrefab = machine != null ? Traverse.Create(machine).Field<TMP_Text>("totalTmp").Value : null;
        if (CounterPrefab == null)
            mod.Warn("Phonty's countdown display could not find the Math Machine text.");

        MapIconPrefab = Resources.FindObjectsOfTypeAll<NoLateIcon>()
            .FirstOrDefault(icon => icon.name == "MapIcon" && icon.GetInstanceID() >= 0);
        if (MapIconPrefab == null)
            mod.Warn("Phonty could not find the countdown map icon.");

        var library = Resources.FindObjectsOfTypeAll<SilenceRoomFunction>()
            .FirstOrDefault(room => room.name == "LibraryRoomFunction" && room.GetInstanceID() >= 0);
        Mixer = library != null ? Traverse.Create(library).Field<AudioMixer>("mixer").Value : null;
        if (Mixer == null)
            mod.Warn("Phonty could not find the library audio mixer.");
    }
}
