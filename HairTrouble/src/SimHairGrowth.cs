using System;
using System.Collections.Generic;
using Destrospean.Enums.HairTrouble;
using Destrospean.Misc;
using Destrospean.UI.Columns.HairTrouble;
using Destrospean.Utils;
using Destrospean.Utils.HairTrouble;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using ObjectPickerDialog = Destrospean.UI.Dialogs.ObjectPickerDialog;

namespace Destrospean.HairTrouble
{
    public static class SimHairGrowth
    {
        [Persistable]
        public class OutfitHairData
        {
            private ResourceKey mOutfitKey;
            
            public OutfitCategories Category;
            
            public CASPart? CurrentHairstyle
            {
                get => HairGrowthStates.TryGetValue(SimDescriptionId, out var hairGrowthState) && PreferredHairstylesByGrowthState.TryGetValue(hairGrowthState, out var hairstyle) ? hairstyle : (CASPart?)null;
                set
                {
                    if ((HairGrowthStates.TryGetValue(SimDescriptionId, out var hairGrowthState) || (SimDescription.Find(SimDescriptionId)?.TryGetHairGrowthState(out hairGrowthState) ?? false)) && value != null)
                    {
                        PreferredHairstylesByGrowthState[hairGrowthState] = value.Value;
                    }
                }
            }
            
            public string CurrentHatPreset
            {
                get => HairGrowthStates.TryGetValue(SimDescriptionId, out var hairGrowthState) && PreferredHatPresetsByGrowthState.TryGetValue(hairGrowthState, out var preset) ? preset : null;
                set
                {
                    if ((HairGrowthStates.TryGetValue(SimDescriptionId, out var hairGrowthState) || (SimDescription.Find(SimDescriptionId)?.TryGetHairGrowthState(out hairGrowthState) ?? false)) && value != null)
                    {
                        PreferredHatPresetsByGrowthState[hairGrowthState] = value;
                    }
                }
            }

            public int Index;
            
            public ResourceKey OutfitKey
            {
                get => mOutfitKey;
                set => mOutfitKey = value;
            }

            public Dictionary<HairGrowthStates, CASPart> PreferredHairstylesByGrowthState = new Dictionary<HairGrowthStates, CASPart>();
            
            public Dictionary<HairGrowthStates, string> PreferredHatPresetsByGrowthState = new Dictionary<HairGrowthStates, string>();
            
            public ulong SimDescriptionId;
            
            public uint SpecialOutfitKey;
            
            public OutfitHairData()
            {
            }
            
            public OutfitHairData(SimDescription simDescription, SimOutfit outfit, OutfitCategories category, int index) : this(simDescription.SimDescriptionId, outfit.Key, category, index)
            {
            }
            
            public OutfitHairData(ulong simDescriptionId, ResourceKey outfitKey, OutfitCategories category, int index)
            {
                Category = category;
                Index = index;
                OutfitKey = outfitKey;
                SimDescriptionId = simDescriptionId;
                if (category == OutfitCategories.Special)
                {
                    SpecialOutfitKey = SimDescription.Find(simDescriptionId)?.GetSpecialOutfitKeyForIndex(index) ?? 0u;
                }
            }

            public override string ToString()
            {
                var text = "Sim Description ID: " + SimDescriptionId;
                var simDescription = SimDescription.Find(SimDescriptionId);
                if (simDescription != null)
                {
                    text += "\nSim Full Name: " + simDescription;
                    text += "\nHas Dyed Hair: " + !simDescription.HasOriginalHairColors();
                    text += "\nRoots Showing: " + simDescription.HasRootsShowing();
                }
                if (SpecialOutfitKey == 0u)
                {
                    text += "\nOutfit Category: " + Category;
                    text += "\nOutfit Index: " + Index;
                }
                else
                {
                    text += "\nSpecial Outfit Key: " + SpecialOutfitKey;
                }
                text += "\nPreferred Hairstyles:";
                var entries = new List<KeyValuePair<HairGrowthStates, CASPart>>();
                foreach (var entry in PreferredHairstylesByGrowthState)
                {
                    entries.Add(entry);
                }
                entries.Sort((a, b) => a.Key.CompareTo(b.Key));
                var entryKey = typeof(ObjectPickerDialog).GetLocalizationKey().Replace(nameof(ObjectPickerDialog), "HairGrowthStateMapDialog/Options/HairGrowthState:");
                foreach (var entry in entries)
                {
                    text += "\n  " + Localization.LocalizeString(entryKey + entry.Key) + ": " + entry.Value.Key;
                }
                return text;
            }
        }

