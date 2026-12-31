using System;
using System.Collections.Generic;
using Destrospean.Utils;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Destrospean.AutoHorseMount.Interactions
{
    public class SetTravelPreference : ImmediateInteraction<Sim, Sim>
    {
        public class Definition : ImmediateInteractionDefinition<Sim, Sim, SetTravelPreference>
        {
            public TravelPreferences TravelPreference;

            public Definition()
            {
            }

            public Definition(TravelPreferences travelPreference)
            {
                TravelPreference = travelPreference;
            }
            
            public override void AddInteractions(InteractionObjectPair iop, Sim actor, Sim target, List<InteractionObjectPair> results)
            {
                foreach (TravelPreferences travelPreference in Enum.GetValues(typeof(TravelPreferences)))
                {
                    results.Add(new InteractionObjectPair(new Definition(travelPreference), target));
                }
            }

            public override InteractionInstance CreateInstance(ref InteractionInstanceParameters parameters)
            {
                var setTravelPreference = new SetTravelPreference
                    {
                        TravelPreference = TravelPreference
                    };
                setTravelPreference.Init(ref parameters);
                return setTravelPreference;
            }
            
            public override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair iop)
            {
                return Localization.LocalizeString(actor.IsFemale, LocalizationKey + "/Names:" + TravelPreference);
            }

            public override string[] GetPath(bool isFemale)
            {
                return new[]
                {
                    Localization.LocalizeString(isFemale, LocalizationKey + ":Path")
                };
            }
            
            public override bool Test(Sim actor, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
            {
                if (actor != target || !actor.IsHuman)
                {
                    return false;
                }
                if (SimTravelPreferences.TryGetValue(actor.SimDescription.SimDescriptionId, out var travelPreference) ? TravelPreference == travelPreference : TravelPreference == kDefaultTravelPreference)
                {
                    greyedOutTooltipCallback = CreateTooltipCallback(Localization.LocalizeString(actor.IsFemale, LocalizationKey + "/Tooltips:TravelPreferenceAlreadySelected", actor));
                    return false;
                }
                return true;
            }
        }

        public enum TravelPreferences
        {
            Vehicle = 1,
            Horse = 2
        }

        [Tunable]
        [TunableComment("The mode of travel each Sim prefers by default (options: Vehicle, Horse).")]
        public static TravelPreferences kDefaultTravelPreference = TravelPreferences.Vehicle;

        public static readonly string LocalizationKey = typeof(SetTravelPreference).GetLocalizationKey();

        [PersistableStatic(true)]
        public static Dictionary<ulong, TravelPreferences> SimTravelPreferences = new Dictionary<ulong, TravelPreferences>();
        
        public static InteractionDefinition Singleton = new Definition();
        
        public TravelPreferences TravelPreference;
        
        public override bool Run()
        {
            SimTravelPreferences[Actor.SimDescription.SimDescriptionId] = TravelPreference;
            return true;
        }
    }
}
