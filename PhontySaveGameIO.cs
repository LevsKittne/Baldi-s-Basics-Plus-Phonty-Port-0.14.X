using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using MTM101BaldAPI.SaveSystem;

namespace PhontyPlus;

internal sealed class PhontySettings {
    internal const int MaxSpawnFloor = 3;

    internal ConfigEntry<bool> NonLethal { get; }
    internal ConfigEntry<float> DeafTime { get; }
    internal ConfigEntry<int> WindUpTime { get; }
    internal ConfigEntry<float> ChaseSpeed { get; }
    internal ConfigEntry<bool> GuaranteeSpawn { get; }
    internal ConfigEntry<int> FirstSpawnFloor { get; }

    internal PhontySettings(ConfigFile config) {
        const string section = "Phonty";
        NonLethal = config.Bind(section, "NonLethal", false, "Deafen the player when Phonty catches them.");
        DeafTime = config.Bind(section, "DeafTime", 20f, "Duration of the deafness effect in seconds.");
        WindUpTime = config.Bind(section, "WindUpTime", 180, "Seconds before Phonty becomes angry.");
        ChaseSpeed = config.Bind(section, "ChaseSpeed", 20f, "Phonty's maximum chase speed.");
        GuaranteeSpawn = config.Bind(section, "GuaranteeSpawn", false, "Force Phonty to spawn on the selected floor and in Endless Mode.");
        FirstSpawnFloor = config.Bind(section, "FirstSpawnFloor", 1, new ConfigDescription(
            "First floor where Phonty can appear in Hide & Seek. Restart the game to apply.",
            new AcceptableValueRange<int>(1, MaxSpawnFloor)));
    }
}

internal sealed class PhontySaveGameIO : ModdedSaveGameIOBinary {
    private readonly PhontySettings _settings;

    public override PluginInfo pluginInfo { get; }

    internal PhontySaveGameIO(PluginInfo info, PhontySettings settings) {
        pluginInfo = info;
        _settings = settings;
    }

    public override void Load(BinaryReader reader) => reader.ReadByte();
    public override void Save(BinaryWriter writer) => writer.Write((byte)0);
    public override void Reset() { }

    public override string[] GenerateTags() {
        var tags = new[] {
            _settings.NonLethal.Value.ToString(),
            _settings.WindUpTime.Value.ToString(CultureInfo.InvariantCulture),
            _settings.GuaranteeSpawn.Value.ToString()
        };
        int firstFloor = _settings.FirstSpawnFloor.Value;
        return firstFloor == 1 ? tags : tags.Append(firstFloor.ToString(CultureInfo.InvariantCulture)).ToArray();
    }

    public override string DisplayTags(string[] tags) {
        if (tags.Length != 3 && tags.Length != 4)
            return "Invalid";

        string firstFloor = tags.Length == 4 ? tags[3] : "1";
        return $"Non-Lethal: {tags[0]}\nWind-up Time: {tags[1]}s\nGuarantee Spawn: {tags[2]}\nFirst Spawn Floor: F{firstFloor}";
    }
}
