using System.Collections;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.UI;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.CAS;

namespace Destrospean.Utils
{
    public static class OutfitExtensions
    {
        public delegate bool EditSpecialOutfitFunc(Sim sim, string specialOutfitKey);
        
        public delegate SimOutfit OutfitFunc(SimBuilder simBuilder, OutfitCategories outfitCategory, int outfitIndex);

        public static EditSpecialOutfitFunc EditSpecialOutfit = (sim, specialOutfitKey) =>
            {
                var simDescription = sim.SimDescription;
                if (!simDescription.HasSpecialOutfit(specialOutfitKey))
                {
                    simDescription.AddSpecialOutfit(simDescription.GetOutfit(OutfitCategories.Everyday, 0), specialOutfitKey);
                }
                var previousOutfitCategory = sim.CurrentOutfitCategory;
                var previousOutfitIndex = sim.CurrentOutfitIndex;
                simDescription.AddOutfit(simDescription.GetSpecialOutfit(specialOutfitKey), OutfitCategories.Everyday, 0);
                simDescription.RemoveSpecialOutfit(specialOutfitKey);
                sim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday, 0);
                var casLogic = CASLogic.GetSingleton();
                casLogic.ShowUI += OnShowUI;
                casLogic.UseTempSimDesc = true;
                casLogic.LoadSim(simDescription, sim.CurrentOutfitCategory, sim.CurrentOutfitIndex);
                CASChangeReporter.Instance.ClearChanges();
                GameStates.TransitionToCASStylistMode();
                while (GameStates.NextInWorldStateId != InWorldState.SubState.LiveMode)
                {
                    Simulator.Sleep(0u);
                }
                CASChangeReporter.Instance.SendChangedEvents(sim);
                casLogic.ShowUI -= OnShowUI;
                simDescription.AddSpecialOutfit(simDescription.GetOutfit(OutfitCategories.Everyday, 0), specialOutfitKey);
                simDescription.RemoveOutfit(OutfitCategories.Everyday, 0, true);
                sim.SwitchToOutfitWithoutSpin(previousOutfitCategory, previousOutfitIndex);
                return !CASChangeReporter.Instance.CasCancelled;
            };

        public static void ApplyToAllOutfits(this SimDescription simDescription, OutfitFunc outfitFunc, bool spin = false)
        {
            using (var simBuilder = new SimBuilder())
            {
                simBuilder.UseCompression = true;
                simDescription.ApplyToAllOutfits(simBuilder, outfitFunc, spin);
            }
        }

        public static void ApplyToAllOutfits(this SimDescription simDescription, SimBuilder simBuilder, OutfitFunc outfitFunc, bool spin = false)
        {
            var lastOutfitCategory = OutfitCategories.None;
            var lastOutfitIndex = 0;
            const OutfitCategories tempOutfitCategory = OutfitCategories.Everyday;
            var tempOutfitIndex = simDescription.GetOutfitCount(tempOutfitCategory);
            if (simDescription.CreatedSim != null)
            {
                lastOutfitCategory = simDescription.CreatedSim.CurrentOutfitCategory;
                lastOutfitIndex = simDescription.CreatedSim.CurrentOutfitIndex;
                if (spin)
                {
                    simDescription.AddOutfit(new SimOutfit(simDescription.CreatedSim.CurrentOutfit.Key), tempOutfitCategory);
                    simDescription.CreatedSim.SwitchToOutfitWithoutSpin(tempOutfitCategory, tempOutfitIndex);
                    var outfit = outfitFunc(simBuilder, lastOutfitCategory, lastOutfitIndex);
                    if (outfit.IsValid)
                    {
                        simDescription.ReplaceOutfit(lastOutfitCategory, lastOutfitIndex, outfit);
                    }
                }
            }
            foreach (var outfitCategory in simDescription.ListOfCategories)
            {
                if (simDescription.Outfits[outfitCategory] is ArrayList outfits)
                {
                    for (var i = outfits.Count - 1; i > -1; i--)
                    {
                        if (simDescription.CreatedSim == null || outfitCategory != lastOutfitCategory || i != lastOutfitIndex || !spin)
                        {
                            simDescription.ReplaceOutfit(outfitCategory, i, outfitFunc(simBuilder, outfitCategory, i));
                        }
                    }
                }
            }
            if (spin && simDescription.CreatedSim != null)
            {
                using (var switchOutfitHelper = new Sim.SwitchOutfitHelper(simDescription.CreatedSim, Sim.ClothesChangeReason.Force, lastOutfitCategory, lastOutfitIndex, false))
                {
                    simDescription.CreatedSim.SwitchToOutfitWithSpin(switchOutfitHelper);
                }
                simDescription.RemoveOutfit(tempOutfitCategory, tempOutfitIndex, true);
                ((HudModel)Responder.Instance.HudModel).NotifySimChanged(simDescription.CreatedSim.ObjectId);
                return;
            }
            if (simDescription.CreatedSim == null)
            {
                return;
            }
            simDescription.CreatedSim.UpdateOutfitInfo();
            simDescription.CreatedSim.RefreshCurrentOutfit(false);
            ((HudModel)Responder.Instance.HudModel).NotifySimChanged(simDescription.CreatedSim.ObjectId);
        }

