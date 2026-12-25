using Nebula.Modules;
using Nebula.Modules.Cosmetics;
using Nebula.Modules.GUIWidget;
using Virial.Media;

namespace Hori.Core.TeamChat;

[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
public static class SendChatPatch
{
    static bool Prefix(ChatController __instance)
    {

        if (__instance.freeChatField.textArea.text.IsNullOrWhiteSpace())
        {
            return false;
        }

        var currentChat = ModSingleton<TeamChatManager>.Instance.CurrentChat;

        if (currentChat == ModSingleton<TeamChatManager>.Instance.GetById("global") || currentChat == null) return true;

        if (!currentChat.CanUse(GamePlayer.LocalPlayer!))
        {
            __instance.AddChatWarning(Language.Translate("teamchat.permissonwarning"));
            __instance.freeChatField.Clear();
            return false;
        }

        RpcAddTeamChat.Invoke((GamePlayer.LocalPlayer!, __instance.freeChatField.textArea.text + $"@{currentChat.Id}", currentChat.Id));
        __instance.freeChatField.Clear();
        return false;
    }

    static RemoteProcess<(GamePlayer sender, string text, string chatId)> RpcAddTeamChat = new ("AddTeamChat", (message, _) =>
    {
        var chat = ModSingleton<TeamChatManager>.Instance.GetById(message.chatId);
        if (chat == null) return;
        if (chat.CanUse(GamePlayer.LocalPlayer!) || chat.IsReadonlyChat(GamePlayer.LocalPlayer!) || chat.IsReadonlyAnonymousChat(GamePlayer.LocalPlayer!)) HudManager.Instance.Chat.AddChat(message.sender.VanillaPlayer, message.text);
    });
}

[HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetText))]
public static class ChatBubblePatch
{
    static void Postfix(ChatBubble __instance, ref string chatText)
    {
        var iconOld = __instance.transform.Find("Icon");

        if (iconOld != null) GameObject.Destroy(iconOld.gameObject);


        if (chatText.Contains("@"))
        {
            var parts = chatText.Split('@');
            if (parts.Length == 2)
            {
                var sender = GamePlayer.GetPlayer(__instance.playerInfo.PlayerId)!;
                var chatId = parts[1];
                var chat = ModSingleton<TeamChatManager>.Instance.GetById(chatId);
                if (chat != null && chatId != "global")
                {
                    __instance.SetText(parts[0]);

                    if ((chat.CanWatchAnonymous?.Invoke(GamePlayer.LocalPlayer!) ?? false) && sender != GamePlayer.LocalPlayer!)
                    {
                        __instance.SetName("???", sender.IsDead, false, Palette.White);
                        __instance.playerInfo = null;
                        __instance.ColorBlindName.text = "";
                        __instance.Player.UpdateFromPlayerOutfit(new NetworkedPlayerInfo.PlayerOutfit()
                        {
                            PlayerName = "???",
                            ColorId = NebulaPlayerTab.CamouflageColorId,
                            HatId = CosmeticsLayer.EMPTY_HAT_ID,
                            SkinId = CosmeticsLayer.EMPTY_SKIN_ID,
                            VisorId = CosmeticsLayer.EMPTY_VISOR_ID,
                            PetId = CosmeticsLayer.EMPTY_PET_ID
                        }, PlayerMaterial.MaskType.ScrollingUI, sender.IsDead, false);
                        __instance.votedMark.gameObject.SetActive(false);
                    }

                    if (chat.Color != null) __instance.Background.color = new(chat.Color.Value.r, chat.Color.Value.g, chat.Color.Value.b, sender.IsDead ? 0.5f : 1f);


                    var icon = UnityHelper.CreateObject<SpriteRenderer>("Icon", __instance.transform, new(sender == GamePlayer.LocalPlayer! ? -0.3f : 5.1f, 0.4f, -100f), out var obj, null);
                    icon.sprite = chat.Icon.GetSprite();
                    icon.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                    if (chat.Role != null) icon.material = Nebula.Roles.RoleIcon.GetRoleIconMaterial(chat.Role, 0.5f);
                    obj.transform.localScale = new UnityEngine.Vector3(0.25f, 0.25f, 1f);
                    var button = obj.SetUpButton(false, icon, null, new(0.8f, 0.8f, 0.8f));
                    var collider = obj.AddComponent<BoxCollider2D>();
                    collider.size = icon.sprite.bounds.size;
                    collider.isTrigger = true;

                    button.OnMouseOver.AddListener(() =>
                    {
                        VanillaAsset.PlayHoverSE();
                        NebulaManager.Instance.SetHelpWidget(button, NebulaAPI.GUI.VerticalHolder(GUIAlignment.Center, ModSingleton<TeamChatManager>.Instance.GetChatInfo(chat)));
                    });

                    button.OnMouseOut.AddListener(() => NebulaManager.Instance.HideHelpWidgetIf(button));

                }                
            }
        }
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.Awake))]
public static class ChangeTeamChatButtonPatch
{
    static bool shouldHide = false;