        [PersistableStatic(true)]
        private static Dictionary<string, HairGrowthStates> sHairGrowthStateMap = new Dictionary<string, HairGrowthStates>();
               
        public static Dictionary<string, HairGrowthStates> HairClassifications => sHairGrowthStateMap;
        
        public static Dictionary<ulong, ActionScriptTaskRepeating> HairGrowthScriptTasks = new Dictionary<ulong, ActionScriptTaskRepeating>();
        
        [PersistableStatic(true)]
        public static Dictionary<ulong, HairGrowthStates> HairGrowthStates = new Dictionary<ulong, HairGrowthStates>();
        
        public static List<OutfitHairData> OutfitsRemoved = new List<OutfitHairData>();
        
        [PersistableStatic(true)]
        public static Dictionary<ulong, HairGrowthStates> PreferredHairGrowthStates = new Dictionary<ulong, HairGrowthStates>();
        
        [PersistableStatic(true)]
        public static Dictionary<ulong, List<OutfitHairData>> PreferredHairstylesByOutfitAndGrowthState = new Dictionary<ulong, List<OutfitHairData>>();
        
        [PersistableStatic(true)]
        public static Dictionary<string, OutfitHairData> PreferredHairstylesBySpecialOutfitAndGrowthState = new Dictionary<string, OutfitHairData>();
        
        [PersistableStatic]
        public static Dictionary<ulong, long> TimesOfLastHairGrowth = new Dictionary<ulong, long>();
        
        public static void ApplyHairGrowthStateToAllOutfits(this SimDescription simDescription, HairGrowthStates hairGrowthState, bool spin = false, CASPart? specificHairstyle = null, bool usePreferredHairstyle = false)
        {
            simDescription.ApplyToAllOutfits((simBuilder, outfitCategory, outfitIndex) => simDescription.ApplyHairGrowthStateToOutfit(simBuilder, outfitCategory, outfitIndex, hairGrowthState, ref specificHairstyle, usePreferredHairstyle), spin);
        }