        public static void OnShowUI(bool toShow)
        {
            if (!toShow)
            {
                return;
            }
            var casDresserSheet = CASDresserSheet.gSingleton;
            if (casDresserSheet == null || casDresserSheet.mButtons == null)
            {
                return;
            }
            for (var i = 1; i < casDresserSheet.mButtons.Length; i++)
            {
                if (casDresserSheet.mButtons[i] != null)
                {
                    casDresserSheet.mButtons[i].Visible = false;
                }
                if (casDresserSheet.mButtonText[i] != null)
                {
                    casDresserSheet.mButtonText[i].Visible = false;
                }
            }
            var casDresserClothing = CASDresserClothing.gSingleton;
            if (casDresserClothing == null || casDresserClothing.mOutfitButtons == null || casDresserClothing.mDeleteOutfitButtons == null)
            {
                return;
            }
            for (var i = 1; i < casDresserClothing.mOutfitButtons.Length; i++)
            {
                casDresserClothing.mOutfitButtons[i].Visible = false;
                casDresserClothing.mDeleteOutfitButtons[i].Visible = false;
            }
            casDresserClothing.mAddOutfitButton.Visible = false;
        }

        public static void PrepareForOutfit(this SimBuilder simBuilder, SimOutfit outfit)
        {
            simBuilder.Clear();
            OutfitUtils.SetAutomaticModifiers(simBuilder);
            OutfitUtils.SetOutfit(simBuilder, outfit, null);
        }

        public static void ReplaceOutfit(this SimDescription simDescription, OutfitCategories outfitCategory, int outfitIndex, SimOutfit newOutfit)
        {
            if (newOutfit != null && newOutfit.IsValid)
            {
                simDescription.RemoveOutfitInternal(outfitCategory, outfitIndex, true, simDescription.IsUsingMaternityOutfits);
                simDescription.AddOutfitInternal(newOutfit, outfitCategory, outfitIndex, simDescription.IsUsingMaternityOutfits, false);
            }
        }
        
        public static void TurnIntoMannequin(this SimDescription simDescription)
        {
            simDescription.ActiveBodyHairColor = Genetics.Black1[0];
            simDescription.ActiveEyebrowColor = Genetics.Black1[0];
            simDescription.ActiveFacialHairColors = Genetics.Black1;
            simDescription.ActiveHairColors = Genetics.Black1;
            simDescription.SkinToneKey = new ResourceKey(0x4AC87CCEBDD2B1A2, 0x0354796A, 0x00000000);
            simDescription.SkinToneIndex = 0.28f;
            simDescription.ApplyToAllOutfits((simBuilder, outfitCategory, outfitIndex) =>
                {
                    simBuilder.PrepareForOutfit(simDescription.GetOutfit(outfitCategory, outfitIndex));
                    simBuilder.RemoveParts(BodyTypes.Hair, BodyTypes.Beard, BodyTypes.Eyebrows, BodyTypes.BodyHairUpperChest, BodyTypes.BodyHairStomach, BodyTypes.BodyHairLowerBack, BodyTypes.BodyHairUpperBack, BodyTypes.BodyHairFullBack, BodyTypes.BodyHairForearms, BodyTypes.BodyHairCalves, BodyTypes.BodyHairFeet);
                    simBuilder.AddPart(new ResourceKey(ResourceUtils.HashString64(simDescription.Toddler ? "puhairnone" : (simDescription.Teen ? "a" : OutfitUtils.GetAgePrefix(simDescription.Age, true)) + OutfitUtils.GetGenderPrefix(simDescription.Gender) + "hairep08hairless"), 0x034AEECB, 0x00000000));
                    simBuilder.AddPart(new ResourceKey(ResourceUtils.HashString64((simDescription.TeenOrAbove ? "a" : OutfitUtils.GetAgePrefix(simDescription.Age)) + OutfitUtils.GetGenderPrefix(simDescription.Gender) + "makeupeyebrowsep08hairless"), 0x034AEECB, 0x00000000));
                    simBuilder.ClearBlends();
                    simBuilder.SkinTone = simDescription.SkinToneKey;
                    simBuilder.SkinToneIndex = simDescription.SkinToneIndex;
                    OutfitUtils.InjectBodyHairColor(simBuilder, simDescription.ActiveBodyHairColor);
                    OutfitUtils.InjectEyeBrowHairColor(simBuilder, simDescription.ActiveEyebrowColor);
                    OutfitUtils.InjectHairColor(simBuilder, simDescription.ActiveFacialHairColors, BodyTypes.Beard);
                    OutfitUtils.InjectHairColor(simBuilder, simDescription.ActiveHairColors, BodyTypes.Hair);
                    return new SimOutfit(simBuilder.CacheOutfit($"TurnIntoMannequin_{simDescription.SimDescriptionId}"));
                });
        }
    }
}
