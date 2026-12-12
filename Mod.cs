using System;
using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.AssetTools;
using MTM101BaldAPI.ObjectCreation;
using MTM101BaldAPI.OptionsAPI;
using MTM101BaldAPI.Registers;
using MTM101BaldAPI.SaveSystem;
using UnityEngine;

namespace PhontyPlus;

[BepInPlugin(Mod.ModGuid, "Phonty", "4.0.7")]
[BepInDependency("mtm101.rulerp.bbplus.baldidevapi")]
[BepInDependency(Mod.StudioGuid, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Mod : BaseUnityPlugin {
    internal const string ModGuid = "levs_kittne.baldiplus.phonty";
    internal const string StudioGuid = "mtm101.rulerp.baldiplus.levelstudio";
    internal const string NpcName = "Phonty";

    internal static Mod Instance { get; private set; }
    internal PhontySettings Settings { get; private set; }
    internal PhontyAssets Assets { get; private set; }
    internal DeafnessEffect Deafness { get; private set; }

    private void Awake() {
        Instance = this;
        Settings = new PhontySettings(Config);
        Deafness = gameObject.AddComponent<DeafnessEffect>();
        AssetLoader.LocalizationFromFile(Path.Combine(AssetLoader.GetModPath(this), "Lang_En.json"), Language.English);

        new Harmony(ModGuid).CreateClassProcessor(typeof(AudioPatches)).Patch();
        CustomOptionsCore.OnMenuInitialize += PhontyMenu.AddToMainMenu;
        ModdedSaveGame.AddSaveHandler(new PhontySaveGameIO(Info, Settings));
        LoadingEvents.RegisterOnAssetsLoaded(Info, LoadPhonty(), LoadingEventOrder.Pre);
    }

    private IEnumerator LoadPhonty() {
        bool hasStudio = Chainloader.PluginInfos.ContainsKey(StudioGuid);
        yield return hasStudio ? 2 : 1;
        yield return "Loading Phonty...";
        Phonty phonty;
        try {
            Assets = new PhontyAssets(this);
            phonty = new NPCBuilder<Phonty>(Info)
                .SetName(NpcName)
                .SetEnum(NpcName)
                .SetMetaName(NpcName)
                .AddMetaFlag(NPCFlags.Standard)
                .SetPoster(Assets.Poster, "Phonty_Pri_1", "Phonty_Pri_2")
                .AddLooker()
                .SetMinMaxAudioDistance(0, 300)
                .AddSpawnableRoomCategories(RoomCategory.Faculty)
                .Build();

            phonty.PreparePrefab(Assets.Idle);
        } catch (Exception exception) {
            Logger.LogError($"Could not load Phonty: {exception}");
            yield break;
        }

        GeneratorManagement.Register(this, GenerationModType.Addend,
            (title, number, floor) => AddToFloor(phonty, title, number, floor));
        if (hasStudio) {
            yield return "Registering Phonty with Level Studio...";
            try {
                LevelStudioSupport.Register(this, phonty);
            } catch (Exception exception) {
                Logger.LogWarning($"Could not register Phonty with Level Studio: {exception}");
            }
        }
    }

    private void AddToFloor(NPC phonty, string title, int floorNumber, SceneObject floor) {
        bool endless = title == "END";
        int firstFloorNumber = Settings.FirstSpawnFloor.Value - 1;
        if (!endless && (!title.StartsWith("F", StringComparison.Ordinal) || floorNumber < firstFloorNumber))
            return;

        floor.MarkAsNeverUnload();
        if (!Settings.GuaranteeSpawn.Value) {
            floor.potentialNPCs.Add(new WeightedNPC { selection = phonty, weight = 75 });
        } else if (endless || floorNumber == firstFloorNumber) {
            floor.forcedNpcs = floor.forcedNpcs.AddToArray(phonty);
            floor.additionalNPCs = Mathf.Max(0, floor.additionalNPCs - 1);
        }
    }

    internal void SaveSettings() {
        Config.Save();
        if (ModdedFileManager.Instance != null)
            ModdedFileManager.Instance.RegenerateTags();
    }

    internal void Warn(string message) => Logger.LogWarning(message);
}