        public static SimOutfit ApplyHairGrowthStateToOutfit(this SimDescription simDescription, SimBuilder simBuilder, OutfitCategories outfitCategory, int outfitIndex, HairGrowthStates hairGrowthState, ref CASPart? specificHairstyle, bool usePreferredHairstyle = false)
        {
            if (!PreferredHairstylesByOutfitAndGrowthState.TryGetValue(simDescription.SimDescriptionId, out var outfitHairDataList))
            {
                outfitHairDataList = PreferredHairstylesByOutfitAndGrowthState[simDescription.SimDescriptionId] = new List<OutfitHairData>();
            }
            var oldOutfit = simDescription.GetOutfit(outfitCategory, outfitIndex);
            var index = outfitCategory == OutfitCategories.Special ? outfitHairDataList.FindIndex(x => x.Category == outfitCategory && x.SpecialOutfitKey == simDescription.GetSpecialOutfitKeyForIndex(outfitIndex)) : outfitHairDataList.FindIndex(x => x.Category == outfitCategory && x.Index == outfitIndex);
            if (index == -1)
            {
                index = outfitHairDataList.Count;
                outfitHairDataList.Add(new OutfitHairData(simDescription, oldOutfit, outfitCategory, outfitIndex));
            }
            else if (usePreferredHairstyle)
            {
                specificHairstyle = outfitHairDataList[index].PreferredHairstylesByGrowthState.TryGetValue(hairGrowthState, out var nextHairstyle) ? nextHairstyle : (CASPart?)null;
            }
            if ((oldOutfit.GetHairGrowthState() & simDescription.GetHairGrowthState()) != Enums.HairTrouble.HairGrowthStates.Unknown)
            {
                var hairstyle = Array.Find(oldOutfit.Parts, x => x.BodyType == BodyTypes.Hair);
                outfitHairDataList[index].CurrentHairstyle = hairstyle;
                outfitHairDataList[index].CurrentHatPreset = oldOutfit.GetPartPreset(hairstyle.Key);
            }
            specificHairstyle = specificHairstyle ?? (simDescription.GetOutfit(OutfitCategories.Everyday, 0).TryGetHairGrowthState(out var outfitHairGrowthState, out specificHairstyle) && (outfitHairGrowthState & hairGrowthState) != Enums.HairTrouble.HairGrowthStates.Unknown ? specificHairstyle : GetValidHairstyles(simDescription.AgeGenderSpecies, hairGrowthState, allowHats: false).TryGetRandomItem(out specificHairstyle) ? specificHairstyle : null);
            if (specificHairstyle == null)
            {
                return null;
            }
            simBuilder.PrepareForOutfit(simDescription.GetOutfit(outfitCategory, outfitIndex));
            simBuilder.RemoveParts(BodyTypes.Hair);
            simBuilder.AddPart(specificHairstyle.Value);
            if (usePreferredHairstyle && outfitHairDataList[index].PreferredHairstylesByGrowthState.TryGetValue(hairGrowthState, out var part) && specificHairstyle.Value.Key == part.Key && outfitHairDataList[index].PreferredHatPresetsByGrowthState.TryGetValue(hairGrowthState, out var preset) && CASUtils.ApplyPresetToPart(simBuilder, specificHairstyle.Value, preset))
            {
                simBuilder.SetPartPreset(specificHairstyle.Value.Key, null, preset);
            }
            OutfitUtils.InjectBodyHairColor(simBuilder, simDescription.BodyHairColor.ActiveColor);
            OutfitUtils.InjectEyeBrowHairColor(simBuilder, simDescription.EyebrowColor.ActiveColor);
            OutfitUtils.InjectHairColor(simBuilder, simDescription.ActiveFacialHairColors, BodyTypes.Beard);
            OutfitUtils.InjectHairColor(simBuilder, simDescription.ActiveHairColors, BodyTypes.Hair);
            var newOutfit = new SimOutfit(simBuilder.CacheOutfit($"ApplyHairGrowthState_{simDescription.SimDescriptionId}_{outfitCategory}_{outfitIndex}"));
            outfitHairDataList[index].OutfitKey = newOutfit.Key;
            return newOutfit;
        }

        public static bool DecrementHairGrowthState(this SimDescription simDescription, int by = 1, bool haircut = true, HairGrowthStateChangeFlags additionalFlags = HairGrowthStateChangeFlags.Default, bool spin = false)
        {
            if (by < 1)
            {
                return false;
            }
            var newHairGrowthState = (int)simDescription.GetHairGrowthState() >> by;
            var growthStates = new List<int>();
            foreach (int value in Enum.GetValues(typeof(HairGrowthStates)))
            {
                growthStates.Add(value);
            }
            growthStates.Sort();
            if (newHairGrowthState < growthStates.FindLast(x => x > 0 && (x & (x - 1)) == 0))
            {
                simDescription.SetHairGrowthState(newHairGrowthState, (haircut ? HairGrowthStateChangeFlags.Haircut : HairGrowthStateChangeFlags.Default) | additionalFlags, spin, null, true);
                return true;
            }
            return false;
        }

        public static HairGrowthStates GetHairGrowthState(this SimOutfit outfit)
        {
            return outfit.TryGetHairGrowthState(out var hairGrowthState, out _) ? hairGrowthState : Enums.HairTrouble.HairGrowthStates.Unknown;
        }

        public static HairGrowthStates GetHairGrowthState(this SimDescription simDescription)
        {
            if (simDescription.TryGetHairGrowthState(out var hairGrowthState) && hairGrowthState != Enums.HairTrouble.HairGrowthStates.Unknown)
            {
                return hairGrowthState;
            }
            if (simDescription.GetOutfit(simDescription.CreatedSim?.CurrentOutfitCategory ?? OutfitCategories.Everyday, simDescription.CreatedSim?.CurrentOutfitIndex ?? 0).TryGetHairGrowthState(out hairGrowthState))
            {
                return HairGrowthStates[simDescription.SimDescriptionId] = hairGrowthState.GetLongestHairGrowthState();
            }
            return Enums.HairTrouble.HairGrowthStates.Unknown;
        }

