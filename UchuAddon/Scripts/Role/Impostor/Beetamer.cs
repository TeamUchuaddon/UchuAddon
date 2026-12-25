using Amongus.GameModes.HideAndSeek;
using BepInEx.Unity.IL2CPP.Utils;
using Hori.Core;
using Hori.Scripts.Core;
using Hori.Scripts.Role.Perk;
using Il2CppInterop.Runtime.Injection;
using InnerNet;
using Nebula.Modules.Cosmetics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine.UIElements;
using Virial.Media;
using static Hori.Scripts.Role.Impostor.BoxerU;
using static Hori.Scripts.Role.Impostor.WitchU;
using static Nebula.Roles.Impostor.Raider;
using static UnityEngine.GraphicsBuffer;
using Color = UnityEngine.Color;
using Image = Virial.Media.Image;
using VColor = Virial.Color;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;
using VVector2 = Virial.Compat.Vector2;
using VVector3 = Virial.Compat.Vector3;
using Nebula.Modules.ScriptComponents;

namespace Hori.Scripts.Role.Impostor;

public class BeetamerU : DefinedSingleAbilityRoleTemplate<BeetamerU.Ability>, DefinedRole, IAssignableDocument
{
    public BeetamerU() : base("beetamerU", NebulaTeams.ImpostorTeam.Color, RoleCategory.ImpostorRole, NebulaTeams.ImpostorTeam, [RaidCooldown, SyncKillAndRaidCooldown, SprayCooldown, SprayMeetingOver,
    new GroupConfiguration("options.role.beetamerU.group.bee", [NumOfHoneycomb, BeeSpeed, BlockEmergencyButtonPerTarget, RageMode, RageShiftTime, RageBeeSpeed], GroupConfigurationColor.ImpostorRed)])
    {
        base.ConfigurationHolder!.Illustration = NebulaAPI.AddonAsset.GetResource("RoleImage/Beetamer.png")!.AsImage(115f);
        ConfigurationHolder?.AddTags(AddonConfigurationTags.TagUchuAddon, ConfigurationTags.TagFunny);
    }

    AbilityAssignmentStatus DefinedRole.AssignmentStatus => AbilityAssignmentStatus.Killers; //ジャッカル・タイラント化
    public override Ability CreateAbility(GamePlayer player, int[] arguments) => new Ability(player, arguments.GetAsBool(0));

    static private IRelativeCooldownConfiguration RaidCooldown = NebulaAPI.Configurations.KillConfiguration("options.role.beetamerU.raidCooldown", CoolDownType.Immediate, (0f, 60f, 2.5f), 35f, (-30f, 30f, 2.5f), 10f, (0.5f, 5f, 0.125f), 1.5f);
    static private BoolConfiguration SyncKillAndRaidCooldown = NebulaAPI.Configurations.Configuration("options.role.beetamerU.syncKillAndRaidCooldown", true);
    static private FloatConfiguration SprayCooldown = NebulaAPI.Configurations.Configuration("options.role.beetamerU.sprayCooldown", (10f, 60f, 2.5f), 15f, FloatConfigurationDecorator.Second);
    static private BoolConfiguration SprayMeetingOver = NebulaAPI.Configurations.Configuration("options.role.beetamerU.sprayMeetingOver", false);

    static private IntegerConfiguration NumOfHoneycomb = NebulaAPI.Configurations.Configuration("options.role.beetamerU.numOfHoneycomb", (0, 8), 5);
    static private FloatConfiguration BeeSpeed = NebulaAPI.Configurations.Configuration("options.role.beetamerU.beeSpeed", (0.5f, 3f, 0.25f), 2f, FloatConfigurationDecorator.Ratio);
    static private BoolConfiguration BlockEmergencyButtonPerTarget = NebulaAPI.Configurations.Configuration("options.role.beetamerU.blockEmergencyButtonPerTarget", true);

