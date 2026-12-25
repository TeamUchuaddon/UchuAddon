using Hori.ChatStyle;
using Nebula;
using Nebula.Modules;
using Nebula.Modules.Cosmetics;
using Nebula.Player;
using Nebula.Roles;
using Nebula.Roles.Crewmate;
using Nebula.Roles.Impostor;
using Nebula.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Virial.Attributes;
using Virial.Media;
using Virial.Runtime;
using Color = UnityEngine.Color;

namespace Hori.Core.TeamChat;


public class TeamChat
{
    public string TranslationKey { get; }

    public string Id { get; }
    public Predicate<GamePlayer> CanUse { get; internal set; }

    public Predicate<GamePlayer>? CanWatch { get; internal set; }
    public Predicate<GamePlayer>? CanWatchAnonymous { get; internal set; }


    public DefinedAssignable? Role { get; }
    
    public Image Icon { get; }

    public Color? Color { get; }

    public TeamChat(
        string translationKey,
        string id,
        Predicate<GamePlayer> predicate,
        DefinedAssignable role,
        Predicate<GamePlayer>? canWatch = null,
        Predicate<GamePlayer>? canWatchAnonymous = null

        )
    {
        TranslationKey = translationKey;
        Id = id;
        CanUse = predicate;
        CanWatch = canWatch;
        CanWatchAnonymous = canWatchAnonymous;
        Role = role;
        Icon = role.GetRoleIcon()!;//あとでチャットのデフォルトアイコンを追加
        Color = role.Color.ToUnityColor();

        ModSingleton<TeamChatManager>.Instance.Register(this);
    }

    public TeamChat(
        string translationKey,
        string id,
        Predicate<GamePlayer> predicate,
        Image? icon,
        Color? color = null,
        Predicate<GamePlayer>? canWatch = null,
        Predicate<GamePlayer>? canWatchAnonymous = null
        )
    {
        TranslationKey = translationKey;
        Id = id;
        CanUse = predicate;
        CanWatch = canWatch;
        CanWatchAnonymous = canWatchAnonymous;
        Icon = icon!;//あとでチャットのデフォルトアイコンを追加
        Color = color;

        ModSingleton<TeamChatManager>.Instance.Register(this);
    }

    public bool IsUseableChat(GamePlayer player) => CanUse(player) && !(CanWatchAnonymous?.Invoke(player) ?? false);
    public bool IsReadonlyChat(GamePlayer player) => (CanWatch?.Invoke(player) ?? false) && !CanUse(player) && !(CanWatchAnonymous?.Invoke(player) ?? false);
    public bool IsUseableAnonymousChat(GamePlayer player) => CanUse(player) && (CanWatchAnonymous?.Invoke(player) ?? false);
    public bool IsReadonlyAnonymousChat(GamePlayer player) => !CanUse(player) && (CanWatchAnonymous?.Invoke(player) ?? false);

    public string DisplayName => Language.Translate(TranslationKey);
}



[NebulaPreprocess(PreprocessPhase.PostRoles)]
public class TeamChatManager : AbstractModule<Virial.Game.Game>, IGameOperator
{
    static TeamChatManager()
    {
        DIManager.Instance.RegisterModule(() => new TeamChatManager());
    }
    public TeamChatManager()
    {
        ModSingleton<TeamChatManager>.Instance = this;
        this.RegisterPermanently();
    }

    private List<TeamChat> allChats = [];
    public TeamChat CurrentChat { get; private set; } = null!;


    public void Register(TeamChat chat) => allChats.Add(chat);

    public void ReleaseAll() => allChats.Clear();

    public void ReleaseById(string id) => allChats.RemoveAll(c => c.Id == id);

    SpriteRenderer? teamChatIcon = null;

    PassiveButton chatIconButton = null!;
    BoxCollider2D chatIconCollider = null!;


    public TeamChat? GetById(string id) => allChats.FirstOrDefault(c => c.Id == id);
    public IEnumerable<TeamChat> GetAvailable(GamePlayer player)
        => allChats.Where(c => c.CanUse(player));

    public IEnumerable<TeamChat> GetAvailableForWatch(GamePlayer player)
        => allChats.Where(c => c.CanWatch?.Invoke(player) ?? false);

    public IEnumerable<TeamChat> GetAvailableForWatchAnonymous(GamePlayer player)
        => allChats.Where(c => c.CanWatchAnonymous?.Invoke(player) ?? false);


