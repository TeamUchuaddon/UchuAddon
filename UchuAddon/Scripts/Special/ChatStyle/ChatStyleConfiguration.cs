using Il2CppSystem.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Virial.Media;

namespace Hori.ChatStyle;

[NebulaPreprocess(PreprocessPhase.PostRoles)]
public static class ChatStyleConfigurations
{
    static internal BoolConfiguration ChatStyle = NebulaAPI.Configurations.Configuration("options.uchu.chatStyleOption", false);

    static internal readonly IConfiguration Preview = NebulaAPI.Configurations.Configuration(() => null, () =>
    {
        return
        NebulaAPI.GUI.VerticalHolder(Virial.Media.GUIAlignment.Left,
        NebulaAPI.GUI.VerticalMargin(0.2f),
        NebulaAPI.GUI.HorizontalHolder(Virial.Media.GUIAlignment.Left,
        NebulaAPI.GUI.Image(GUIAlignment.Left, NebulaAPI.AddonAsset.GetResource($"SuperChat/SuperChat4.png")!.AsImage(100f)!, new FuzzySize(2f, 2f)),
        NebulaAPI.GUI.HorizontalMargin(0.2f),
        NebulaAPI.GUI.LocalizedText(Virial.Media.GUIAlignment.Center, AttributeAsset.LeftBoldFixed, "chatStyle.superChat"),
        NebulaAPI.GUI.HorizontalMargin(3f)));
    });
}