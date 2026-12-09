using Destrospean.Utils;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Destrospean.HairTrouble;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Destrospean.HairTrouble.Interactions
{
    public class ShowOutfitHairData : ImmediateInteraction<Sim, Sim>
    {
        [DoesntRequireTuning]
        public class Definition : ImmediateInteractionDefinition<Sim, Sim, ShowOutfitHairData>
        {
            public override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
            {
                return Localization.LocalizeString(target.IsFemale, LocalizationKey + ":Name");
            }

            public override string[] GetPath(bool isFemale)
            {
                return new[]
                {
                    Localization.LocalizeString(isFemale, LocalizationKey.Replace("/ShowOutfitHairData", ":Path"))
                };
            }

            public override bool Test(Sim actor, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
            {
                return Settings.kShowCheatInteractions && !isAutonomous && SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState.ContainsKey(target.SimDescription.SimDescriptionId);
            }
        }

        public static readonly string LocalizationKey = typeof(ShowOutfitHairData).GetLocalizationKey();

        public static InteractionDefinition Singleton = new Definition();

        public override bool Run()
        {
            StyledNotification.Show(new StyledNotification.Format(SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[Target.SimDescription.SimDescriptionId].Find(x => Target.CurrentOutfitCategory == OutfitCategories.Special && x.SpecialOutfitKey == Target.GetCurrentSpecialOutfitKey() || x.Category == Target.CurrentOutfitCategory && x.Index == Target.CurrentOutfitIndex).ToString(), StyledNotification.NotificationStyle.kDebugAlert));
            return true;
        }
    }
}
