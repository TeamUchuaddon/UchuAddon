using Hori.Scripts.Core;
using Hori.Scripts.Role.Neutral;
using Nebula.Roles.Complex;
using Virial.Achievements;
using Virial.Media;
using Virial.Runtime;
using Color = Virial.Color;
using Image = Virial.Media.Image;
using Vector2 = Virial.Compat.Vector2;
using Vector3 = Virial.Compat.Vector3;

namespace Hori.Scripts.Role.Crewmate;

[NebulaPreprocess(PreprocessPhase.Roles)]
public class ProsecutorU : DefinedSingleAbilityRoleTemplate<ProsecutorU.Ability>, DefinedRole, HasCitation,IAssignableDocument
{
    public ProsecutorU() : base("prosecutorU", new(52, 119, 235), RoleCategory.CrewmateRole, NebulaTeams.CrewmateTeam, [NumOfProsecute,ProsecuteCrewmateCheck, CanCallEmergencyMeeting])
    {
        base.ConfigurationHolder!.Illustration = NebulaAPI.AddonAsset.GetResource("RoleImage/Prosecutor.png")!.AsImage(115f);
        ConfigurationHolder?.AddTags(AddonConfigurationTags.TagUchuAddon);
    }
    Citation? HasCitation.Citation => Hori.Core.Citations.TownOfUs;

    AbilityAssignmentStatus DefinedRole.AssignmentStatus => AbilityAssignmentStatus.CanLoadToMadmate;

    static private IntegerConfiguration NumOfProsecute = NebulaAPI.Configurations.Configuration("options.role.prosecutorU.numOfProsecute", (1, 15), 2);
    public static BoolConfiguration ProsecuteCrewmateCheck = NebulaAPI.Configurations.Configuration("options.role.prosecutorU.prosecuteCrewmateCheck", true);
    public static BoolConfiguration CanCallEmergencyMeeting = NebulaAPI.Configurations.Configuration("options.role.prosecutorU.canCallEmergencyMeeting", true);

    public override Ability CreateAbility(GamePlayer player, int[] arguments) => new Ability(player, arguments.GetAsBool(0));
    static public ProsecutorU MyRole = new();

    static internal Image IconImage = NebulaAPI.AddonAsset.GetResource("RoleIcon/Prosecutor.png")!.AsImage(100f)!;
    Image? DefinedAssignable.IconImage => IconImage;

    static private readonly Virial.Media.Image MeetingButton = NebulaAPI.AddonAsset.GetResource("ProsecutorIcon.png")!.AsImage(115f)!;
    bool IAssignableDocument.HasTips => true;
    bool IAssignableDocument.HasAbility => true;
    IEnumerable<AssignableDocumentImage> IAssignableDocument.GetDocumentImages()
    {
        yield return new(MeetingButton, "role.prosecutorU.ability.prosecute");
    }

    IEnumerable<AssignableDocumentReplacement> IAssignableDocument.GetDocumentReplacements()
    {
        yield return new("%EXILED%", Language.Translate(ProsecuteCrewmateCheck ? "role.prosecutorU.ability.main.exiled" : "role.prosecutorU.ability.main.notExiled"));
    }

    MultipleAssignmentType DefinedRole.MultipleAssignment => MultipleAssignmentType.Allowed;

