using Hori.Core;
using Hori.Scripts.Core;
using Il2CppInterop.Runtime.Injection;
using Nebula.Modules.Cosmetics;
using Nebula.Roles.Crewmate;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Virial.Achievements;
using Virial.Events.Game.Minimap;
using Virial.Runtime;
using Color = Virial.Color;
using Image = Virial.Media.Image;
using Vector2 = Virial.Compat.Vector2;
using Vector3 = Virial.Compat.Vector3;

namespace Hori.Scripts.Role.Crewmate;

[NebulaPreprocess(PreprocessPhase.Roles)]
public class VarnishU : DefinedSingleAbilityRoleTemplate<VarnishU.Ability>, DefinedRole, IAssignableDocument
{
    public VarnishU() : base("varnishU", new(30, 255, 0), RoleCategory.CrewmateRole, NebulaTeams.CrewmateTeam, [VarnishAction, NumOfPaint, NumOfPerMeeting, PaintCooldown, NumOfPaintTaskPhase,
    new GroupConfiguration("options.role.varnishU.group.footprint", [FootprintDuration, FootprintAwake, MapLayer, MapLayerPlayerColor], Color.Green)])
    {
        base.ConfigurationHolder!.Illustration = NebulaAPI.AddonAsset.GetResource("RoleImage/Varnish.png")!.AsImage(115f);
        ConfigurationHolder?.AddTags(AddonConfigurationTags.TagUchuAddon);
    }
    AbilityAssignmentStatus DefinedRole.AssignmentStatus => AbilityAssignmentStatus.CanLoadToMadmate; //マッド化
    public override Ability CreateAbility(GamePlayer player, int[] arguments) => new Ability(player, arguments.GetAsBool(0));

    static private readonly ValueConfiguration<int> VarnishAction = NebulaAPI.Configurations.Configuration("options.role.varnishU.varnishAction", [
    "options.role.varnishU.varnishAction.meeting",
    "options.role.varnishU.varnishAction.interaction"
    ], 0);
    static public readonly IntegerConfiguration NumOfPaint = NebulaAPI.Configurations.Configuration("options.role.varnishU.NumOfPaint", (1, 12), 4);
    static public readonly IntegerConfiguration NumOfPerMeeting = NebulaAPI.Configurations.Configuration("options.role.varnishU.NumOfPerMeeting", (1, 12), 2, ()=> VarnishAction.GetValue() == 0);
    public static FloatConfiguration PaintCooldown = NebulaAPI.Configurations.Configuration("options.role.varnishU.paintCooldown", (5f, 60f, 5f), 10f, FloatConfigurationDecorator.Second, () => VarnishAction.GetValue() == 1);
    static public readonly IntegerConfiguration NumOfPaintTaskPhase = NebulaAPI.Configurations.Configuration("options.role.varnishU.NumOfPaintTaskPhase", (1, 12), 2, () => VarnishAction.GetValue() == 1);
    static private FloatConfiguration FootprintDuration = NebulaAPI.Configurations.Configuration("options.role.varnishU.footprintDuration", (1f, 10f, 0.5f), 5f, FloatConfigurationDecorator.Second);
    public static BoolConfiguration FootprintAwake = NebulaAPI.Configurations.Configuration("options.role.varnishU.footprintAwake" , false);
    public static BoolConfiguration MapLayer = NebulaAPI.Configurations.Configuration("options.role.varnishU.maplayer", true);
    public static BoolConfiguration MapLayerPlayerColor = NebulaAPI.Configurations.Configuration("options.role.varnishU.maplayerPlayerColor", false, ()=> MapLayer);

    static public VarnishU MyRole = new();


    static Image MeetingIcon = NebulaAPI.AddonAsset.GetResource("VarnishPaint.png")!.AsImage(115f)!;
    static public Image PaintImage = NebulaAPI.AddonAsset.GetResource("VarnishPaintButton.png")!.AsImage(115f)!;

