using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Color = UnityEngine.Color;
using Image = Virial.Media.Image;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

namespace Hori.Scripts.Role.Modifier;

public class HousingU : DefinedAllocatableModifierTemplate, DefinedModifier, DefinedAllocatableModifier
{
    private HousingU() : base("housingU", "HSG", new(138, 130, 129))
    {
        ConfigurationHolder?.AddTags(AddonConfigurationTags.TagUchuAddon);
    }

    RuntimeModifier RuntimeAssignableGenerator<RuntimeModifier>.CreateInstance(GamePlayer player, int[] arguments) => new Instance(player);



    static public HousingU MyRole = new HousingU();

    static internal Image IconImage = NebulaAPI.AddonAsset.GetResource("RoleIcon/Housing.png")!.AsImage(90f)!;
    Image? DefinedAssignable.IconImage => IconImage;

    public class Instance : RuntimeAssignableTemplate, RuntimeModifier
    {
        DefinedModifier RuntimeModifier.Modifier => MyRole;

        ReportButtonBlockAbility? reportButtonBlockAbility;

        IEnumerable<IPlayerAbility?> RuntimeAssignable.MyAbilities => [reportButtonBlockAbility];

        public Instance(GamePlayer player) : base(player)
        {
            if (AmOwner)
            {
                reportButtonBlockAbility = new ReportButtonBlockAbility(MyPlayer);
            }
        }

        void RuntimeAssignable.OnActivated()
        {

        }

        void RuntimeAssignable.DecorateNameConstantly(ref string name, bool canSeeAllInfo, bool inEndScene)
        {
            if (AmOwner || canSeeAllInfo) name += MyRole.GetRoleIconTagSmall();
        }
    }
}