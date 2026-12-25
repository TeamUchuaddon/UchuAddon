using Cpp2IL.Core.Extensions;
using Hori.Scripts.Role.Crewmate;
using Hori.Scripts.Role.Impostor;
using Hori.Scripts.Role.Neutral;
using Il2CppInterop.Runtime.InteropTypes;
using Nebula.Modules.GUIWidget;
using Nebula.Roles;
using Nebula.Utilities;
using System.Collections.Generic;
using System.Linq; 
using UnityEngine;
using Virial.Assignable;
using Virial.Attributes;
using Virial.Media;
using Virial.Runtime;
using Nebula.Modules;

namespace Hori.Core;

public static class APICompat
{
    private static AssetBundle? ab;

    public static AudioClip GetSound(string name)
    {
        if (ab == null)
        {
#if ANDROID
            ab = AssetBundle.LoadFromMemory(NebulaAPI.AddonAsset.GetResource("uchuaddon_asset_android.bundle")!.AsStream()!.ReadBytes());
#else
            ab = AssetBundle.LoadFromMemory(NebulaAPI.AddonAsset.GetResource("uchuaddon_asset.bundle")!.AsStream()!.ReadBytes());
#endif
        }
        return ab!.LoadAsset(name + ".wav").Cast<AudioClip>();
    }
}

/// <summary>
/// Uchu Addonのアドオンタグです。必ず役職に付けてください。
/// </summary>
public class AddonConfigurationTags
{
    internal static Virial.Media.Image AddonTagSprite = NebulaAPI.AddonAsset.GetResource("UchuAddonTag.png")!.AsImage(100f)!;
    static private GUIWidget GetTagTextWidget(string translationKey) => new NoSGUIText(Virial.Media.GUIAlignment.Left, NebulaGUIWidgetEngine.API.GetAttribute(Virial.Text.AttributeAsset.OverlayContent), new TranslateTextComponent("configuration.tag." + translationKey));
    static public ConfigurationTag TagUchuAddon { get; private set; } = new(AddonTagSprite, GetTagTextWidget("UchuAddonTag"));
}

/// <summary>
/// Uchu Addon独自の死因が格納されています。ここで生成しないと正しく読み込まれません。
/// </summary>
[NebulaPreprocess(PreprocessPhase.PostLoadAddons)]
public class UchuTranslatable
{
    public static TranslatableTag ChickenVentDead = new("state.chickenDeadVent"); //転倒死  ベント
    public static TranslatableTag ChickenFallDead = new("state.chickenDeadFall"); //転落死　梯子・ジップライン
    public static TranslatableTag ChickenDropDead = new("state.chickenDeadDrop"); //落下死　昇降機
    public static TranslatableTag ChickenDoorDead = new("state.chickenDeadDoor"); //挟圧死　ドア
    public static TranslatableTag ChickenMessDead = new("state.chickenDeadWuss"); //錯乱死　停電
    public static TranslatableTag EclipseBomb = new("state.eclipseBomb"); //エクリプス　爆撃
    public static TranslatableTag RocketLaunch = new("state.rocketLaunch"); //ロケット 発射
    public static TranslatableTag WitchSpell = new("state.witchSpell"); //ウィッチ 魔術
    public static TranslatableTag VoyagerParadox = new("state.voyagerParadox");
    public static TranslatableTag HjkBalloonDead = new("state.hjkBalloonDead");
    public static TranslatableTag tunaDead = new("state.tuna.dead"); //マグロ調理
    public static TranslatableTag PierrotDead = new("state.pierrotKill"); //ピエロ 奇術
    public static TranslatableTag Glitch = new("state.glitch"); //グリッチ
    public static TranslatableTag PriestDead = new("state.priestU"); //司祭 殉教
    public static TranslatableTag BeetamerBee = new("state.bee"); //ビーテイマー 蜂

    /*
    static UchuTranslatable()
    {
        TranslatableTag[] deathCauses = [
            ChickenVentDead, ChickenFallDead, ChickenDropDead, ChickenDoorDead, ChickenMessDead, EclipseBomb, 
            RocketLaunch, WitchSpell, VoyagerParadox, tunaDead, PierrotDead, Glitch, BeetamerBee
            ];

        foreach (var tag in deathCauses) RegisterUchuDeadCause(tag);  
    }

    static void RegisterUchuDeadCause(TranslatableTag tag)
    {
        NebulaAPI.KnowledgeBase.RegisterDeathCause(tag, new TranslateTextComponent(tag.TranslateKey + ".detail"));
    }
    */
}