    public void SetCurrentChat(TeamChat chat)
    {
            CurrentChat = chat;
            if (teamChatIcon == null)
            {
                teamChatIcon = UnityHelper.CreateObject<SpriteRenderer>("TeamChatIcon", HudManager.Instance.Chat.freeChatField.transform, new(-3.1f, 0.3f, -100f), out var obj, null);
                obj.transform.localScale = new UnityEngine.Vector3(0.25f, 0.25f, 1f);
                chatIconButton = obj.SetUpButton(false, teamChatIcon);
                chatIconCollider = obj.AddComponent<BoxCollider2D>();
                chatIconCollider.isTrigger = true;
                chatIconButton.OnMouseOut.AddListener(() =>
                {
                    NebulaManager.Instance.HideHelpWidgetIf(chatIconButton);
                    teamChatIcon.color = new(1f, 1f, 1f, 1f);
                });
            }

            if (chat != null && chat != GetById("global"))
            {
                HudManager.Instance.Chat.backgroundImage.color = new(chat.Color?.r ?? 1f, chat.Color?.g ?? 1f, chat.Color?.b ?? 1f, 1f);

                teamChatIcon.sprite = chat.Icon.GetSprite();
                teamChatIcon.material = chat.Role != null ? Nebula.Roles.RoleIcon.GetRoleIconMaterial(chat.Role, 0.5f) : null;

                chatIconCollider.size = teamChatIcon.sprite.bounds.size;

                chatIconButton.OnMouseOver.RemoveAllListeners();

                chatIconButton.OnMouseOver.AddListener(() =>
                {
                    VanillaAsset.PlayHoverSE();
                    teamChatIcon.color = new(0.8f, 0.8f, 0.8f, 1f);
                    NebulaManager.Instance.SetHelpWidget(chatIconButton, NebulaAPI.GUI.VerticalHolder(GUIAlignment.Center, ModSingleton<TeamChatManager>.Instance.GetChatInfo(chat)));
                });
            }
            else
            {
                HudManager.Instance.Chat.backgroundImage.color = new(1f, 1f, 1f, 1f);

                teamChatIcon.sprite = null;
                teamChatIcon.material = null;
                chatIconButton.OnMouseOver.RemoveAllListeners();
            }
    }

    public IEnumerable<GUIWidget> GetChatInfo(TeamChat chat)
    {
        yield return NebulaAPI.GUI.RawText(GUIAlignment.Left, AttributeAsset.DocumentSubtitle2, chat.Color == null ? chat.DisplayName : chat.DisplayName.Color(chat.Color.Value));
        if (chat.IsReadonlyChat(GamePlayer.LocalPlayer!))
        {
            yield return NebulaAPI.GUI.LocalizedText(GUIAlignment.Left, AttributeAsset.DocumentBold, "teamchat.readonly");
        }
        if (chat.IsUseableAnonymousChat(GamePlayer.LocalPlayer!))
        {
            yield return NebulaAPI.GUI.LocalizedText(GUIAlignment.Left, AttributeAsset.DocumentBold, "teamchat.anonymous");
            yield break;
        }

        if (chat.IsReadonlyAnonymousChat(GamePlayer.LocalPlayer!))
        {
            yield return NebulaAPI.GUI.LocalizedText(GUIAlignment.Left, AttributeAsset.DocumentBold, "teamchat.readonly_anonymous");
            yield break;
        }
        yield return NebulaAPI.GUI.LocalizedText(GUIAlignment.Left, AttributeAsset.DocumentBold, "teamchat.availablemembers");
        foreach (var player in GamePlayer.AllPlayers.Where(p => chat.IsUseableChat(p) || chat.IsUseableAnonymousChat(p)))
        {
            yield return NebulaAPI.GUI.RawText(GUIAlignment.Left, AttributeAsset.DocumentStandard, player.ColoredName + 
                (chat.IsUseableAnonymousChat(player) ? $" - {Language.Translate("teamchat.anonymous")}" : ""));
        }
    }