    static private BoolConfiguration RageMode = NebulaAPI.Configurations.Configuration("options.role.beetamerU.rageMode", false);
    static private FloatConfiguration RageShiftTime = NebulaAPI.Configurations.Configuration("options.role.beetamerU.rageShiftTime", (10f, 70f, 5f), 20f, FloatConfigurationDecorator.Second, ()=> RageMode);
    static private FloatConfiguration RageBeeSpeed = NebulaAPI.Configurations.Configuration("options.role.beetamerU.rageBeeSpeed", (1.25f, 5f, 0.25f), 1.5f, FloatConfigurationDecorator.Ratio, () => RageMode);

    static public BeetamerU MyRole = new();

    MultipleAssignmentType DefinedRole.MultipleAssignment => MultipleAssignmentType.AsUniqueKillAbility; //アマルガム、種類は合わせて変える

    public static MultiImage BeeImage = NebulaAPI.AddonAsset.GetResource("Bee.png")!.AsMultiImage(2, 1, 1200f)!;

    static internal Image IconImage = NebulaAPI.AddonAsset.GetResource("RoleIcon/Beetamer.png")!.AsImage(100f)!;
    Image? DefinedAssignable.IconImage => IconImage;

    [NebulaPreprocess(PreprocessPhase.PostRoles)]
    public class Honeycomb : NebulaSyncShadowObject
    {
        static internal readonly Image honeycombImage = NebulaAPI.AddonAsset.GetResource("BeetamerHoneyBox.png")!.AsImage(1200f)!;
        static internal readonly Image shadowImage = NebulaAPI.AddonAsset.GetResource("BeetamerBoxShadow.png")!.AsImage(1200f)!;

        public CustomConsole Console { get; private set; }
        public int HoneycombId { get; internal set; } = -1;
        public EmptyBehaviour MyBehaviour = null!;

        public Honeycomb(Vector2 pos) : base(pos, ZOption.Just, honeycombImage.GetSprite(), UnityEngine.Color.white)
        {
            ModSingleton<BeetamerManager>.Instance.RegisterHoney(this);
            SetBackRenderer(shadowImage.GetSprite());

            MyBehaviour = MyRenderer.gameObject.AddComponent<EmptyBehaviour>();

            MyRenderer.material = VanillaAsset.GetHighlightMaterial();
            Console = MyRenderer.gameObject.AddComponent<CustomConsole>();
            Console.Renderer = MyRenderer;
            Console.Property = new()
            {
                CanUse = (console) =>
                {
                    return true;
                },
                Use = console =>
                {
                    var action = CustomConsoleProperty.MinigameAction<BeetamerMinigame>(null!, (minigame, console) => { });
                    action(null!);
                },
                OutlineColor = UnityEngine.Color.yellow,
                UsableDistance = 1.3f,
            };
        }

        public const string MyTag = "Honeycomb";

        static Honeycomb() => NebulaSyncObject.RegisterInstantiater(MyTag, (args) => new Honeycomb(new(args[0], args[1])));
    }

    // Managerがごちゃごちゃしてきた
    [NebulaPreprocess(PreprocessPhase.PostRoles)]
    [NebulaRPCHolder]
    public class BeetamerManager : AbstractModule<Virial.Game.Game>, IGameOperator
    {
        static BeetamerManager() => DIManager.Instance.RegisterModule(() => new BeetamerManager());
        private readonly List<Bee> allBee = new();
        private List<Honeycomb> allHoney = [];
        public IEnumerable<Honeycomb> AllHoneys => allHoney;

        public static AudioClip DangerLevel1Music = null!;
        public static AudioClip DangerLevel2Music = null!;

        internal void RegisterHoney(Honeycomb honey)
        {
            honey.HoneycombId = allHoney.Count;
            allHoney.Add(honey);
        }

        public void RegisterBee(Bee bee)
        {
            allBee.Add(bee);
        }

        public void ReleasedBee(Bee bee)
        {
            allBee.Remove(bee);
        }

        private BeetamerManager()
        {
            ModSingleton<BeetamerManager>.Instance = this;
            this.RegisterPermanently();

            var collection = Resources.FindObjectsOfTypeAll<HideAndSeekMusicCollection>().FirstOrDefault();
            if (collection == null) return;
            DangerLevel1Music = collection.DangerLevel1Music;
            DangerLevel2Music = collection.DangerLevel2Music;
        }

