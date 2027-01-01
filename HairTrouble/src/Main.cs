extern alias NRaasMasterController;
extern alias NRaasMasterControllerCheats;
using System;
using System.Collections.Generic;
using Destrospean.Enums.HairTrouble;
using Destrospean.HairTrouble.Interactions;
using Destrospean.Misc;
using Destrospean.Utils;
using Destrospean.Utils.HairTrouble;
using NRaasMasterController::NRaas.MasterControllerSpace.CAS;
using NRaasMasterControllerCheats::NRaas.MasterControllerSpace.Sims.Basic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Destrospean.HairTrouble;
using Sims3.Gameplay.Destrospean.HairTrouble.Interactions;
using Sims3.Gameplay.Destrospean.Utils;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.CAS;
using Queries = Sims3.Gameplay.Queries;

namespace Destrospean.HairTrouble
{
    public class Main
    {
        [Tunable]
        protected static bool kInstantiator;
        
        static Main()
        {
            CommonUtils.ReplaceMethod<CASLogic.RemoveOutfitStep, Replacements.RemoveOutfitStep>(nameof(Replacements.RemoveOutfitStep.Apply));
            CommonUtils.ReplaceMethod<CASLogic.RemoveOutfitStep, Replacements.RemoveOutfitStep>(nameof(Replacements.RemoveOutfitStep.Undo));
            CommonUtils.ReplaceMethod<Genetics, Replacements>(nameof(Replacements.InheritHairColor));
            CommonUtils.ReplaceMethod<CASHair, Replacements>(nameof(Replacements.PopulateTypesGrid));
            CommonUtils.ReplaceMethod<Replacements, Sim>(nameof(Replacements.MarkUserDirectedClothingChange_Original), nameof(Replacements.MarkUserDirectedClothingChange));
            CommonUtils.ReplaceMethod<Sim, Replacements>(nameof(Replacements.MarkUserDirectedClothingChange));
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                switch (assembly.GetName().Name)
                {
                    case "Destrospean.ExpandedHouseholdStaff":
                        IntegrateExpandedHouseholdStaff();
                        break;
                    case "Destrospean.OutfitAssignment":
                        IntegrateOutfitAssignment();
                        break;
                    case "NRaasMasterController":
                        IntegrateNRaasMasterController();
                        break;
                    case "NRaasMasterControllerCheats":
                        IntegrateNRaasMasterControllerCheats();
                        break;
                }
            }
            var listeners = new List<EventListener>();
            World.OnObjectPlacedInLotEventHandler += (sender, e) => DebugUtils.TryDisplayScriptError(() =>
                {
                    if (e is World.OnObjectPlacedInLotEventArgs onObjectPlacedInLotEventArgs)
                    {
                        AddInteractions(GameObject.GetObject(onObjectPlacedInLotEventArgs.ObjectId) as Mirror);
                    }
                });
            World.sOnWorldLoadFinishedEventHandler += (sender, e) => DebugUtils.TryDisplayScriptError(() =>
                {
                    ((HudModel)Responder.Instance.HudModel).SimAppearanceChanged += OnSimAppearanceChanged;
                    foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (assembly.GetType("Destrospean.HairTrouble.Data") != null)
                        {
                            FileUtils.LoadXml(FileUtils.ExtractFromTuning(assembly.GetName().Name), false);
                        }
                    }
                    foreach (var mirror in Queries.GetObjects<Mirror>())
                    {
                        AddInteractions(mirror);
                    }
                    foreach (var sim in Queries.GetObjects<Sim>())
                    {
                        AddInteractions(sim);
                        FixUpHairData(sim.SimDescription);
                    }
                    listeners.Add(EventTracker.AddListener(EventTypeId.kExitInWorldSubState, evt => DebugUtils.TryDisplayScriptError(() =>
                        {
                            if (((InWorldSubStateEvent)evt).State is CASModeState)
                            {
                                foreach (var sim in Queries.GetObjects<Sim>())
                                {
                                    FixUpOutfitHairData(sim.SimDescription);
                                }
                                SimHairGrowth.OutfitsRemoved.Clear();
                            }
                            return ListenerAction.Keep;
                        }, out var retVal) ? ListenerAction.Keep : retVal));
                    listeners.Add(EventTracker.AddListener(EventTypeId.kSimDescriptionDisposed, evt => DebugUtils.TryDisplayScriptError(() =>
                        {
                            if (evt is SimDescriptionEvent simDescriptionEvent && SimDescription.GetIMiniSimDescription(simDescriptionEvent.SimDescription.SimDescriptionId) == null)
                            {
                                simDescriptionEvent.SimDescription.ClearOriginalOverallHairColors();
                                if (SimHairGrowth.HairGrowthScriptTasks.TryGetValue(simDescriptionEvent.SimDescription.SimDescriptionId, out var hairGrowthScriptTask))
                                {
                                    hairGrowthScriptTask.Stop();
                                }
                                SimHairGrowth.HairGrowthScriptTasks.Remove(simDescriptionEvent.SimDescription.SimDescriptionId);
                                SimHairGrowth.HairGrowthStates.Remove(simDescriptionEvent.SimDescription.SimDescriptionId);
                                SimHairGrowth.PreferredHairGrowthStates.Remove(simDescriptionEvent.SimDescription.SimDescriptionId);
                                SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState.Remove(simDescriptionEvent.SimDescription.SimDescriptionId);
                                SimHairGrowth.TimesOfLastHairGrowth.Remove(simDescriptionEvent.SimDescription.SimDescriptionId);
                                var keysToRemoveBy = new List<string>();
                                foreach (var entry in SimHairGrowth.PreferredHairstylesBySpecialOutfitAndGrowthState)
                                {
                                    if (entry.Value.SimDescriptionId == simDescriptionEvent.SimDescription.SimDescriptionId)
                                    {
                                        keysToRemoveBy.Add(entry.Key);
                                    }
                                }
                                foreach (var key in keysToRemoveBy)
                                {
                                    SimHairGrowth.PreferredHairstylesBySpecialOutfitAndGrowthState.Remove(key);
                                }
                            }
                            return ListenerAction.Keep;
                        }, out var retVal) ? ListenerAction.Keep : retVal));
                    listeners.Add(EventTracker.AddListener(EventTypeId.kSimInstantiated, evt => DebugUtils.TryDisplayScriptError(() =>
                        {
                            if (evt.TargetObject is Sim sim)
                            {
                                AddInteractions(sim);
                                FixUpHairData(sim.SimDescription);
                            }
                            return ListenerAction.Keep;
                        }, out var retVal) ? ListenerAction.Keep : retVal));
                });
            World.sOnWorldQuitEventHandler += (sender, e) =>
                {
                    ((HudModel)Responder.Instance.HudModel).SimAppearanceChanged -= OnSimAppearanceChanged;
                    foreach (var hairGrowthScriptTask in SimHairGrowth.HairGrowthScriptTasks.Values)
                    {
                        hairGrowthScriptTask.Stop();
                    }
                    SimHairGrowth.HairGrowthScriptTasks.Clear();
                    foreach (var listener in listeners)
                    {
                        EventTracker.RemoveListener(listener);
                    }
                    listeners.Clear();
                };
        }
        
        public static void AddInteractions(Mirror mirror)
        {
            if (mirror == null)
            {
                return;
            }
            mirror.AddInteraction(CutOwnHair.Singleton, true);
            mirror.AddInteraction(StyleOwnHair.Singleton, true);
            mirror.AddInteraction(RemoveHairDye.Singleton, true);
            mirror.AddInteraction(ClassifyHairstyles.Singleton, true);
            mirror.AddInteraction(ImportHairClassificationCollection.Singleton, true);
            mirror.AddInteraction(ExportHairClassificationCollection.Singleton, true);
            mirror.AddInteraction(DeleteHairClassificationCollection.Singleton, true);
        }

        public static void AddInteractions(Sim sim)
        {
            if (sim == null)
            {
                return;
            }
            sim.AddInteraction(ShowOutfitHairData.Singleton, true);
            sim.AddInteraction(ResetOriginalHair.Singleton, true);
            sim.AddInteraction(IncrementHairGrowthState.Singleton, true);
            sim.AddInteraction(DecrementHairGrowthState.Singleton, true);
        }
        
        public static void FixUpHairData(SimDescription simDescription)
        {
            if (simDescription == null)
            {
                return;
            }
            simDescription.InitOriginalOverallHairColors();
            FixUpOutfitHairData(simDescription);
            if (SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState.TryGetValue(simDescription.SimDescriptionId, out var outfitHairDataList))
            {
                foreach (var outfitHairData in outfitHairDataList)
                {
                    if (outfitHairData.Category == OutfitCategories.Special && outfitHairData.SpecialOutfitKey == 0u)
                    {
                        outfitHairData.SpecialOutfitKey = simDescription.GetSpecialOutfitKeyForIndex(outfitHairData.Index);
                    }
                }
            }
            var initialHairGrowthState = simDescription.GetHairGrowthState();
            if (!SimHairGrowth.PreferredHairGrowthStates.ContainsKey(simDescription.SimDescriptionId))
            {
                SimHairGrowth.PreferredHairGrowthStates[simDescription.SimDescriptionId] = initialHairGrowthState;
            }
            if (SimHairGrowth.HairGrowthScriptTasks.TryGetValue(simDescription.SimDescriptionId, out var hairGrowthScriptTask))
            {
                hairGrowthScriptTask.Stop();
            }
            SimHairGrowth.HairGrowthScriptTasks[simDescription.SimDescriptionId] = new ActionScriptTaskRepeating(() =>
                {
                    var deltaTicks = SimClock.CurrentTicks - (SimHairGrowth.TimesOfLastHairGrowth.TryGetValue(simDescription.SimDescriptionId, out var timeOfLastHairGrowth) ? timeOfLastHairGrowth : SimHairGrowth.TimesOfLastHairGrowth[simDescription.SimDescriptionId] = SimClock.CurrentTicks);
                    if (Settings.kEnableHairGrowth && (Settings.kEnableHairGrowthForInactiveSims && simDescription.Household != Household.ActiveHousehold && (!SimHairGrowth.PreferredHairGrowthStates.TryGetValue(simDescription.SimDescriptionId, out var preferredHairGrowthState) || preferredHairGrowthState > simDescription.GetHairGrowthState()) || simDescription.Household == Household.ActiveHousehold) && deltaTicks >= SimClock.ConvertToTicks(Settings.kHairGrowthInterval, Settings.kHairGrowthIntervalUnit))
                    {
                        SimHairGrowth.TimesOfLastHairGrowth[simDescription.SimDescriptionId] = SimClock.CurrentTicks;
                        simDescription.IncrementHairGrowthState();
                    }
                });
            SimHairGrowth.HairGrowthScriptTasks[simDescription.SimDescriptionId].Start();
        }
        
        public static void FixUpOutfitHairData(SimDescription simDescription)
        {
            simDescription.HasRootsShowing();
            if (!SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState.TryGetValue(simDescription.SimDescriptionId, out var outfitHairDataList))
            {
                outfitHairDataList = SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[simDescription.SimDescriptionId] = new List<SimHairGrowth.OutfitHairData>();
            }
            foreach (var outfitCategory in simDescription.ListOfCategories)
            {
                if (outfitCategory == OutfitCategories.Special)
                {
                    foreach (var outfitHairData in outfitHairDataList.FindAll(x => x.Category == outfitCategory))
                    {
                        var index = simDescription.GetSpecialOutfitIndexFromKey(outfitHairData.SpecialOutfitKey);
                        if (index == -1)
                        {
                            continue;
                        }
                        var outfit = simDescription.GetOutfit(outfitCategory, index);
                        var hairstyle = Array.Find(outfit.Parts, x => x.BodyType == BodyTypes.Hair);
                        outfitHairData.CurrentHairstyle = hairstyle;
                        outfitHairData.CurrentHatPreset = outfit.GetPartPreset(hairstyle.Key);
                        outfitHairData.OutfitKey = outfit.Key;
                        break;
                    }
                    continue;
                }
                foreach (var outfitHairData in outfitHairDataList.FindAll(x => x.Category == outfitCategory))
                {
                    var outfitIndex = 0;
                    foreach (SimOutfit outfit in simDescription.GetOutfits(outfitCategory))
                    {
                        if (outfitIndex++ == outfitHairData.Index)
                        {
                            var hairstyle = Array.Find(outfit.Parts, x => x.BodyType == BodyTypes.Hair);
                            outfitHairData.CurrentHairstyle = hairstyle;
                            outfitHairData.CurrentHatPreset = outfit.GetPartPreset(hairstyle.Key);
                            outfitHairData.OutfitKey = outfit.Key;
                            break;
                        }
                    }
                }
            }
            foreach (var outfitCategory in simDescription.ListOfCategories)
            {
                var outfitIndex = 0;
                foreach (SimOutfit outfit in simDescription.GetOutfits(outfitCategory))
                {
                    var index = outfitHairDataList.FindIndex(x => x.Category == outfitCategory && x.Index == outfitIndex);
                    if (index == -1)
                    {
                        index = outfitHairDataList.Count;
                        outfitHairDataList.Add(new SimHairGrowth.OutfitHairData(simDescription, outfit, outfitCategory, outfitIndex));
                    }
                    var hairstyle = Array.Find(outfit.Parts, x => x.BodyType == BodyTypes.Hair);
                    outfitHairDataList[index].CurrentHairstyle = hairstyle;
                    outfitHairDataList[index].CurrentHatPreset = outfit.GetPartPreset(hairstyle.Key);
                    outfitHairDataList[index].OutfitKey = outfit.Key;
                    outfitIndex++;
                }
            }
        }
        
        public static void IntegrateExpandedHouseholdStaff()
        {
            ExpandedHouseholdStaffIntegration.Init();
        }

        public static void IntegrateNRaasMasterController()
        {
            NRaasMasterControllerIntegration.Init();
            CommonUtils.ReplaceMethod<CASHairEx, Replacements>(nameof(Replacements.PopulateTypesGrid));
        }

        public static void IntegrateNRaasMasterControllerCheats()
        {
            CommonUtils.ReplaceMethod<RemoveOutfit, Replacements.RemoveOutfit>(nameof(Replacements.RemoveOutfit.Run));
        }

        public static void IntegrateOutfitAssignment()
        {
            OutfitAssignmentIntegration.Init();
        }

        public static void OnSimAppearanceChanged(ObjectGuid objectGuid)
        {
            if (GameStates.IsCasState)
            {
                return;
            }
            var simDescription = GameObject.GetObject<Sim>(objectGuid).SimDescription;
            if (simDescription == null)
            {
                return;
            }
            var hairGrowthStates = HairGrowthStates.Unknown;
            if (Settings.kEnforceHairClassifications && (Settings.kEnableHairGrowthForInactiveSims || simDescription.Household == Household.ActiveHousehold) && Array.Exists((simDescription.CreatedSim?.CurrentOutfit ?? simDescription.GetOutfit(OutfitCategories.Everyday, 0)).Parts, x => x.BodyType == BodyTypes.Hair && x.TryGetHairGrowthState(out hairGrowthStates) && (hairGrowthStates & simDescription.GetHairGrowthState()) == HairGrowthStates.Unknown))
            {
                simDescription.SetHairGrowthState(simDescription.Household != Household.ActiveHousehold && SimHairGrowth.PreferredHairGrowthStates.TryGetValue(simDescription.SimDescriptionId, out var preferredHairGrowthState) && preferredHairGrowthState < hairGrowthStates && (preferredHairGrowthState & hairGrowthStates) == HairGrowthStates.Unknown ? preferredHairGrowthState : hairGrowthStates.GetLongestHairGrowthState(), usePreferredHairstyle: true);
                return;
            }
            FixUpOutfitHairData(simDescription);
        }
    }
}