        public static HairGrowthStates GetLongestHairGrowthState(this HairGrowthStates hairGrowthStates)
        {
            var longestHairGrowthState = Enums.HairTrouble.HairGrowthStates.Unknown;
            foreach (int value in Enum.GetValues(typeof(HairGrowthStates)))
            {
                if (value > 0 && (value & (value - 1)) == 0 && ((int)hairGrowthStates & value) != 0)
                {
                    longestHairGrowthState = (HairGrowthStates)value;
                }
            }
            return longestHairGrowthState;
        }

        public static CASPart[] GetValidHairstyles(CASAgeGenderFlags ageGenderSpecies, HairGrowthStates hairGrowthState, OutfitCategories outfitCategory = OutfitCategories.All, bool allowHats = true)
        {
            var validHairstyles = new List<CASPart>();
            foreach (var hairClassification in HairClassifications)
            {
                if (hairClassification.Value == hairGrowthState)
                {
                    var hairstyle = new CASPart(S3PIResourceUtils.FromS3PIFormatKeyString(hairClassification.Key));
                    if (hairstyle.Key != ResourceKey.kInvalidResourceKey && (hairstyle.Age & ageGenderSpecies) != CASAgeGenderFlags.None && (hairstyle.Gender & ageGenderSpecies) != CASAgeGenderFlags.None && (hairstyle.Species & ageGenderSpecies) != CASAgeGenderFlags.None && (hairstyle.CategoryFlags & (uint)outfitCategory) != 0u /*&& (hairstyle.CategoryFlags & (uint)OutfitCategoriesExtended.ValidForRandom) != 0u*/ && (allowHats || (hairstyle.CategoryFlags & (uint)OutfitCategoriesExtended.IsHat) == 0u) && (hairstyle.CategoryFlags & (uint)OutfitCategoriesExtended.IsHiddenInCAS) == 0u)
                    {
                        validHairstyles.Add(hairstyle);
                    }
                }
            }
            return validHairstyles.ToArray();
        }

        public static bool IncrementHairGrowthState(this SimDescription simDescription, int by = 1, bool naturalGrowth = true, HairGrowthStateChangeFlags additionalFlags = HairGrowthStateChangeFlags.Default, bool spin = false)
        {
            if (by < 1)
            {
                return false;
            }
            var newHairGrowthState = (int)simDescription.GetHairGrowthState() << by;
            if (newHairGrowthState > 1)
            {
                simDescription.SetHairGrowthState(newHairGrowthState, (naturalGrowth ? HairGrowthStateChangeFlags.NaturalGrowth : HairGrowthStateChangeFlags.Default) | additionalFlags, spin, null, true);
                return true;
            }
            return false;
        }

        public static void OnHairGrowthStateChanged(this SimDescription simDescription, HairGrowthStates hairGrowthState, HairGrowthStateChangeFlags flags, bool spin = false, CASPart? specificHairstyle = null, bool usePreferredHairstyle = false)
        {
            if ((flags & HairGrowthStateChangeFlags.Haircut) == HairGrowthStateChangeFlags.Haircut && simDescription.HasRootsShowing() && hairGrowthState < Enums.HairTrouble.HairGrowthStates.Short)
            {
                simDescription.ActiveBodyHairColor = simDescription.GetOriginalBodyHairColor().AsColor;
                simDescription.ActiveEyebrowColor = simDescription.GetOriginalEyebrowColor().AsColor;
                simDescription.ActiveFacialHairColors = simDescription.GetOriginalFacialHairColors().AsColors;
                simDescription.ActiveHairColors = simDescription.GetOriginalHairColors().AsColors;
                simDescription.HasRootsShowing(false);
            }
            if ((flags & HairGrowthStateChangeFlags.NaturalGrowth) == HairGrowthStateChangeFlags.NaturalGrowth && !simDescription.HasRootsShowing() && !simDescription.HasOriginalHairColors())
            {
                var activeHairColors = simDescription.ActiveHairColors;
                activeHairColors[SimHairColors.ChannelIndexRoot] = simDescription.GetOriginalHairColors().AsColors[SimHairColors.ChannelIndexRoot];
                simDescription.ActiveHairColors = activeHairColors;
                simDescription.HasRootsShowing(true);
            }
            simDescription.ApplyHairGrowthStateToAllOutfits(hairGrowthState, spin, specificHairstyle, usePreferredHairstyle);
            TimesOfLastHairGrowth[simDescription.SimDescriptionId] = SimClock.CurrentTicks;
        }