        private const float DangerLevel2Range = 1.5f;
        private const float MusicFadeDuration = 0.8f;

        private int currentDangerLevel = 0;
        private AudioSource? dangerMusicSource;
        private AudioSource? fadingMusicSource;

        /// <summary>
        /// 蜂の巣がスタンバイモードかどうかを管理します。<br>
        /// 誰か一人でも噴霧されてる場合Trueを返します。</br>
        /// </summary>
        public bool IsStanby()
        {
            return GamePlayer.AllPlayers.Any(player => player.TryGetAbility<BeetamerU.Ability>(out var beetamer) && beetamer.LocalSprayed != null);
        }

        /// <summary>
        /// 渡したプレイヤーが噴霧されてるか返します。
        /// </summary>
        public bool IsSprayed(GamePlayer player)
        {
            return GamePlayer.AllPlayers.Any(p => p.TryGetAbility<BeetamerU.Ability>(out var beetamer) && beetamer.LocalSprayed == player);
        }

        /// <summary>
        /// 指定位置から最も近い蜂の巣を取得します。
        /// </summary>
        public Honeycomb? GetNearestHoneycomb(VVector2 position)
        {
            return allHoney.Where(honey => honey != null).MinBy(honey => (honey.Position - position).SqrMagnitude);
        }

        public bool IsBeeNearPlayer(GamePlayer player, float range = 5f)
        {
            return allBee.Any(bee => bee != null && bee.IsNearPlayer(player, range));
        }

        public bool IsBeeTarget(GamePlayer player)
        {
            return allBee.Any(bee => bee != null && bee.IsTarget(player));
        }

        void OnMeetingBlock(CheckCanPushEmergencyButtonEvent ev)
        {
            if (!BlockEmergencyButtonPerTarget) return;

            var localPlayer = GamePlayer.LocalPlayer;
            if (localPlayer == null) return;

            if (localPlayer.AmOwner)
            {
                if (IsBeeTarget(localPlayer))
                {
                    ev.DenyButton("role.beetamerU.deny");
                }
            }
        }

        // 襲撃を開始します。
        static public RemoteProcess<(GamePlayer murderer, GamePlayer target)> RpcRaid = new("RpcBeetamerRaid_Uchu",
        (message, _) =>
        {
            var honeycomb = ModSingleton<BeetamerManager>.Instance.GetNearestHoneycomb(message.target.TruePosition);
            if (honeycomb == null) return;

            // 襲撃開始の演出
            IEnumerator CoRaidMotion(GamePlayer Murderer, GamePlayer Target)
            {
                if (Minigame.Instance)
                {
                    try
                    {
                        Minigame.Instance.Close();
                        Minigame.Instance.Close();
                    }
                    catch
                    {

                    }
                }

                AmongUsUtil.ToggleCamTarget(honeycomb.MyBehaviour, null);

                yield return new WaitForSeconds(0.3f);

                AmongUsUtil.PlayCustomFlash(Palette.ImpostorRed, 0f, 0.25f, 0.4f);
                SoundManager.Instance.PlaySound(ShipStatus.Instance.SabotageSound, false);

                yield return new WaitForSeconds(1.4f);

                AmongUsUtil.SetCamTarget(null);
            }

            if (message.target.AmOwner)
            {
                NebulaManager.Instance.StartCoroutine(CoRaidMotion(message.murderer, message.target).WrapToIl2Cpp());
            }

            List<Bee> bees = [];

            for (int i = 0; i < 5; i++)
            {
                var bee = NebulaSyncObject.RpcInstantiate(Bee.MyTag,
                [
                    message.murderer.PlayerId,
                    honeycomb.Position.x,
                    honeycomb.Position.y]).SyncObject as Bee;

                if (bee != null)
                {
                    bees.Add(bee);
                    ModSingleton<BeetamerManager>.Instance.RegisterBee(bee);
                }
            }

            int swarmId = bees[0].ObjectId;
            var beeIds = bees.Select(bee => bee.ObjectId).ToList();

            ModSingleton<BeetamerManager>.Instance.RegisterBeeSwarm(swarmId, beeIds);

            foreach (var bee in bees) bee.SetUp(message.murderer, message.target, swarmId, honeycomb.Position);
        });