    static internal Image IconImage = NebulaAPI.AddonAsset.GetResource("RoleIcon/Varnish.png")!.AsImage(100f)!;
    Image? DefinedAssignable.IconImage => IconImage;

    bool IAssignableDocument.HasTips => false;
    bool IAssignableDocument.HasAbility => true;

    IEnumerable<AssignableDocumentImage> IAssignableDocument.GetDocumentImages()
    {
        if (VarnishAction.GetValue() == 0)
        {
            yield return new(MeetingIcon, "role.varnishU.ability.meeting");
        }
        else
        {
            yield return new(PaintImage, "role.varnishU.ability.interaction");
        }
    }

    static private void Preprocess(NebulaPreprocessor preprocessor)
    {
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "varnishU.common1")
        {
            RelatedRole = VarnishU.MyRole,
            Goal = 5,
            Rank = TrophyLevel.Silver,
            RelatedRecord = "uchuaddon.varnishU.common1"
        });
        preprocessor.Titles.Register(new RecordBuilder("uchuaddon", "varnishU.common1")
        {
            Goal = 5
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "varnishU.another1") //べっとりとした汚れ
        {
            RelatedRole = VarnishU.MyRole,
            Goal = 1,
            Rank = TrophyLevel.Silver,
            IsSecret = true
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "varnishU.hard1")
        {
            RelatedRole = VarnishU.MyRole,
            Goal = 1,
            Rank = TrophyLevel.Gold
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "varnishU.challenge1")
        {
            RelatedRole = VarnishU.MyRole,
            Goal = 1,
            Rank = TrophyLevel.Rainbow
        });
    }

    public class Ability : AbstractPlayerUsurpableAbility, IPlayerAbility
    {
        int[] IPlayerAbility.AbilityArguments => [IsUsurped.AsInt()];
        int left = NumOfPaint;
        int leftPhase = NumOfPaintTaskPhase;
        List<GamePlayer>? myTarget = new List<GamePlayer>();

        public Ability(GamePlayer player, bool isUsurped) : base(player, isUsurped)
        {
            if (AmOwner)
            {
                if (VarnishAction.GetValue() == 1)
                {
                    var playerTracker = NebulaAPI.Modules.PlayerTracker(this, MyPlayer);
                    playerTracker.SetColor(MyRole.RoleColor);

                    var PaintButton = NebulaAPI.Modules.AbilityButton(this, MyPlayer, Virial.Compat.VirtualKeyInput.Ability,
                        PaintCooldown, "varnishU.paint", PaintImage, _ => playerTracker.CurrentTarget != null && !myTarget!.Contains(playerTracker.CurrentTarget) && left > 0 && leftPhase > 0).SetAsUsurpableButton(this);
                    PaintButton.ShowUsesIcon(3, left.ToString());
                    PaintButton.OnClick = (button) =>
                    {
                        var target = playerTracker.CurrentTarget;
                        if (target != null)
                        {
                            VarnishManager.RpcRegisterPlayer.Invoke(target);
                            myTarget?.Add(target);
                            left--;
                            leftPhase--;
                            PaintButton.UpdateUsesIcon(left.ToString());
                            PaintButton.StartCoolDown();

                            TitleUnLock("uchuaddon.varnishU.common1");
                            if (myTarget?.Count >= 3) //3人以上なら解放
                            {
                                TitleUnLock("uchuaddon.varnishU.hard1");
                            }
                        }
                    };
                }
                else
                {
                    string prefix = Language.Translate("role.varnishU.hud");
                    Helpers.TextHudContent("VarnishText", this, (tmPro) => tmPro.text = prefix + ": " + left);
                }
            }
        }

        [Local]
        void OnMeetingStart(MeetingStartEvent ev)
        {
            if (VarnishAction.GetValue() == 0)
            {
                int leftPerMeeting = NumOfPerMeeting;

                var buttonManager = NebulaAPI.CurrentGame?.GetModule<MeetingPlayerButtonManager>();
                buttonManager?.RegisterMeetingAction(new(MeetingIcon,
                    p =>
                    {
                        myTarget?.Add(p.MyPlayer);
                        VarnishManager.RpcRegisterPlayer.Invoke(p.MyPlayer);

                        left--;
                        leftPerMeeting--;

                        TitleUnLock("uchuaddon.varnishU.common1");
                        if (myTarget?.Count >= 3)
                        {
                            TitleUnLock("uchuaddon.varnishU.hard1");
                        }
                    }, p => !p.MyPlayer.IsDead && !p.MyPlayer.AmOwner && left > 0 && leftPerMeeting > 0 && !PlayerControl.LocalPlayer.Data.IsDead && !myTarget!.Contains(p.MyPlayer)
                ));
            }
            else
            {
                leftPhase = NumOfPaintTaskPhase;
            }
        }


        [Local]
        void OnMeetingEnd(MeetingEndEvent ev)
        {
            myTarget?.Clear();
            IsChallenge = false;
            ChallengeKiller = null;
        }

        VarnishMapLayer? mapLayer = null;
        [Local]
        void OnOpenNormalMap(MapOpenNormalEvent ev)
        {
            if (!MapLayer) return;

            if (mapLayer is null)
            {
                mapLayer = UnityHelper.CreateObject<VarnishMapLayer>("VarnishLayer", MapBehaviour.Instance.transform, new(0, 0, -1f));
                this.BindGameObject(mapLayer.gameObject);
            }
            mapLayer.gameObject.SetActive(true);
        }

        [Local]
        void OnOpenAdminMap(MapOpenAdminEvent ev)
        {
            if (mapLayer) mapLayer?.gameObject.SetActive(false);
        }

        GamePlayer? ChallengeKiller;
        bool IsChallenge = false;

        [Local]
        void OnChallengeTitle(ReportDeadBodyEvent ev)
        {
            if (ev.Reported == null || ev.Reported.MyKiller == null) return;

            float elapsedTime = NebulaGameManager.Instance!.CurrentTime - ev.Reported.DeathTime!.Value;
            if (elapsedTime > 10f) return;

            if (ev.Reported.MyKiller != ev.Reported && myTarget?.Any(p => p.PlayerId == ev.Reported.MyKiller.PlayerId) == true)
            {
                if (ModSingleton<VarnishManager>.Instance.HasFootprintNear(ev.Reported.DeathPosition!.GoalPos))
                {
                    ChallengeKiller = ev.Reported.MyKiller;
                    IsChallenge = true;
                }
            }
        }

        [Local]
        void OnDeadTitle(PlayerDieEvent ev)
        {
            if (IsChallenge && ChallengeKiller != null)
            {
                if (ev.Player != ChallengeKiller) return;

                if (ChallengeKiller.PlayerState == PlayerState.Guessed || ChallengeKiller.PlayerState == PlayerState.Exiled)
                {
                    TitleUnLock("uchuaddon.varnishU.challenge1");
                }
            }
        }
    }

    [NebulaPreprocess(PreprocessPhase.PostRoles)]
    [NebulaRPCHolder]
    public class VarnishManager : AbstractModule<Virial.Game.Game>, IGameOperator
    {
        static VarnishManager() => DIManager.Instance.RegisterModule(() => new VarnishManager());

        private VarnishManager()
        {
            ModSingleton<VarnishManager>.Instance = this;
            this.RegisterPermanently();
        }

        public List<GamePlayer>? players = new List<GamePlayer>();
        private Dictionary<byte, Vector2> lastFootprintPos = [];
        private Coroutine? isCoroutine;

        List<Coroutine>? coroutines = new List<Coroutine>();

        public record FootprintData(SpriteRenderer sprite, Color color, float SpawnTime, float ExpireTime);//マップレイヤー用
        public List<FootprintData> Footprints = []; 

        static public RemoteProcess<GamePlayer> RpcRegisterPlayer = new("RpcVarnishRegisterPlayer_Uchu",
        (message, _) =>
        {
            if (ModSingleton<VarnishManager>.Instance != null)
            {
                if (ModSingleton<VarnishManager>.Instance.players?.Any(p => p.PlayerId == message.PlayerId) ?? false) return; //重複チェック
                
                ModSingleton<VarnishManager>.Instance.players?.Add(message);

                if (VarnishAction.GetValue() == 1)
                {
                    ModSingleton<VarnishManager>.Instance.coroutines?.Add(NebulaManager.Instance.StartCoroutine(CoFootprintsInteraction(message).WrapToIl2Cpp()));
                }

                RpcRegisterTitle.Invoke(message);
            }
        });

        static public RemoteProcess RpcClearPlayer = new("RpcVarnishClearPlayer_Uchu",
        (_) =>
        {
            ModSingleton<VarnishManager>.Instance.players?.Clear();
            if (VarnishAction.GetValue() == 0)
            {
                if (ModSingleton<VarnishManager>.Instance.isCoroutine != null)
                {
                    NebulaManager.Instance.StopCoroutine(ModSingleton<VarnishManager>.Instance.isCoroutine);
                    ModSingleton<VarnishManager>.Instance.isCoroutine = null;
                }
            }
            else
            {
                foreach (var c in ModSingleton<VarnishManager>.Instance.coroutines!)
                {
                    NebulaManager.Instance.StopCoroutine(c);
                }

                ModSingleton<VarnishManager>.Instance.coroutines?.Clear();
            }
        });

        static public RemoteProcess RpcFootprintBegin = new("RpcVarnishFootprintBegin_Uchu",
        (_) =>
        {
            if (ModSingleton<VarnishManager>.Instance != null)
            {
                ModSingleton<VarnishManager>.Instance.isCoroutine = NebulaManager.Instance.StartCoroutine(CoFootprints().WrapToIl2Cpp());
            }
        });
        
        void MeetingEnd(MeetingPreEndEvent ev)
        {
            if (VarnishAction.GetValue() == 0)
            {
                RpcFootprintBegin.Invoke();
            }
        }

        void MeetingStart(MeetingPreStartEvent ev)
        {
            RpcClearPlayer.Invoke();
            lastFootprintPos.Clear();
            Footprints.Clear();
        }

        static private IEnumerator CoFootprints()
        {
            bool isLeft = false;

            while (true)
            {
                yield return new WaitForSeconds(0.24f);

                foreach (var p in ModSingleton<VarnishManager>.Instance.players!)
                {
                    if (p.AmOwner && !FootprintAwake) continue; // 設定がオフなら足跡は自覚不可
                    if (p.IsDead || p.IsDived || p.IsBlown || p.Logic.InVent) continue;
                    if (p.VanillaPlayer.MyPhysics.Velocity.magnitude < 0.001f) continue; //停止してるなら止める
                    var pos = FootprintHelpers.GetFootprintPosition(p, isLeft, out var angle);

                    if (!pos.HasValue) continue;

                    if (ModSingleton<VarnishManager>.Instance.lastFootprintPos.TryGetValue(p.PlayerId, out var lastPos))
                    {
                        if (Vector2.Distance(lastPos, pos.Value) < 0.2f) continue;
                    }
                    ModSingleton<VarnishManager>.Instance.lastFootprintPos[p.PlayerId] = pos.Value;

                    var playerColor = DynamicPalette.PlayerColors[p.PlayerId];

                    var render = AmongUsUtil.GenerateFootprint(pos.Value, DynamicPalette.PlayerColors[p.PlayerId], angle, 5f, 0);

                    ModSingleton<VarnishManager>.Instance.Footprints.Add(new(render, playerColor, Time.time ,Time.time + 5f));
                }

                isLeft = !isLeft;
            }
        }

        static private IEnumerator CoFootprintsInteraction(GamePlayer p)
        {
            bool isLeft = false;

            while (true)
            {
                yield return new WaitForSeconds(0.24f);

                //if (p == GamePlayer.LocalPlayer) continue; //足跡は自覚不可
                if (p.AmOwner && !FootprintAwake) continue; // 設定がオフなら足跡は自覚不可
                if (p.IsDead || p.IsDived || p.IsBlown || p.Logic.InVent) continue;
                if (p.VanillaPlayer.MyPhysics.Velocity.magnitude < 0.001f) continue; //停止してるなら止める
                var pos = FootprintHelpers.GetFootprintPosition(p, isLeft, out var angle);

                if (!pos.HasValue) continue;

                if (ModSingleton<VarnishManager>.Instance.lastFootprintPos.TryGetValue(p.PlayerId, out var lastPos))
                {
                    if (Vector2.Distance(lastPos, pos.Value) < 0.2f) continue;
                }
                ModSingleton<VarnishManager>.Instance.lastFootprintPos[p.PlayerId] = pos.Value;

                var playerColor = DynamicPalette.PlayerColors[p.PlayerId];
                var visibleColor = Virial.Color.Lerp(playerColor, Color.White, 0.3f);

                var render = AmongUsUtil.GenerateFootprint(pos.Value, DynamicPalette.PlayerColors[p.PlayerId], angle, 5f, 0);

                ModSingleton<VarnishManager>.Instance.Footprints.Add(new(render, visibleColor, Time.time, Time.time + 5f));

                isLeft = !isLeft;
            }
        }

        public bool HasFootprintNear(Vector2 position, float range = 4f)
        {
            return Footprints.Any(fp =>Vector2.Distance(fp.sprite.transform.position, position) <= range);
        }
    }

    public class VarnishMapLayer : MonoBehaviour
    {
        List<SpriteRenderer> renderers = null!;

        static VarnishMapLayer() => ClassInjector.RegisterTypeInIl2Cpp<VarnishMapLayer>();

        public void Awake()
        {
            renderers = [];
        }

        public void Update()
        {
            var footprints = ModSingleton<VarnishManager>.Instance.Footprints;

            footprints.RemoveAll(fp => fp.sprite == null || !fp.sprite || Time.time >= fp.ExpireTime);

            var center = VanillaAsset.GetMapCenter(NebulaAPI.AmongUs.MapId);
            var scale = VanillaAsset.GetMapScale(NebulaAPI.AmongUs.MapId);

            while (renderers.Count < footprints.Count)
            {
                var r = UnityHelper.CreateObject<SpriteRenderer>("Footprint", transform, Vector3.Zero);
                r.gameObject.AddComponent<MinimapScaler>();

                renderers.Add(r);
            }

            for (int i = 0; i < footprints.Count; i++)
            {
                var fp = footprints[i];
                var renderer = renderers[i];

                renderer.gameObject.SetActive(true);
                renderer.sprite = fp.sprite.sprite;
                var minimapPos = VanillaAsset.ConvertToMinimapPos(fp.sprite.transform.position, center, scale);
                renderer.transform.localPosition = new (minimapPos.x, minimapPos.y, 0f);
                renderer.transform.localEulerAngles = fp.sprite.transform.localEulerAngles;
                renderer.transform.localScale = new (0.4f, 0.4f, 1f);
                AmongUsUtil.SetHighlight(renderer, true, Virial.Color.White.ToUnityColorUchu());
                var remain = fp.ExpireTime - Time.time;

                float alpha = 1f;

                if (remain < 1.5f)
                {
                    alpha = Mathf.Clamp01(remain / 1.5f);
                }

                var color = (MapLayerPlayerColor) ? fp.color : Color.Gray;
                color.A *= alpha;


                renderer.color = color.ToUnityColorUchu();
            }

            for (int i = footprints.Count; i < renderers.Count; i++)
            {
                renderers[i].gameObject.SetActive(false);
            }
        }
    }

    public static void TitleUnLock(string id)
    {
        var progress = NebulaAPI.CurrentGame?.GetModule<ITitleHandler>();
        progress.Progress(id);
    }

    static public RemoteProcess<GamePlayer> RpcRegisterTitle = new("RpcVarnishRegisterTitle_Uchu",
    (message, _) =>
    {
        if (message == GamePlayer.LocalPlayer)
        {
            TitleUnLock("uchuaddon.varnishU.another1");
        }
    });
}