    public static BoolConfiguration EnableImpostorChatOption = NebulaAPI.Configurations.Configuration("options.chats.enableImpostorChat", false);
    public static BoolConfiguration EnableJackalChatOption = NebulaAPI.Configurations.Configuration("options.chats.enableJackalChat", false);
    public static BoolConfiguration EnableTwinChatOption = NebulaAPI.Configurations.Configuration("options.chats.enableTwinChat", false);
    public static BoolConfiguration EnableSpectreChatOption = NebulaAPI.Configurations.Configuration("options.chats.enableSpectreChat", false);
    public static BoolConfiguration EnableScarletChatOption = NebulaAPI.Configurations.Configuration("options.chats.enableScarletChat", false);
    public static BoolConfiguration EnableLoverChatOption = NebulaAPI.Configurations.Configuration("options.chats.enableLoverChat", false);
    public static BoolConfiguration EnableTrilemmaChatOption = NebulaAPI.Configurations.Configuration("options.chats.enableTrilemmaChat", false);
    public static BoolConfiguration EnableMadmateImpostorChatOption = NebulaAPI.Configurations.Configuration("options.chats.impostorChat.enableMadmateImpostorChat", false, () => EnableImpostorChatOption);
    public static BoolConfiguration CanTalkMadmateImpostorChatOption = NebulaAPI.Configurations.Configuration("options.chats.impostorChat.canTalkMadmateImpostorChat", false, () => EnableMadmateImpostorChatOption);
    public static BoolConfiguration NeedTaskMadmateImpostorChatOption = NebulaAPI.Configurations.Configuration("options.chats.impostorChat.needTaskMadmateImpostorChat", false, () => EnableMadmateImpostorChatOption);
    public static FloatConfiguration TaskAmountMadmateImpostorChatOption = NebulaAPI.Configurations.Configuration("options.chats.impostorChat.taskAmountMadmateImpostorChat", (12.5f, 100f, 12.5f), 50f, FloatConfigurationDecorator.Percentage, () => NeedTaskMadmateImpostorChatOption);
    static IConfigurationHolder ChatOptions = NebulaAPI.Configurations.Holder("options.chats", [ConfigurationTab.Settings], [Virial.Game.GameModes.Standard, Virial.Game.GameModes.FreePlay]).AppendConfigurations([EnableImpostorChatOption, EnableJackalChatOption, EnableTwinChatOption, EnableSpectreChatOption, EnableScarletChatOption, EnableLoverChatOption, EnableTrilemmaChatOption, new GroupConfiguration("options.chats.impostorChat", [EnableMadmateImpostorChatOption, CanTalkMadmateImpostorChatOption, NeedTaskMadmateImpostorChatOption, TaskAmountMadmateImpostorChatOption], Palette.ImpostorRed, () => EnableImpostorChatOption), ChatStyleConfigurations.ChatStyle, Group("options.uchu.group.chatStyle", ChatStyleConfigurations.Preview)]);
    static private GroupConfiguration Group(string id, params IEnumerable<IConfiguration> configurations) => new GroupConfiguration(id, configurations, GroupConfigurationColor.Gray);

    void OnGameStart(GameStartEvent ev)
    {
        new TeamChat("teamchat.global", "global", _ => true, Crewmate.MyRole);
        if (EnableImpostorChatOption)
        {
            var chat = new TeamChat("teamchat.impostor", "impostor", player => player.IsImpostor, Impostor.MyRole);
            if (NebulaGameManager.Instance!.AllPlayerInfo.Any(p => p.Role.Role == Spy.MyRole))
            {
                var originalCanWatch = chat.CanWatch;
                var originalCanWatchAnonymous = chat.CanWatchAnonymous;
                chat.CanWatch = player => (originalCanWatch?.Invoke(player) ?? false) || player.Role.Role == Spy.MyRole;
                chat.CanWatchAnonymous = player => (originalCanWatchAnonymous?.Invoke(player) ?? false) || player.Role.Role == Spy.MyRole || player.IsImpostor;
            }
            if (EnableMadmateImpostorChatOption)
            {
                var originalCanWatch = chat.CanWatch;
                var originalCanUse = chat.CanUse;
                if (NeedTaskMadmateImpostorChatOption)
                {
                    chat.CanWatch = player => (originalCanWatch?.Invoke(player) ?? false) || (player.IsMadmate && player.Tasks.IsCompletedTotalTasks);
                    if (CanTalkMadmateImpostorChatOption) chat.CanUse = player => originalCanUse(player) || (player.Tasks.CurrentTasks == 0 ? false :player.IsMadmate && player.Tasks.CurrentCompleted / player.Tasks.CurrentTasks >= TaskAmountMadmateImpostorChatOption / 100);
                }
                else
                {
                    chat.CanWatch = player => (originalCanWatch?.Invoke(player) ?? false) || player.IsMadmate;
                    if (CanTalkMadmateImpostorChatOption) chat.CanUse = player => (originalCanUse?.Invoke(player) ?? false) || player.IsMadmate;
                }
            }
        }
    }

    void OnRoleSet(PlayerRoleSetEvent ev)
    {
        if (ev.Role != Spy.MyRole || !EnableImpostorChatOption) return;
        var chat = GetById("impostor");
        if (chat == null) return;
        chat.CanWatch = player => (chat.CanWatch?.Invoke(player) ?? false) || player.Role.Role == Spy.MyRole;
        chat.CanWatchAnonymous = player => (chat.CanWatchAnonymous?.Invoke(player) ?? false) || player.Role.Role == Spy.MyRole || player.IsImpostor;
    }

    void OnMeetingStart(MeetingStartEvent ev)
    {
        SetCurrentChat(GetById("global")!);
    }

    void OnGameEnd(GameEndEvent ev)
    {
        ReleaseAll();
        SetCurrentChat(null!);
    }
}