        // 蜂のId登録系
        private readonly Dictionary<int, List<int>> beeSwarms = new();
        private readonly HashSet<int> destroyedSwarms = new();

        public void RegisterBeeSwarm(int swarmId, List<int> beeIds)
        {
            beeSwarms[swarmId] = beeIds;
        }

        /// <summary>
        /// 蜂のグループをまとめて破棄します。
        /// </summary>
        public void DestroyBeeSwarm(int swarmId)
        {
            if (destroyedSwarms.Contains(swarmId)) return;

            destroyedSwarms.Add(swarmId);

            if (!beeSwarms.TryGetValue(swarmId, out var beeIds)) return;

            foreach (var id in beeIds)
            {
                NebulaSyncObject.RpcDestroy(id);
            }

            beeSwarms.Remove(swarmId);
        }

        // 追われてるプレイヤーにBGMを流す。
        void HudUpdate(GameHudUpdateEvent ev)
        {
            var localPlayer = GamePlayer.LocalPlayer;

            if (localPlayer == null)
            {
                PlayDangerMusic(0);
            }
            else
            {
                var targetBees = allBee.Where(bee => bee != null && bee.targetPlayer == localPlayer);

                if (!targetBees.Any())
                {
                    PlayDangerMusic(0);
                }
                else
                {
                    bool isNear = targetBees.Any(bee => bee.IsNearPlayer(localPlayer, DangerLevel2Range));

                    PlayDangerMusic(isNear ? 2 : 1);
                }
            }

            float fadeSpeed = ev.DeltaTime / MusicFadeDuration;

            if (dangerMusicSource != null)
            {
                dangerMusicSource.volume = Mathf.MoveTowards(dangerMusicSource.volume, 0.4f, fadeSpeed * 0.4f);
            }

            if (fadingMusicSource != null)
            {
                fadingMusicSource.volume = Mathf.MoveTowards(fadingMusicSource.volume, 0f, fadeSpeed * 0.4f);

                if (fadingMusicSource.volume <= 0.001f)
                {
                    fadingMusicSource.Stop();
                    fadingMusicSource = null;
                }
            }
        }

        private void PlayDangerMusic(int level)
        {
            if (currentDangerLevel == level && (level == 0 || (dangerMusicSource != null && dangerMusicSource.isPlaying))) return;

            if (fadingMusicSource != null)
            {
                fadingMusicSource.Stop();
                fadingMusicSource = null;
            }

            if (dangerMusicSource != null)
            {
                fadingMusicSource = dangerMusicSource;
                dangerMusicSource = null;
            }

            currentDangerLevel = level;

            if (level == 0) return;

            AudioClip clip = level == 2 ? DangerLevel2Music : DangerLevel1Music;

            dangerMusicSource = SoundManager.Instance.PlaySound(clip, true, 0f);
            if (dangerMusicSource != null)　dangerMusicSource.volume = 0f;
        }

        // 生成系
        public bool IsAvailable { get; private set; } = false;
        void OnGameStarted(GameStartEvent ev)
        {
            IsAvailable = GeneralConfigurations.CurrentGameMode == Virial.Game.GameModes.FreePlay || MyRole.IsSpawnableInSomeForm();

            if (!IsAvailable) return;

            if (AmongUsClient.Instance.AmHost)
            {
                using (RPCRouter.CreateSection("SpawnHoneycomb"))
                {
                    var spawner = NebulaAPI.CurrentGame?.GetModule<IMapObjectSpawner>();
                    spawner?.Spawn(NumOfHoneycomb, 5f, "honeycomb", Honeycomb.MyTag, MapObjectType.SmallOrTabletopOutOfSight | MapObjectType.SmallInCorner);
                }
            }
        }
    }