    static void Postfix(ChatController __instance)
    {
        var keyboardButton = __instance.openKeyboardButton;
        var teamChatButton = GameObject.Instantiate(keyboardButton, keyboardButton.transform.parent).GetComponent<PassiveButton>();
        teamChatButton.transform.localPosition = new UnityEngine.Vector3(3.46f, -0.682f, 45f);
        teamChatButton.transform.Find("OpenKeyboardIcon").GetComponent<SpriteRenderer>().sprite = NebulaAPI.AddonAsset.GetResource("TeamChatButton.png")!.AsImage(100f)!.GetSprite();
        keyboardButton.transform.parent.Find("BanMenuButton").localPosition += new UnityEngine.Vector3(0f, 0.697f, 0f);
        teamChatButton.OnClick.RemoveAllListeners();
        teamChatButton.OnClick.AddListener(new Action(() =>
        {

            if (HudManager.Instance.transform.Find("RingMenu") != null)
            {
                shouldHide = true;
                return;
            }

            shouldHide = false;

            VanillaAsset.PlaySelectSE();

            IEnumerable<TeamChat> availableChats = ModSingleton<TeamChatManager>.Instance.GetAvailable(GamePlayer.LocalPlayer!).Union(ModSingleton<TeamChatManager>.Instance.GetAvailableForWatch(GamePlayer.LocalPlayer!).Union(ModSingleton<TeamChatManager>.Instance.GetAvailableForWatchAnonymous(GamePlayer.LocalPlayer!)));

            if (availableChats.Count() == 1)
            {
                if (ModSingleton<TeamChatManager>.Instance.CurrentChat == ModSingleton<TeamChatManager>.Instance.GetById("global"))
                {
                    DebugScreen.Push("有効なチャットがありません", 2f);
                    return;
                }
                else
                {
                    ModSingleton<TeamChatManager>.Instance.SetCurrentChat(ModSingleton<TeamChatManager>.Instance.GetById("global")!);
                    return;
                }
            }
            else if (availableChats.Count() == 2)
            {
                ModSingleton<TeamChatManager>.Instance.SetCurrentChat(availableChats.First(c => c != ModSingleton<TeamChatManager>.Instance.CurrentChat));
                return;
            }

            NebulaManager.Instance.ShowRingMenu(
                availableChats.Select(c => new RingMenu.RingMenuElement(c.Role == null ? new NoSGUIImage(GUIAlignment.Center, c.Icon, new(0.7f, 0.7f)) : NebulaAPI.GUI.RoleIcon(GUIAlignment.Center, c.Role, 0.5f, new(0.7f, 0.7f)),
                () => { 
                    ModSingleton<TeamChatManager>.Instance.SetCurrentChat(c);
                }, NebulaAPI.GUI.VerticalHolder(GUIAlignment.Center, ModSingleton<TeamChatManager>.Instance.GetChatInfo(c)))).ToArray(),
                () => __instance.IsOpenOrOpening && !shouldHide, () => DebugScreen.Push("有効なチャットがありません", 3f));

            
        }));
    }

}