        public static void SetHairGrowthState(this SimDescription simDescription, HairGrowthStates hairGrowthState, HairGrowthStateChangeFlags flags = HairGrowthStateChangeFlags.Default, bool spin = false, CASPart? specificHairstyle = null, bool usePreferredHairstyle = false)
        {
            simDescription.OnHairGrowthStateChanged(HairGrowthStates[simDescription.SimDescriptionId] = hairGrowthState.GetLongestHairGrowthState(), flags, spin, specificHairstyle, usePreferredHairstyle);
        }

        public static void SetHairGrowthState(this SimDescription simDescription, int hairGrowthState, HairGrowthStateChangeFlags flags = HairGrowthStateChangeFlags.Default, bool spin = false, CASPart? specificHairstyle = null, bool usePreferredHairstyle = false)
        {
            simDescription.SetHairGrowthState((HairGrowthStates)hairGrowthState, flags, spin, specificHairstyle, usePreferredHairstyle);
        }

        public static bool TryGetHairGrowthState(this SimOutfit outfit, out HairGrowthStates hairGrowthState)
        {
            return outfit.TryGetHairGrowthState(out hairGrowthState, out _);
        }

        public static bool TryGetHairGrowthState(this SimOutfit outfit, out HairGrowthStates hairGrowthState, out CASPart? hairstyle)
        {
            var partIndex = Array.FindIndex(outfit.Parts, x => x.BodyType == BodyTypes.Hair);
            if (partIndex == -1)
            {
                hairGrowthState = Enums.HairTrouble.HairGrowthStates.Unknown;
                hairstyle = null;
                return false;
            }
            return (hairstyle = outfit.Parts[partIndex]).Value.TryGetHairGrowthState(out hairGrowthState);
        }

        public static bool TryGetHairGrowthState(this CASPart hairstyle, out HairGrowthStates hairGrowthState)
        {
            return HairClassifications.TryGetValue(hairstyle.Key.ToS3PIFormatKeyString(), out hairGrowthState);
        }

        public static bool TryGetHairGrowthState(this SimDescription simDescription, out HairGrowthStates hairGrowthState)
        {
            return HairGrowthStates.TryGetValue(simDescription.SimDescriptionId, out hairGrowthState);
        }
        
        public static bool TryUIGetHairGrowthState(out HairGrowthStates hairGrowthState)
        {
            var entryKey = typeof(ObjectPickerDialog).GetLocalizationKey().Replace(nameof(ObjectPickerDialog), "HairGrowthStateListDialog");
            while (true)
            {
                var selectedHairGrowthStates = ObjectPickerDialog.Show(Responder.Instance.LocalizationModel.LocalizeString(entryKey + "/Titles:Singular"), new List<ObjectPicker.TabInfo>
                    {
                        new ObjectPicker.TabInfo("shop_all_r2", Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/ObjectPicker:All"), new List<HairGrowthStates>((HairGrowthStates[])Enum.GetValues(typeof(HairGrowthStates))).FindAll(x => x > Enums.HairTrouble.HairGrowthStates.Unknown && x < Enums.HairTrouble.HairGrowthStates.Any).ConvertAll(x => new ObjectPicker.RowInfo(x, new List<ObjectPicker.ColumnInfo>())))
                    }, new List<ObjectPickerDialog.CommonHeaderInfo<HairGrowthStates>>
                    {
                        new HairGrowthStateColumn(entryKey)
                    }, 1, out var confirmed, out var cancelled);
                if (cancelled)
                {
                    hairGrowthState = Enums.HairTrouble.HairGrowthStates.Unknown;
                    return false;
                }
                if (confirmed)
                {
                    hairGrowthState = selectedHairGrowthStates[0];
                    return true;
                }
            }
        }
    }
}