    [NebulaPreprocess(PreprocessPhase.PostRoles)]
    public class Bee : NebulaSyncStandardObject, IGameOperator
    {
        public const string MyTag = "Bee";
        private int swarmId;
        private float swarmStartTime;

        private float MoveSpeed = BeeSpeed; // 蜂の速度
        private const float TurnStrength = 1.2f; // 蜂の旋回力
        private const float FlyFrequency = 3.4f; // 蜂の飛行の揺れ
        private const float KillRange = 0.5f; // 蜂のキルレンジ

        internal GamePlayer? murdererPlayer; // 蜂を呼び出したプレイヤー
        internal GamePlayer? targetPlayer; // 蜂に追われるプレイヤー

        private VVector2 honeyPosition; // 蜂の巣の位置
        private const float GatherRange = 0.08f;
        private bool hasGathered = false; // 蜂が一度集合したか

        SpriteRenderer lightRenderer = null!;

        public Bee(GamePlayer owner, Vector2 pos) : base(pos, ZOption.Front, false, BeeImage.GetSprite(0))
        {
            lightRenderer = AmongUsUtil.GenerateCustomLight(Vector2.zero);
            lightRenderer.transform.SetParent(MyRenderer.transform);
            lightRenderer.transform.localScale = new(0.3f, 0.3f, 0.3f);
            lightRenderer.transform.localPosition = new(0f, 0f, -10f);
            lightRenderer.material.color = new Color(1, 1, 1, 0.1f);
        }

        /// <summary>
        /// 蜂に情報を登録します。
        /// </summary>
        public void SetUp(GamePlayer murderer, GamePlayer target, int swarmId, VVector2 honeyPos)
        {
            this.murdererPlayer = murderer;
            this.targetPlayer = target;
            this.swarmId = swarmId;
            this.honeyPosition = honeyPos;
            hasGathered = false;

            swarmStartTime = NebulaGameManager.Instance!.CurrentTime;
        }

        void HudUpdate(GameHudUpdateEvent ev)
        {
            if (targetPlayer == null || !targetPlayer.IsActive || targetPlayer.IsDead) return;

            VVector2 currentPos = Position;

            // 生成から2秒間は巣の周囲を飛び回る
            float elapsed = NebulaGameManager.Instance!.CurrentTime - swarmStartTime;

            float time = elapsed * FlyFrequency;
            float seed = ObjectId * 17.31f;

            float horizontal = Mathf.PerlinNoise(seed, time) * 2f - 1f;
            float vertical = Mathf.PerlinNoise(seed + 100f, time) * 2f - 1f;

            if (elapsed < 1.7f)
            {
                VVector2 randomDirection = new VVector2(horizontal, vertical).Normalized;

                Position += randomDirection * MoveSpeed * ev.DeltaTime;
                if (randomDirection.x != 0f)  MyRenderer.flipX = randomDirection.x > 0f;

                return;
            }

            if (!hasGathered)
            {
                VVector2 toNest = honeyPosition - currentPos;

                if (toNest.Magnitude > GatherRange)
                {
                    VVector2 gatherDirection = toNest.Normalized;

                    Position = VVector2.MoveTowards(currentPos, honeyPosition, MoveSpeed * ev.DeltaTime);

                    if (gatherDirection.x != 0f) MyRenderer.flipX = gatherDirection.x > 0f;

                    return;
                }

                hasGathered = true;
            }

            VVector2 targetPos = targetPlayer.TruePosition;

            VVector2 direction = (targetPos - currentPos).Normalized;
            VVector2 side = new(-direction.y, direction.x);

            VVector2 randomOffset = new VVector2(horizontal, vertical);

            direction = (direction + randomOffset * TurnStrength).Normalized;

            float speed = MoveSpeed;

            // RageModeが有効で、指定時間経過していれば加速とカラー変化
            bool isRaging = RageMode &&  NebulaGameManager.Instance!.CurrentTime - swarmStartTime >= RageShiftTime;
            MyRenderer.color = isRaging ? UnityEngine.Color.red : UnityEngine.Color.white;
            if (isRaging) speed *= RageBeeSpeed;

            Position += direction * speed * ev.DeltaTime;
            if (direction.x != 0f) MyRenderer.flipX = direction.x > 0f;

            if (!AmOwner || murdererPlayer == null) return;

            foreach (var p in GamePlayer.AllPlayerlikes)
            {
                if (p.IsDead || !p.IsActive) continue;
                //if (p.AmOwner) continue;
                if ((p.TruePosition - Position).Magnitude > KillRange) continue;

                murdererPlayer.MurderPlayer(p, UchuTranslatable.BeetamerBee, EventDetail.Kill, KillParameter.RemoteKill,  KillCondition.TargetAlive | KillCondition.InTaskPhase, result =>
                {
                    ModSingleton<BeetamerManager>.Instance.DestroyBeeSwarm(swarmId);            
                });

                break;
            }
        }

