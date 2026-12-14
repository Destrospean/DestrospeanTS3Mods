using System;
using System.Collections.Generic;
using Destrospean.Misc;
using Destrospean.UI.Dialogs;
using Destrospean.Utils;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Destrospean.OutfitAssignment.Interactions
{
    public class AssignOutfitCategoryToInteraction : ImmediateInteraction<Sim, GameObject>
    {
        public class Definition : ImmediateInteractionDefinition<Sim, GameObject, AssignOutfitCategoryToInteraction>
        {
            public bool IsGlobal;

            public bool TargetIsSim;

            public override string GetInteractionName(Sim actor, GameObject target, InteractionObjectPair iop)
            {
                var targetSim = IsGlobal ? null : target as Sim ?? actor;
                return Localization.LocalizeString(targetSim != null && targetSim.IsFemale, sLocalizationKey + ":Name");
            }

            public override string[] GetPath(bool isFemale)
            {
                var basePath = Localization.LocalizeString(isFemale, sLocalizationKey + "/Paths:Base");
                return TargetIsSim ? new[]
                    {
                        basePath
                    } : new[]
                    {
                        basePath,
                        Localization.LocalizeString(isFemale, sLocalizationKey + "/Paths:" + (IsGlobal ? "Global" : "Individual"))
                    };
            }

            public override bool Test(Sim actor, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
            {
                var targetSim = target as Sim;
                return targetSim == null || targetSim.SimDescription != null && targetSim.IsHuman;
            }
        }

        protected static readonly string sLocalizationKey = typeof(AssignOutfitCategoryToInteraction).GetLocalizationKey();
        
        public static InteractionDefinition GlobalOutfitSingleton = new Definition
            {
                IsGlobal = true
            };

        public static InteractionDefinition SimSingleton = new Definition
            {
                TargetIsSim = true
            };

        public static InteractionDefinition Singleton = new Definition();
        
        public override bool Run()
        {
            var definition = (Definition)InteractionDefinition;
            return definition.IsGlobal ? AssignOutfitToInteraction.HandleGlobalOutfit(Actor, RunInternal, false) : RunInternal(definition.IsGlobal, false, Actor, Target);
        }

        public static bool RunInternal(bool isGlobal, bool isPartial, Sim actor, GameObject target)
        {
            var targetSim = isGlobal ? null : target as Sim ?? actor;
            InteractionInstanceTypeUtils.CallbackTypes? entryCallbackType = null;
            InteractionInstanceTypeUtils.CallbackTypes? exitCallbackType = null;
            var outfitCategory = OutfitCategories.Everyday;
            if (InteractionInstanceTypeUtils.TryGetSelectedInteractionInstanceTypes(out var selectedInteractionInstanceTypes) && AssignOutfitToInteraction.TryGetEntryCallbackType(targetSim, ref entryCallbackType) && AssignOutfitToInteraction.TryGetExitCallbackType(targetSim, ref exitCallbackType) && TryGetOutfitCategory(targetSim, ref outfitCategory))
            {
                foreach (var interactionInstanceType in selectedInteractionInstanceTypes)
                {
                    targetSim.GetSimDescription().AssignOutfitToInteraction((targetSim?.GetAssignedOutfitPrefix(true) ?? actor.GetGlobalAssignedOutfitPrefix(true)) + outfitCategory, interactionInstanceType, entryCallbackType ?? default, exitCallbackType ?? default, actor.SimDescription);
                }
            }
            else if (isGlobal)
            {
                AssignOutfitToInteraction.HandleGlobalOutfit(Sim.ActiveActor, RunInternal, false);
            }
            return true;
        }

        public static bool TryGetOutfitCategory(Sim sim, ref OutfitCategories outfitCategory)
        {
            const string entryKey = "Destrospean/OutfitAssignment/Dialogs/OutfitCategoryDialog";
            if (ComboSelectionDialog.Show(Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + ":Title"), new SortedDictionary<string, object>(new DummyComparer())
                {
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:None"),
                        nameof(OutfitCategories.None)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Everyday"),
                        nameof(OutfitCategories.Everyday)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Formalwear"),
                        nameof(OutfitCategories.Formalwear)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Sleepwear"),
                        nameof(OutfitCategories.Sleepwear)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Swimwear"),
                        nameof(OutfitCategories.Swimwear)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Athletic"),
                        nameof(OutfitCategories.Athletic)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Career"),
                        nameof(OutfitCategories.Career)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Outerwear"),
                        nameof(OutfitCategories.Outerwear)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:MartialArts"),
                        nameof(OutfitCategories.MartialArts)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Naked"),
                        nameof(OutfitCategories.Naked)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:Singed"),
                        nameof(OutfitCategories.Singed)
                    },
                    {
                        Localization.LocalizeString(sim != null && sim.IsFemale, entryKey + "/Options:SkinnyDippingTowel"),
                        nameof(OutfitCategories.SkinnyDippingTowel)
                    }
                }, outfitCategory.ToString()) is string text)
            {
                outfitCategory = (OutfitCategories)Enum.Parse(typeof(OutfitCategories), text);
                return true;
            }
            return false;
        }
    }
}
