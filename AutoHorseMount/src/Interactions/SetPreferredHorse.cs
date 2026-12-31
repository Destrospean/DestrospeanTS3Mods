using System.Collections.Generic;
using Destrospean.Utils;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Destrospean.AutoHorseMount.Interactions
{
    public class SetPreferredHorse : ImmediateInteraction<Sim, Sim>
    {
        public class Definition : ImmediateInteractionDefinition<Sim, Sim, SetPreferredHorse>
        {
            public override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
            {
                return Localization.LocalizeString(target.IsFemale, LocalizationKey + ":Name");
            }
            
            public override bool Test(Sim actor, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
            {
                if (SimPreferredHorseMap.TryGetValue(actor.SimDescription.SimDescriptionId, out var horseSimDescriptionId) && target.SimDescription.SimDescriptionId == horseSimDescriptionId)
                {
                    return false;
                }
                return actor.IsHuman && target.IsHorse && target.SimDescription.AdultOrAbove && BorrowHorseSituation.IsPermittedToRide(actor, target);
            }
        }
        
        public static readonly string LocalizationKey = typeof(SetPreferredHorse).GetLocalizationKey();
        
        [PersistableStatic]
        public static Dictionary<ulong, ulong> SimPreferredHorseMap = new Dictionary<ulong, ulong>();
        
        public static InteractionDefinition Singleton = new Definition();
        
        public override bool Run()
        {
            SimPreferredHorseMap[Actor.SimDescription.SimDescriptionId] = Target.SimDescription.SimDescriptionId;
            return true;
        }
    }
}