        void OnMeetingStart(MeetingPreStartEvent ev)
        {
            NebulaSyncObject.RpcDestroy(ObjectId);
        }

        // 追いかけてるプレイヤーが途中で死亡したら消える。
        void OnDead(PlayerDieOrDisconnectEvent ev)
        {
            if (ev.Player == targetPlayer)
            {
                NebulaManager.Instance.StartCoroutine(ManagedEffects.CoDisappearEffect(LayerExpansion.GetObjectsLayer(), null, Position.AsVector3(-1f)));
                NebulaSyncObject.RpcDestroy(ObjectId);
            }
        }

        float indexT = 0f;
        int index = 0;

        void OnUpdate(GameUpdateEvent ev)
        {
            indexT -= Time.deltaTime;
            if (indexT < 0f)
            {
                indexT = 0.16f;
                Sprite = BeeImage.GetSprite(index % 2);
                index++;
            }
        }

        override public void OnReleased()
        {
            base.OnReleased();
            GameObject.Destroy(lightRenderer);
            ModSingleton<BeetamerManager>.Instance.ReleasedBee(this);
        }

        public bool IsNearPlayer(GamePlayer player, float range = 5f)
        {
            if (targetPlayer == null) return false;
            return (player.TruePosition - Position).Magnitude <= range;
        }

        public bool IsTarget(GamePlayer player)
        {
            if (targetPlayer == null) return false;
            return targetPlayer == player;
        }

        static Bee()
        {
            NebulaSyncObject.RegisterInstantiater(MyTag, (args) => new Bee(GamePlayer.GetPlayer((byte)args[0])!, new Vector2(args[1], args[2])));
        }
    }

    static private readonly Image spraySprite = NebulaAPI.AddonAsset.GetResource("BeetamerSprayButton.png")!.AsImage(115f)!;
    static private readonly Image raidSprite = NebulaAPI.AddonAsset.GetResource("BeetamerRaidButton.png")!.AsImage(115f)!;

    bool IAssignableDocument.HasAbility => true;

    IEnumerable<AssignableDocumentImage> IAssignableDocument.GetDocumentImages()
    {
        yield return new(spraySprite, "role.beetamerU.ability.spray");
        yield return new(raidSprite, "role.beetamerU.ability.raid");
        yield return new(Honeycomb.honeycombImage, "role.beetamerU.ability.honeycomb");
    }

    public class Ability : AbstractPlayerUsurpableAbility, IPlayerAbility
    {
        int[] IPlayerAbility.AbilityArguments => [IsUsurped.AsInt()];

        internal GamePlayer? LocalSprayed;
        PoolablePlayer? sprayIcon = null;

        ModAbilityButton sprayButton = null!;
        ModAbilityButton raidButton = null!;