[HarmonyPatch]
public static class JackalOnActivatedPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(
            typeof(Jackal.Instance),
            typeof(RuntimeAssignable).FullName + ".OnActivated"
        );
    }

    [HarmonyPostfix]
    public static void Postfix(Jackal.Instance __instance)
    {
        if (!TeamChatManager.EnableJackalChatOption) return;

        var id = $"jackal{__instance.JackalTeamId}";
        if (ModSingleton<TeamChatManager>.Instance.GetById(id) == null)
        {
            new TeamChat("teamchat.jackal", id, player => Jackal.IsJackalTeam(player, __instance.JackalTeamId), Jackal.MyRole);
        }
    }
}

[HarmonyPatch]
public static class TwinOnActivatedPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(
            typeof(Twin.Instance),
            typeof(RuntimeAssignable).FullName + ".OnActivated"
        );
    }

    [HarmonyPostfix]
    public static void Postfix(Twin.Instance __instance)
    {
        if (!TeamChatManager.EnableTwinChatOption) return;

        var id = $"twin{__instance.TwinId}";
        if (ModSingleton<TeamChatManager>.Instance.GetById(id) == null)
        {
            new TeamChat("teamchat.twin", id, player => __instance.MyPlayer == player || __instance.IsMyTwin(player), Twin.MyRole);
        }
    }
}

[HarmonyPatch(typeof(Spectre.Instance), nameof(Spectre.Instance.OnActivated))]
public static class SpectreOnActivatedPatch
{
    [HarmonyPostfix]
    private static void Postfix(Spectre.Instance __instance)
    {
        if (!TeamChatManager.EnableSpectreChatOption) return;

        var id = $"spectre{__instance.SpectreId}";
        if (ModSingleton<TeamChatManager>.Instance.GetById(id) == null)
        {
            new TeamChat("teamchat.spectre", id, player => __instance.MyPlayer == player || (player.Role is SpectreFollower.Instance f && f.MySpectre == __instance) || (player.Role is SpectreImmoralist.Instance i && i.MySpectre == __instance), Spectre.MyRole);
        }
    }
}

[HarmonyPatch]
public static class ScarletLoverOnActivatedPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(
            typeof(ScarletLover.Instance),
            typeof(RuntimeAssignable).FullName + ".OnActivated"
        );
    }

    [HarmonyPostfix]
    public static void Postfix(ScarletLover.Instance __instance)
    {
        if (!TeamChatManager.EnableScarletChatOption) return;

        var id = $"scarletlover{__instance.MyPlayer.PlayerId}_{__instance.FlirtatiousId}";
        if (ModSingleton<TeamChatManager>.Instance.GetById(id) == null)
        {
            new TeamChat("teamchat.scarletlover", id, player => __instance.MyPlayer == player || (player.Role is Scarlet.Instance i && i.FlirtatiousId == __instance.FlirtatiousId), Scarlet.MyRole);
        }
    }
}

[HarmonyPatch]
public static class LoverOnActivatedPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(
            typeof(Lover.Instance),
            typeof(RuntimeAssignable).FullName + ".OnActivated"
        );
    }

    [HarmonyPostfix]
    public static void Postfix(Lover.Instance __instance)
    {
        if (!TeamChatManager.EnableLoverChatOption) return;

        var id = $"lover{__instance.LoversId}";
        if (ModSingleton<TeamChatManager>.Instance.GetById(id) == null)
        {
            new TeamChat("teamchat.lover", id, player => player.TryGetModifier<Lover.Instance>(out var m) && m.LoversId == __instance.LoversId, Lover.MyRole);
        }
    }
}

[HarmonyPatch]
public static class TrilemmaOnActivatedPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(
            typeof(Trilemma.Instance),
            typeof(RuntimeAssignable).FullName + ".OnActivated"
        );
    }
    private static readonly FieldInfo TrilemmaIdField = AccessTools.Field(typeof(Trilemma.Instance), "trilemmaId");

    [HarmonyPostfix]
    private static void Postfix(Trilemma.Instance __instance)
    {
        if (!TeamChatManager.EnableTrilemmaChatOption) return;

        var id = (int)TrilemmaIdField.GetValue(__instance)!;
        var chatId = $"trilemma{id}";
        if (ModSingleton<TeamChatManager>.Instance.GetById(chatId) == null)
        {
            new TeamChat("teamchat.trilemma", chatId, player => __instance.IsMyTrilemma(player), Trilemma.MyRole);
        }
    }
}

