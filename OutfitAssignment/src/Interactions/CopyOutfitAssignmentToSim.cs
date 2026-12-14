using System;
using System.Collections.Generic;
using Destrospean.UI.Dialogs;
using Destrospean.Utils;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;

namespace Destrospean.OutfitAssignment.Interactions
{
    public class CopyOutfitAssignmentToSim : ImmediateInteraction<Sim, GameObject>
    {
        public class Definition : ImmediateInteractionDefinition<Sim, GameObject, CopyOutfitAssignmentToSim>
        {
            public bool TargetIsSim;

            public override string GetInteractionName(Sim actor, GameObject target, InteractionObjectPair iop)
            {
                var targetSim = target as Sim ?? actor;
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
                        Localization.LocalizeString(isFemale, sLocalizationKey + "/Paths:Individual")
                    };
            }

            public override bool Test(Sim actor, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
            {
                var targetSim = target as Sim ?? actor;
                return targetSim != null && Array.Exists(targetSim.GetSimDescription().GetAllOutfitAssignments(), x => !x.SpecialOutfitKey.StartsWith(targetSim.GetAssignedOutfitPrefix(true)));
            }
        }
        
        protected static readonly string sLocalizationKey = typeof(CopyOutfitAssignmentToSim).GetLocalizationKey();
        
        public static InteractionDefinition SimSingleton = new Definition
            {
                TargetIsSim = true
            };

        public static InteractionDefinition Singleton = new Definition();
        
        public override bool Run()
        {
            var sourceSim = Target as Sim ?? Actor;
            var sourceSpecialOutfitKey = "";
            if (!SimListDialog.ShowSimListDialog(out var destinationSimDescriptions, x => x != sourceSim.SimDescription && OutfitUtils.GetAgePrefix(x.Age, true) == OutfitUtils.GetAgePrefix(sourceSim.SimDescription.Age, true) && x.Gender == sourceSim.SimDescription.Gender && x.Species == sourceSim.SimDescription.Species, null, "Destrospean/OutfitAssignment/Dialogs/SimListDialog") || !InteractionInstanceTypeUtils.TryGetSelectedInteractionInstanceTypes(out var selectedInteractionInstanceTypes, Array.ConvertAll(Array.FindAll(sourceSim.SimDescription.GetAllOutfitAssignments(), x => !x.SpecialOutfitKey.StartsWith(sourceSim.GetAssignedOutfitPrefix(true))), x => Array.Find(InteractionInstanceTypeUtils.InteractionInstanceTypes, y => y.FullName == x.InteractionInstanceType))))
            {
                return true;
            }
            InteractionInstanceTypeUtils.CallbackTypes? entryCallbackType = null;
            InteractionInstanceTypeUtils.CallbackTypes? exitCallbackType = null;
            foreach (var interactionInstanceType in selectedInteractionInstanceTypes)
            {
                if (sourceSim.SimDescription.TryGetOutfitAssignment(interactionInstanceType, out var outfitAssignment, Actor.SimDescription) && sourceSpecialOutfitKey != outfitAssignment.SpecialOutfitKey)
                {
                    if (!string.IsNullOrEmpty(sourceSpecialOutfitKey))
                    {
                        return AssignOutfitToInteraction.NotifyMultipleOutfitsFound(sourceSim, sourceSim, false);
                    }
                    entryCallbackType = outfitAssignment.EntryCallbackType;
                    exitCallbackType = outfitAssignment.ExitCallbackType;
                    sourceSpecialOutfitKey = outfitAssignment.SpecialOutfitKey;
                }
            }
            if (AssignOutfitToInteraction.TryGetEntryCallbackType(sourceSim, ref entryCallbackType) && AssignOutfitToInteraction.TryGetExitCallbackType(sourceSim, ref exitCallbackType))
            {
                foreach (var destinationSimDescription in destinationSimDescriptions)
                {
                    var destinationSpecialOutfitKey = destinationSimDescription.GetAssignedOutfitPrefix() + DownloadContent.GenerateGUID();
                    if (OutfitAssignmentUtils.AssignedOutfits.ContainsKey(sourceSpecialOutfitKey))
                    {
                        if (OutfitAssignmentUtils.ShowPartOverrideListDialog(OutfitAssignmentUtils.AssignedOutfits[destinationSpecialOutfitKey] = new OutfitAssignmentUtils.AssignedOutfit(OutfitAssignmentUtils.AssignedOutfits[sourceSpecialOutfitKey]), out var partOverrides))
                        {
                            OutfitAssignmentUtils.AssignedOutfits[destinationSpecialOutfitKey].PartOverrides = new List<BodyTypes>(partOverrides);
                        }
                    }
                    else
                    {
                        destinationSimDescription.AddAssignedOutfit(new OutfitAssignmentUtils.AssignedOutfit(sourceSim.SimDescription.GetSpecialOutfit(sourceSpecialOutfitKey)), destinationSpecialOutfitKey);
                    }
                    foreach (var interactionInstanceType in selectedInteractionInstanceTypes)
                    {
                        destinationSimDescription.AssignOutfitToInteraction(destinationSpecialOutfitKey, interactionInstanceType, entryCallbackType ?? default, exitCallbackType ?? default, Actor.SimDescription);
                    }
                }
            }
            return true;
        }
    }
}