        public Ability(GamePlayer player, bool isUsurped) : base(player, isUsurped)
        {
            if (AmOwner)
            {
                var sprayTracker = ObjectTrackers.ForPlayerlike(this, null, MyPlayer, p => ObjectTrackers.PlayerlikeStandardPredicate(p));

                sprayButton = NebulaAPI.Modules.AbilityButton(this, MyPlayer, Virial.Compat.VirtualKeyInput.Ability,
                   SprayCooldown, "beetamerU.spray", spraySprite, _ => sprayTracker.CurrentTarget != null).SetAsUsurpableButton(this);
                sprayButton.OnClick = (button) =>
                {
                    var target = sprayTracker.CurrentTarget;
                    if (target != null)
                    {
                        SprayEffect(target.RealPlayer);

                        LocalSprayed = target.RealPlayer;
                        RpcShareSpray.Invoke((MyPlayer, target.RealPlayer, true));
                        if (sprayIcon) GameObject.Destroy(sprayIcon!.gameObject);
                        sprayIcon = (raidButton as ModAbilityButtonImpl)?.GeneratePlayerIcon(target.RealPlayer);

                        button.StartCoolDown();
                    }
                };


                raidButton = NebulaAPI.Modules.AbilityButton(this, MyPlayer, Virial.Compat.VirtualKeyInput.SecondaryAbility, "beetamerU.raid",
                    RaidCooldown.GetCooldown(MyPlayer.TeamKillCooldown), "beetamerU.raid", raidSprite).SetAsUsurpableButton(this);
                raidButton.Availability = (button) => MyPlayer.CanMove && LocalSprayed != null;
                raidButton.OnClick = (button) =>
                {
                    if (LocalSprayed != null)
                    {
                        BeetamerManager.RpcRaid.Invoke((MyPlayer, LocalSprayed));
                        RpcShareSpray.Invoke((MyPlayer, MyPlayer, false));

                        if (sprayIcon) GameObject.Destroy(sprayIcon!.gameObject);
                        sprayIcon = null;

                        button.StartCoolDown();
                        if(SyncKillAndRaidCooldown) NebulaAPI.CurrentGame?.KillButtonLikeHandler.StartCooldown();
                    }
                    else
                    {
                        BeetamerManager.RpcRaid.Invoke((MyPlayer, MyPlayer));
                    }
                };

                GameOperatorManager.Instance?.Subscribe<MeetingStartEvent>(ev =>
                {
                    if (!SprayMeetingOver)
                    {
                        if (sprayIcon) GameObject.Destroy(sprayIcon!.gameObject);
                        sprayIcon = null;
                        LocalSprayed = null;
                    }
                }, this);

                GameOperatorManager.Instance?.Subscribe<PlayerKillPlayerEvent>(ev =>
                {
                    if (ev.Murderer.AmOwner)
                    {
                        if (SyncKillAndRaidCooldown) raidButton.CoolDownTimer!.Start();
                    }
                }, this);
            }
        }

        void SprayEffect(GamePlayer target)
        {
            var vanillaPlayer = target.VanillaPlayer;
            RoleEffectAnimation poofAnim = GameObject.Instantiate<RoleEffectAnimation>(DestroyableSingleton<RoleManager>.Instance.vanish_PoofAnim, vanillaPlayer.transform);

            poofAnim.transform.localScale = Vector3.one * 0.9f;

            var mat = poofAnim.Renderer.material;
            mat.SetColor("_BackColor", VColor.Magenta.ToUnityColorUchu());
            mat.SetColor("_BodyColor", VColor.Magenta.ToUnityColorUchu());
            mat.SetColor("_VisorColor", VColor.Magenta.ToUnityColorUchu());

            poofAnim.Play(vanillaPlayer, (Il2CppSystem.Action)(() => { }), target.VanillaCosmetics.FlipX, RoleEffectAnimation.SoundType.None, 0f, true, 0f);

            MapLoader.FungleLoader(fungle =>
            {
                Mushroom mushroom = fungle.GetComponentInChildren<Mushroom>(true);

                if (mushroom == null || mushroom.activateSporeSound == null) return;

                SoundManager.Instance.PlaySound(mushroom.activateSporeSound, false, 0.7f, null);
            });
        }
    }

    // 巣箱の状態を表示する
    public class BeetamerMinigame : Minigame
    {
        static BeetamerMinigame() => ClassInjector.RegisterTypeInIl2Cpp<BeetamerMinigame>();
        public BeetamerMinigame(System.IntPtr ptr) : base(ptr) { }
        public BeetamerMinigame() : base(ClassInjector.DerivedConstructorPointer<BeetamerMinigame>())
        { ClassInjector.DerivedConstructorBody(this); }