    static private void Preprocess(NebulaPreprocessor preprocessor)
    {
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "prosecutorU.common1")
        {
            RelatedRole = ProsecutorU.MyRole,
            Rank = TrophyLevel.Silver,
            Goal = 1,
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "prosecutorU.another1")
        {
            RelatedRole = ProsecutorU.MyRole,
            Rank = TrophyLevel.Silver,
            Goal = 1,
            IsSecret = true
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "prosecutorU.another2")
        {
            RelatedRole = ProsecutorU.MyRole,
            Rank = TrophyLevel.Silver,
            Goal = 1,
            IsSecret = true
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "prosecutorU.another3")
        {
            RelatedRole = ProsecutorU.MyRole,
            Rank = TrophyLevel.Silver,
            Goal = 1,
            IsSecret = true
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "prosecutorU.hard1")
        {
            RelatedRole = ProsecutorU.MyRole,
            Goal = 5,
            Rank = TrophyLevel.Gold,
            RelatedRecord = "uchuaddon.prosecutorU.hard1"
        });
        preprocessor.Titles.Register(new RecordBuilder("uchuaddon", "prosecutorU.hard1")
        {
            Goal = 5
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "prosecutorU.hard2")
        {
            RelatedRole = ProsecutorU.MyRole,
            Goal = 100,
            Rank = TrophyLevel.Gold,
            RelatedRecord = "uchuaddon.prosecutorU.hard2"
        });
        preprocessor.Titles.Register(new RecordBuilder("uchuaddon", "prosecutorU.hard2")
        {
            Goal = 100
        });
        preprocessor.Titles.Register(new TitleBuilder("uchuaddon", "prosecutorU.challenge1")
        {
            RelatedRole = ProsecutorU.MyRole,
            Goal = 1,
            Rank = TrophyLevel.Rainbow
        });
    }

    public class Ability : AbstractPlayerUsurpableAbility, IPlayerAbility
    {
        int leftProsecute = NumOfProsecute;
        bool IsProsecute = false;
        
        int[] IPlayerAbility.AbilityArguments => [IsUsurped.AsInt()];
        public Ability(GamePlayer player, bool isUsurped) : base(player, isUsurped)
        {
            if (AmOwner)
            {
                Nebula.Utilities.Helpers.TextHudContent("ProsecutorUText", this, (tmPro) => tmPro.text = NebulaAPI.Language.Translate("role.prosecutorU.hudText") + ": " + leftProsecute, true);
            }
        }

        bool IPlayerAbility.BlockCallingEmergencyMeeting => !CanCallEmergencyMeeting;

        //private GamePlayer? target = null;

        [Local]
        void OnMeetingStart(MeetingStartEvent ev)　//Miraは神
        {
            IsProsecute = false;
            //target = null;

            var buttonManager = NebulaAPI.CurrentGame?.GetModule<MeetingPlayerButtonManager>();
            buttonManager?.RegisterMeetingAction(new(MeetingButton,p =>
            {
                leftProsecute--;
                IsProsecute = true;

                //target = p.MyPlayer;

                var meeting = MeetingHud.Instance;
                byte targetId = p.MyPlayer.PlayerId;

                if (meeting == null) return;

                RpcMeetingStateReset.Invoke();

                meeting.ModCastVote(MyPlayer.PlayerId, targetId, 100);
                
                foreach (var player in GamePlayer.AllPlayers)
                {
                    if (player.IsDead) continue; // 必要？
                    if (player == MyPlayer) continue;

                    meeting.ModCastVote(player.PlayerId, targetId, 0);
                }

                RpcHandMaterial.Invoke(targetId);

            },p => !p.MyPlayer.IsDead && !p.MyPlayer.AmOwner && leftProsecute > 0 && !IsProsecute && !PlayerControl.LocalPlayer.Data.IsDead && GameOperatorManager.Instance!.Run(new PlayerCanGuessPlayerLocalEvent(NebulaAPI.CurrentGame!.LocalPlayer, p.MyPlayer, true)).CanGuess));
        }

        [Local]
        void OnExiled(PlayerExiledEvent ev)
        {
            if (IsProsecute) // 強制追放したかどうかの有無を確認
            {
                if (ev.Player.IsTrueCrewmate && ProsecuteCrewmateCheck && MyPlayer.IsTrueCrewmate) // Swapperなどで追放先が変わる可能性もあるため追放者をチェックする。奪われた能力とかは例外にする。
                {
                    MyPlayer.VanillaPlayer.ModMarkAsExtraVictim(null, PlayerState.Suicide, PlayerState.Suicide);
                }

                prosecutePlayers.Add(ev.Player); // 記録

                if (!ev.Player.IsTrueCrewmate)
                {
                    AchievementUnLock.TitleUnLock("uchuaddon.prosecutorU.common1");
                    AchievementUnLock.TitleUnLock("uchuaddon.prosecutorU.hard1");
                    AchievementUnLock.TitleUnLock("uchuaddon.prosecutorU.hard2");
                }
                if (ev.Player == MyPlayer) AchievementUnLock.TitleUnLock("uchuaddon.prosecutorU.another2"); 
                if(ev.Player.IsTrueCrewmate) AchievementUnLock.TitleUnLock("uchuaddon.prosecutorU.another1");
                if(ev.Player.Role.Role == TunaU.MyRole || ev.Player.Modifiers.Any(m => m.Modifier == TunaModiU.MyRole)) AchievementUnLock.TitleUnLock("uchuaddon.prosecutorU.another3");
            }
        }

        private List<GamePlayer> prosecutePlayers = new List<GamePlayer>();

        [Local]
        void AchievementChallenge(GameEndEvent ev)
        {
            var impostors = GamePlayer.AllPlayers.Where(p => p.IsImpostor); 
            if (!impostors.All(im => prosecutePlayers.Contains(im))) return; // インポスターがプロセキュートされてるか。

            var exiledPlayers = GamePlayer.AllPlayers.Where(p => p.PlayerState == PlayerState.Exiled);
            if (!exiledPlayers.All(p => prosecutePlayers.Contains(p))) return; // 追放されたプレイヤーが全員自身の能力によるものか

            AchievementUnLock.TitleUnLock("uchuaddon.prosecutorU.challenge1");
        }

        static RemoteProcess RpcMeetingStateReset = new("RpcMeetingStateReset_Uchu", (_) =>
        {
            MeetingHud.Instance.ResetPlayerState();
        });

        static RemoteProcess<byte> RpcHandMaterial = new("RpcHandMaterial _Uchu", (targetId, _) =>
        {
            var targetVoteArea = MeetingHud.Instance.playerStates.FirstOrDefault(v => v.PlayerId == targetId);
            if (targetVoteArea == null) return;

            var judgeUsed = targetVoteArea.transform.Find("JudgeUsed");

            if (judgeUsed != null)
            {
                judgeUsed.gameObject.SetActive(true);
            }
        });
    }
}