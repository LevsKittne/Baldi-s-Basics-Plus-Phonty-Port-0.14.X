using MTM101BaldAPI.AssetTools;
using MTM101BaldAPI.UI;
using PlusLevelStudio;
using PlusLevelStudio.Editor.Tools;
using PlusStudioLevelLoader;
using TMPro;
using UnityEngine;

namespace PhontyPlus;

internal static class LevelStudioSupport {
    private const string PosterAlias = "phonty_rule";

    internal static void Register(Mod mod, NPC phonty) {
        EditorInterface.AddNPCVisual(Mod.NpcName, phonty);
        var loader = LevelLoaderPlugin.Instance;
        if (!loader.npcAliases.ContainsKey(Mod.NpcName))
            loader.npcAliases.Add(Mod.NpcName, phonty);
        if (!loader.posterAliases.ContainsKey(PosterAlias)) {
            var poster = ScriptableObject.CreateInstance<PosterObject>();
            poster.name = "Pri_Phonty";
            poster.baseTexture = mod.Assets.Poster;
            poster.textData = new[] {
                PosterText("Phonty_Pri_2", new IntVector2(144, 98), new IntVector2(96, 128),
                    BaldiFonts.ComicSans12, 12, FontStyles.Normal),
                PosterText("Phonty_Pri_1", new IntVector2(48, 48), new IntVector2(160, 32),
                    BaldiFonts.ComicSans18, 18, FontStyles.Bold)
            };
            loader.posterAliases.Add(PosterAlias, poster);
        }

        var icon = AssetLoader.SpriteFromTexture2D(AssetLoader.TextureFromMod(mod, "Textures", "npc_phonty.png"), 100f);
        EditorInterfaceModes.AddModeCallback((mode, _) => {
            EditorInterfaceModes.AddToolToCategory(mode, "npcs", new PhontyTool(icon));
            if (mode.availableTools.ContainsKey("posters"))
                EditorInterfaceModes.AddToolToCategory(mode, "posters", new PhontyPosterTool());
        });
    }

    private static PosterTextData PosterText(string key, IntVector2 position, IntVector2 size, BaldiFonts font,
        int fontSize, FontStyles style) => new() {
            textKey = key,
            position = position,
            size = size,
            font = font.FontAsset(),
            fontSize = fontSize,
            style = style,
            color = Color.black,
            alignment = TextAlignmentOptions.Center
        };

    private sealed class PhontyTool : NPCTool {
        internal PhontyTool(Sprite icon) : base(Mod.NpcName, icon) { }
        public override string titleKey => "Ed_Tool_Npc_Phonty";
        public override string descKey => "Ed_Tool_Npc_Phonty_Desc";
    }

    private sealed class PhontyPosterTool : PosterTool {
        internal PhontyPosterTool() : base(PosterAlias) { }
        public override string titleKey => "Phonty's Office Poster";
        public override string descKey => titleKey;
    }
}