        public static MultiImage BeeTask = NebulaAPI.AddonAsset.GetResource("Bee.png")!.AsMultiImage(2, 1, 160f)!;
        public static Image Back = NebulaAPI.AddonAsset.GetResource("BeetamerBack.png")!.AsImage()!;

        SpriteRenderer Bee1 = null!;
        SpriteRenderer Bee2 = null!;
        TextMeshPro Text = null!;

        private float bee1MoveTimer;
        private float bee2MoveTimer;
        private Vector3 bee1StartPos;
        private Vector3 bee2StartPos;
        private const float BeeMoveRange = 1f; // 蜂の徘徊範囲
        private const float BeeMoveSpeed = 1.5f; // 蜂の徘徊スピード

        float indexT = 0f;
        int index = 0;

        public override void Begin(PlayerTask task)
        {
            this.BeginInternal(task);

            MetaScreen.InstantiateCloseButton(transform, new Vector3(-3.4f, 2f, -0.5f)).OnClick.AddListener(Close);

            Bee1 = UnityHelper.CreateObject<SpriteRenderer>("Bee", transform, new Vector3(1f, 1f, -0.1f));
            Bee1.sprite = BeeTask.GetSprite(0);
            Bee1.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
            bee1StartPos = Bee1.transform.localPosition;

            Bee2 = UnityHelper.CreateObject<SpriteRenderer>("Bee", transform, new Vector3(-1f, -1.2f, -0.1f));
            Bee2.sprite = BeeTask.GetSprite(0);
            Bee2.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
            bee2StartPos = Bee2.transform.localPosition;

            var Background = UnityHelper.CreateObject<SpriteRenderer>("Background", transform, new Vector3(0f, 0f, 2f));
            Background.sprite = Back.GetSprite();
            Background.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
        }

        public override void Close()
        {
            this.CloseInternal();
        }

        public void Update()
        {

            bee1MoveTimer += Time.deltaTime * BeeMoveSpeed;
            bee2MoveTimer += Time.deltaTime * BeeMoveSpeed * 0.85f;

            float move1 = Mathf.Sin(bee1MoveTimer) * BeeMoveRange;
            float move2 = Mathf.Sin(bee2MoveTimer + 1.2f) * BeeMoveRange;

            if (Bee1 != null && Bee2 != null)
            {
                Bee1.color = ModSingleton<BeetamerManager>.Instance.IsSprayed(GamePlayer.LocalPlayer!) ? UnityEngine.Color.red : UnityEngine.Color.white;
                Bee1.transform.localPosition = bee1StartPos + new Vector3(move1, 0f, 0f);
                Bee1.flipX = Mathf.Cos(bee1MoveTimer) > 0f;



                Bee2.color = ModSingleton<BeetamerManager>.Instance.IsSprayed(GamePlayer.LocalPlayer!) ? UnityEngine.Color.red : UnityEngine.Color.white;
                Bee2.transform.localPosition = bee2StartPos + new Vector3(move2, 0f, 0f);
                Bee2.flipX = Mathf.Cos(bee2MoveTimer + 1.2f) > 0f;


                indexT -= Time.deltaTime;
                if (indexT < 0f)
                {
                    indexT = 0.16f;
                    Bee1.sprite = BeeTask.GetSprite(index % 2);
                    Bee2.sprite = BeeTask.GetSprite(index % 2);
                    index++;
                }
            }

            /*
            if (Text != null)
            {
                Text.text = ModSingleton<BeetamerManager>.Instance.IsStanby() ? Language.Translate("role.beetamerU.task.stanby") : Language.Translate("role.beetamerU.task.normal");
            }
            */
        }
    }

    static RemoteProcess<(GamePlayer p, GamePlayer t, bool b)> RpcShareSpray = new("RpcShareSpray_Uchu", (message, _) =>
    {
        if (message.p.TryGetAbility<Ability>(out var bee))
        {
            if (message.b)
            {
                bee.LocalSprayed = message.t;
            }
            else
            {
                bee.LocalSprayed = null;
            }
        }
    });
}