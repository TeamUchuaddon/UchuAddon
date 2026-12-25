using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Virial.Media;

namespace Hori.Scripts.Core.HelpColumn;

[NebulaPreprocess(PreprocessPhase.PostLoadAddons)]
public class TeamChatColumn
{
    static TeamChatColumn()
    {
        NebulaAPI.KnowledgeBase.RegisterHelpColumn("uchu.teamChat", new TranslateTextComponent("help.uchu.teamChat"), new TeamChatColumnDocument());
    }
}

public class TeamChatColumnDocument : IDocument
{
    // チームチャット一覧　翻訳キーになる。
    string[] TeamChats = ["impostor", "jackal", "scarlet", "spectre", "lover", "trilemma", "twin"];

    static private readonly Regex RoleTag = new(@"%ROLE:([A-Za-z0-9_]+)%");
    static private readonly Regex RichTextTag = new(@"<[^>]*>");

    private static string GetTranslationKey(string chat) => $"uchu.helpColumn.teamChat.{chat}";
    private static string GetPieceId(int index) => $"teamChat.{index}";

    /// <summary>
    /// 検索用のテキストに変換します。
    /// </summary>
    private static string ToSearchText(string rawText)
    {
        rawText = RoleTag.Replace(rawText, m => NebulaAPI.Assignables.AllAssignables.FirstOrDefault(a => string.Equals(a.InternalName, m.Groups[1].Value, StringComparison.OrdinalIgnoreCase))?.DisplayName ?? m.Value);
        return RichTextTag.Replace(rawText, " ");
    }
    /*
    /// <summary>
    /// チャット項目のウィジェットを生成します。
    /// </summary>
    private static GUIWidget BuildChatWidget(string chat)
    {
        string name = Language.Translate(GetTranslationKey(chat));
        string detail = Language.Translate($"{GetTranslationKey(chat)}.detail");

        return NebulaAPI.GUI.VerticalHolder(GUIAlignment.Left, [NebulaAPI.GUI.RawText( GUIAlignment.Left, NebulaAPI.GUI.GetAttribute(AttributeAsset.DocumentSubtitle2), name),
        NebulaAPI.GUI.LinkedText(GUIAlignment.Left, NebulaAPI.GUI.GetAttribute(AttributeAsset.DocumentStandard), detail)]);
    }
    */

    private static GUIWidget BuildChatWidget(string chat)
    {
        string name = Language.Translate(GetTranslationKey(chat));
        string detail = Language.Translate($"{GetTranslationKey(chat)}.detail");

        return  NebulaAPI.GUI.BorderFrame(GUIAlignment.Left, NebulaAPI.GUI.VerticalHolder(GUIAlignment.Left, [
            NebulaAPI.GUI.RawText(GUIAlignment.Left, NebulaAPI.GUI.GetAttribute(AttributeAsset.DocumentSubtitle2), name),
            NebulaAPI.GUI.LinkedText(GUIAlignment.Left, NebulaAPI.GUI.GetAttribute(AttributeAsset.DocumentStandard), detail)], 6.2f), new Virial.Color(0.85f, 0.85f, 0.85f));
    }

    public IEnumerable<DocumentPiece> Pieces => TeamChats.Select((chat, index) =>
    {
        string name = Language.Translate($"uchu.helpColumn.teamChat.{chat}");
        string detail = Language.Translate($"uchu.helpColumn.teamChat.{chat}.detail");

        return new DocumentPiece(GetPieceId(index), [name, ToSearchText(detail)], () => BuildChatWidget(chat), this);
    });

    public Image? Illustlation => AddonConfigurationTags.AddonTagSprite;

    public GUIWidget? Build(Artifact<GUIScreen>? target)
    {
        return NebulaAPI.GUI.VerticalHolder(GUIAlignment.Left, 
        [
            NebulaAPI.GUI.RawText(GUIAlignment.Left, NebulaAPI.GUI.GetAttribute(AttributeAsset.DocumentTitle), Language.Translate("uchu.helpColumn.teamChat.title")),
            NebulaAPI.GUI.VerticalMargin(0.15f),
            NebulaAPI.GUI.RawText(GUIAlignment.Left, NebulaAPI.GUI.GetAttribute(AttributeAsset.DocumentStandard), Language.Translate("uchu.helpColumn.teamChat.intro")),
            NebulaAPI.GUI.VerticalMargin(0.15f),
            ..TeamChats.SelectMany((chat, index) => new GUIWidget[]
            {
                BuildChatWidget(chat).MarkCenterIf(GetPieceId(index)),
                NebulaAPI.GUI.VerticalMargin(0.1f)
            })
        ]);
    }
}