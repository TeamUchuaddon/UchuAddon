using Il2CppSystem.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Color = UnityEngine.Color;
using Image = Virial.Media.Image;
using VColor = Virial.Color;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;
using VVector2 = Virial.Compat.Vector2;
using VVector3 = Virial.Compat.Vector3;

namespace Hori.ChatStyle;

[HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetText))]
public static class SuperChat
{
    public static void Prefix(ChatBubble __instance, ref string chatText)
    {
        if (!ChatStyleConfigurations.ChatStyle) return;

        try
        {
            if (!ChatStyleConfigurations.ChatStyle) return;
        }
        catch
        {

        }

        if (!chatText.StartsWith("!s")) return;

        string[] args = chatText.Substring(2).Split(' ', 2);

        if (!int.TryParse(args[0], out int number)) return;

        if (number < 1)
        {
            return;
        }
        if (number <= 199)
        {
            __instance.Background.sprite = GetChatSprite(1).GetSprite();
        }
        else if (number >= 200 && number <= 499 && args[0].Length == 3)
        {
            __instance.Background.sprite = GetChatSprite(2).GetSprite();
        }
        else if (number >= 500 && number <= 999 && args[0].Length == 3)
        {
            __instance.Background.sprite = GetChatSprite(3).GetSprite();
        }
        else if (number >= 1000 && number <= 1999 && args[0].Length == 4)
        {
            __instance.Background.sprite = GetChatSprite(4).GetSprite();
        }
        else if (number >= 2000 && number <= 4999 && args[0].Length == 4)
        {
            __instance.Background.sprite = GetChatSprite(5).GetSprite();
        }
        else if (number >= 5000 && number <= 9999 && args[0].Length == 4)
        {
            __instance.Background.sprite = GetChatSprite(6).GetSprite();
        }
        else if (number >= 10000 && number <= 50000 && args[0].Length == 5)
        {
            __instance.Background.sprite = GetChatSprite(7).GetSprite();
        }
        else if (number > 50000)
        {
            return;
        }

        __instance.NameText.gameObject.SetActive(false);

        string message = args.Length > 1 ? args[1] : "";

        if (message.Length >= 43)
        {
            message = message.Substring(0, 42);
        }

        chatText = $"{__instance.NameText.text} ￥{args[0]}\n{message}";

        float offsetY = message.Length >= 22 ? 0f : 0.11f;
        offsetY = message.Length == 0 ? 0.29f : offsetY;

        __instance.TextArea.transform.localPosition = new(__instance.TextArea.transform.localPosition.x, __instance.TextArea.transform.localPosition.y + offsetY, __instance.TextArea.transform.localPosition.z);
        __instance.TextArea.transform.localScale = new(__instance.TextArea.transform.localScale.x + 0.13f, __instance.TextArea.transform.localScale.y + 0.13f, __instance.TextArea.transform.localScale.z);
    }

    public static Image GetChatSprite(int index)
    {
        return NebulaAPI.AddonAsset.GetResource($"SuperChat/SuperChat{index}.png")!.AsImage(100f)!;
    }
}