extern alias NRaasMasterController;
extern alias NRaasMasterControllerCheats;
using System;
using System.Collections.Generic;
using System.Reflection;
using Destrospean.Enums.HairTrouble;
using NRaasMasterController::NRaas;
using NRaasMasterController::NRaas.CommonSpace.Helpers;
using NRaasMasterController::NRaas.CommonSpace.Selection;
using NRaasMasterController::NRaas.MasterControllerSpace.Sims.Basic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Destrospean.HairTrouble;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Store;
using RemoveOutfit_Original = NRaasMasterControllerCheats::NRaas.MasterControllerSpace.Sims.Basic.RemoveOutfit;

namespace Destrospean.HairTrouble
{
    public class Replacements
    {
        public class RemoveOutfit
        {
            public bool Run(SimDescription simDescription, bool singleSelection)
            {
                var self = (RemoveOutfit_Original)(object)this;
                if (!(typeof(RemoveOutfit_Original).GetField("mOutfits", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(self) is List<OutfitBase.Item> outfits))
                {
                    return false;
                }
                if (!(bool)(typeof(RemoveOutfit_Original).GetProperty("ApplyAll", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(self, null) ?? false))
                {
                    var categories = new List<OutfitCategories>();
                    foreach (OutfitCategories category in Enum.GetValues(typeof(OutfitCategories)))
                    {
                        if (category != OutfitCategories.Special)
                        {
                            categories.Add(category);
                        }
                    }
                    var results = new CommonSelection<OutfitBase.Item>(self.Name, simDescription.FullName, (List<OutfitBase.Item>)typeof(RemoveOutfit_Original).GetMethod("GetOptions")?.Invoke(self, new object[]
                        {
                            simDescription,
                            categories
                        })).SelectMultiple();
                    if (results == null || results.Count == 0)
                    {
                        return false;
                    }
                    outfits.Clear();
                    outfits.AddRange(results);
                }
                var key = new CASParts.Key(simDescription.CreatedSim);
                for (var i = outfits.Count - 1; i > -1; i--)
                {
                    if (Equals(outfits[i].Value, key))
                    {
                        continue;
                    }
                    simDescription.RemoveOutfit(outfits[i].Category, outfits[i].Index, true);
                    var outfitHairDataList = SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[simDescription.SimDescriptionId].FindAll(x => x.Category == outfits[i].Category && x.Index == outfits[i].Index);
                    if (outfitHairDataList.Count < 1)
                    {
                        continue;
                    }
                    SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[simDescription.SimDescriptionId].Remove(outfitHairDataList[0]);
                    foreach (var outfitHairData in SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[simDescription.SimDescriptionId])
                    {
                        if (outfitHairData.Category == outfits[i].Category && outfitHairData.Index > outfits[i].Index)
                        {
                            outfitHairData.Index--;
                        }
                    }
                }
                return true;
            }
        }
        
        public class RemoveOutfitStep : CASLogic.RemoveOutfitStep
        {
            public RemoveOutfitStep(OutfitCategories category, int index) : base(category, index)
            {
            }

            public override void Apply()
            {
                var singleton = CASLogic.GetSingleton();
                if (mFirstTime)
                {
                    mFirstTime = false;
                    mOldOutfit = singleton.GetCurrentOutfit();
                    mOldIndex = singleton.OutfitIndex;
                }
                if (mCategory == singleton.OutfitCategory && mIndex <= mOldIndex)
                {
                    singleton.ExecuteSetOutfitIndex(mOldIndex - 1);
                }
                if (singleton.CurrentSimDescription is SimDescriptionCore simDescriptionCore)
                {
                    var outfitHairDataList = SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[singleton.CurrentSimDescription.SimDescriptionId].FindAll(x => x.Category == mCategory && x.Index == mIndex);
                    if (outfitHairDataList.Count > 0)
                    {
                        SimHairGrowth.OutfitsRemoved.Add(outfitHairDataList[0]);
                        SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[singleton.CurrentSimDescription.SimDescriptionId].Remove(outfitHairDataList[0]);
                    }
                    simDescriptionCore.RemoveOutfit(mCategory, mIndex, false);
                    singleton.CallRemoveOutfitEvent();
                    foreach (var outfitHairData in SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[singleton.CurrentSimDescription.SimDescriptionId])
                    {
                        if (outfitHairData.Category == mCategory && outfitHairData.Index > mIndex)
                        {
                            outfitHairData.Index--;
                        }
                    }
                }
            }

            public override void Undo()
            {
                var singleton = CASLogic.GetSingleton();
                if (singleton.CurrentSimDescription is SimDescriptionCore simDescriptionCore)
                {
                    simDescriptionCore.AddOutfit(mOldOutfit, mCategory, mIndex);
                    foreach (var outfitHairData in SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[singleton.CurrentSimDescription.SimDescriptionId])
                    {
                        if (outfitHairData.Category == mCategory && outfitHairData.Index >= mIndex)
                        {
                            outfitHairData.Index++;
                        }
                    }
                    var outfitHairDataList = SimHairGrowth.OutfitsRemoved.FindAll(x => x.Category == mCategory && x.Index == mIndex);
                    if (outfitHairDataList.Count > 0)
                    {
                        SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[singleton.CurrentSimDescription.SimDescriptionId].Add(outfitHairDataList[0]);
                        SimHairGrowth.OutfitsRemoved.Remove(outfitHairDataList[0]);
                    }
                }
                singleton.ExecuteSetOutfitIndex(mOldIndex);
            }
        }
        
        public static Color[] InheritHairColor(SimBuilder target, SimDescription[] parentSims, Random random)
        {
            var genealogies = new List<Genealogy>();
            foreach (var parentSim in parentSims)
            {
                if (parentSim.Genealogy != null)
                {
                    genealogies.Add(parentSim.Genealogy);
                }
            }
            if (genealogies.Count == 0)
            {
                return Genetics.GeneticColors[random.Next(Genetics.GeneticColors.Length)] as Color[];
            }
            if (genealogies.Count == 1)
            {
                genealogies.Add(genealogies[0]);
            }
            var parentGenealogies = new List<Genealogy>();
            foreach (var genealogy in genealogies)
            {
                foreach (var parent in genealogy.Parents)
                {
                    if (parent.SimDescription != null)
                    {
                        parentGenealogies.Add(parent);
                    }
                }
            }
            if ((float)random.NextDouble() * 100 < Genetics.kMutateHairColorChance)
            {
                return Genetics.GeneticColors[random.Next(Genetics.GeneticColors.Length)] as Color[];
            }
            SimDescription simDescription;
            if (parentGenealogies.Count > 0 && (float)random.NextDouble() * 100 < Genetics.kHairColorChooseGrandparentChance)
            {
                simDescription = parentGenealogies[random.Next(parentGenealogies.Count)].SimDescription;
            }
            else
            {
                simDescription = genealogies[random.Next(genealogies.Count)].SimDescription;
            }
            var colors = new Color[10];
            var hairColors = simDescription.GetOriginalHairColors();
            colors[0] = new Color(hairColors.Base);
            colors[1] = new Color(hairColors.Highlight);
            colors[2] = new Color(hairColors.Root);
            colors[3] = new Color(hairColors.Tip);
            colors[4] = new Color(simDescription.GetOriginalEyebrowColor().Base);
            hairColors = simDescription.GetOriginalFacialHairColors();
            colors[5] = new Color(hairColors.Base);
            colors[6] = new Color(hairColors.Highlight);
            colors[7] = new Color(hairColors.Root);
            colors[8] = new Color(hairColors.Tip);
            colors[9] = new Color(simDescription.GetOriginalBodyHairColor().Base);
            return colors;
        }
        
        public void MarkUserDirectedClothingChange()
        {
            MarkUserDirectedClothingChange_Original();
            var self = (Sim)(object)this;
            foreach (var outfitHairData in SimHairGrowth.PreferredHairstylesByOutfitAndGrowthState[self.SimDescription.SimDescriptionId])
            {
                outfitHairData.Index = Array.FindIndex(self.SimDescription.GetOutfits(outfitHairData.Category).ToArray(), x => x is SimOutfit outfit && outfit.Key == outfitHairData.OutfitKey);
            }
        }
        
        public void MarkUserDirectedClothingChange_Original()
        {
            throw new NotImplementedException();
        }
        
        public static void PopulateTypesGrid(CASHair casHair)
        {
            if (casHair == null)
            {
                return;
            }
            var casModel = Responder.Instance.CASModel;
            var colors = new[]
                {
                    new Color(0u),
                    new Color(0u),
                    new Color(0u),
                    new Color(0u)
                };
            casHair.mHairTypesGrid.Clear();
            var wornPart = casHair.GetWornPart();
            var resourceKey = ResourceKey.CreateUILayoutKey("GenericCasItem", 0u);
            var isHat = false;
            var saveButtonEnabled = false;
            if (casHair.mHairType == CASHair.HairType.Hat)
            {
                casHair.mHatsShareButton.Enabled = false;
                casHair.mHatsDeleteButton.Enabled = false;
                casHair.mDesignButton.Enabled = CASHair.PartIsHat(wornPart);
                isHat = true;
            }
            var casFeaturedStoreItems = Responder.Instance.StoreUI.GetCASFeaturedStoreItems(BodyTypes.Hair, casModel.OutfitCategory, casModel.Age | casModel.Species | casModel.Gender, isHat);
            casHair.mContentTypeFilter.FilterObjects(casFeaturedStoreItems, out var shouldEnableCatalogProductFilter);
            if (!MasterController.Settings.mCompactHatCAS)
            {
                foreach (IFeaturedStoreItem featuredStoreItem in casFeaturedStoreItems)
                {
                    if (casHair.mHairType == CASHair.HairType.Hat != ((featuredStoreItem.CategoryFlags & 0x400000) != 0u))
                    {
                        continue;
                    }
                    var windowByExportId = UIManager.LoadLayout(resourceKey).GetWindowByExportID(1);
                    if (windowByExportId == null)
                    {
                        continue;
                    }
                    windowByExportId.Tag = featuredStoreItem;
                    windowByExportId.GetChildByID(35u, true);
                    var window = windowByExportId.GetChildByID(32u, true) as Window;
                    if (window?.Drawable is ImageDrawable imageDrawable)
                    {
                        imageDrawable.Image = UIUtils.GetUIImageFromThumbnailKey(featuredStoreItem.ThumbKey);
                        window.Invalidate();
                    }
                    window = (Window)windowByExportId.GetChildByID(768u, true);
                    window.Tag = featuredStoreItem;
                    window.CreateTooltipCallbackFunction = casHair.StoreItemCreateTooltip;
                    window.Visible = true;
                    ((Window)windowByExportId.GetChildByID(771u, true)).Visible = featuredStoreItem.IsSale;
                    var button = (Button)windowByExportId.GetChildByID(769u, true);
                    button.Caption = featuredStoreItem.PriceString;
                    button.Tag = windowByExportId;
                    button.Click += casHair.OnBuyButtonClick;
                    button.FocusAcquired += casHair.OnBuyButtonFocusAcquired;
                    button.FocusLost += casHair.OnBuyButtonFocusLost;
                    casHair.mHairTypesGrid.AddItem(new ItemGridCellItem(windowByExportId, featuredStoreItem));
                }
            }
            var simHairGrowthState = ((CASLogic)casModel).mSimDescEditExisting.GetHairGrowthState();
            foreach (CASPart casPart in casHair.mPartsList)
            {
                if (Settings.kEnforceHairClassificationsInCAS && !casModel.CurrentlyEditingTransformedWerewolf() && !casModel.IsEditingUniform && !casModel.IsEditingMannequin && !string.IsNullOrEmpty(casModel.CurrentSimDescription.FirstName) && simHairGrowthState > HairGrowthStates.Unknown && !(casPart.TryGetHairGrowthState(out var partHairGrowthState) && (simHairGrowthState & partHairGrowthState) != HairGrowthStates.Unknown))
                {
                    continue;
                }
                var isWardrobePart = Responder.Instance.CASModel.ActiveWardrobeContains(casPart);
                var numPresets = CASUtils.PartDataNumPresets(casPart.Key);
                UIUtils.GetCustomContentType(casPart.Key);
                if (UIUtils.IsContentTypeDisabled(UIUtils.GetCustomContentType(casPart.Key)))
                {
                    continue;
                }
                ObjectDesigner.SetCASPart(casPart.Key);
                var defaultPresetString = ObjectDesigner.GetDesignPreset(ObjectDesigner.GetDesignPresetIndexFromId(ObjectDesigner.DefaultPresetId));
                if (string.IsNullOrEmpty(defaultPresetString))
                {
                    defaultPresetString = Simulator.LoadXMLString(new ResourceKey(casPart.Key.InstanceId, 0x0333406C, casPart.Key.GroupId));
                }
                var casPartPreset = new CASPartPreset(casPart, defaultPresetString);
                var wornPartPresetString = "";
                var replacedHairColorsPresetString = "";
                if (wornPart.Key == casPartPreset.mPart.Key)
                {
                    wornPartPresetString = Responder.Instance.CASModel.GetDesignPreset(wornPart);
                    replacedHairColorsPresetString = CASUtils.ReplaceHairColors(wornPartPresetString, colors);
                }
                if (casPartPreset.Valid && (casHair.mHairType == CASHair.HairType.Hair || ObjectDesigner.DefaultPresetId == uint.MaxValue))
                {
                    casHair.AddHairTypeGridItem(casHair.mHairTypesGrid, resourceKey, casPartPreset, isWardrobePart, ref shouldEnableCatalogProductFilter);
                    if (casPartPreset.mPart.Key == wornPart.Key && (casHair.mHairType == CASHair.HairType.Hair || CASUtils.DesignPresetCompare(wornPartPresetString, defaultPresetString)))
                    {
                        casHair.mHairTypesGrid.SelectedItem = casHair.mHairTypesGrid.Count - 1;
                        saveButtonEnabled = true;
                    }
                }
                if (casHair.mHairType != CASHair.HairType.Hat)
                {
                    continue;
                }
                if (MasterController.Settings.mCompactHatCAS)
                {
                    numPresets = 1u;
                }
                for (var i = 0u; i < numPresets; i++)
                {
                    var presetId = CASUtils.PartDataGetPresetId(casPart.Key, i);
                    UIUtils.GetCustomContentType(casPart.Key, presetId);
                    casPartPreset = new CASPartPreset(casPart, presetId, CASUtils.PartDataGetPreset(casPart.Key, i));
                    if (!casPartPreset.Valid)
                    {
                        continue;
                    }
                    var hairTypeGridItemAdded = casHair.AddHairTypeGridItem(casHair.mHairTypesGrid, resourceKey, casPartPreset, isWardrobePart, ref shouldEnableCatalogProductFilter);
                    if (wornPart.Key != casPartPreset.mPart.Key || !CASUtils.DesignPresetCompare(replacedHairColorsPresetString, CASUtils.ReplaceHairColors(casPartPreset.mPresetString, colors)))
                    {
                        continue;
                    }
                    casHair.mSavedPresetId = casPartPreset.mPresetId;
                    saveButtonEnabled = true;
                    if (hairTypeGridItemAdded)
                    {
                        casHair.mHairTypesGrid.SelectedItem = casHair.mHairTypesGrid.Count - 1;
                        if (ObjectDesigner.IsUserDesignPreset(i))
                        {
                            casHair.mHatsShareButton.Enabled = true;
                            casHair.mHatsDeleteButton.Enabled = true;
                        }
                    }
                }
            }
            casHair.mHairTypesGrid.Tag = shouldEnableCatalogProductFilter;
            if (casHair.mHairStylesGrid.Tag == null)
            {
                casHair.mHairStylesGrid.Tag = false;
            }
            casHair.mSortButton.Tag = (bool)casHair.mHairTypesGrid.Tag || (bool)casHair.mHairStylesGrid.Tag;
            if (saveButtonEnabled)
            {
                casHair.mSaveButton.Enabled = false;
            }
            else if (casHair.mHairType == CASHair.HairType.Hat && CASHair.PartIsHat(wornPart))
            {
                var windowByExportId = UIManager.LoadLayout(resourceKey).GetWindowByExportID(1);
                if (windowByExportId != null)
                {
                    var window = windowByExportId.GetChildByID(32u, true) as Window;
                    if (window != null)
                    {
                        window.Visible = false;
                    }
                    window = windowByExportId.GetChildByID(36u, true) as Window;
                    if (window != null)
                    {
                        window.Visible = true;
                    }
                    casHair.mHairTypesGrid.AddTempItem(new ItemGridCellItem(windowByExportId, null));
                }
                casHair.mSaveButton.Enabled = true;
            }
            casHair.mUndoOnDelete = false;
            casHair.mContentTypeFilter.UpdateFilterButtonState();
        }
        
        public void PopulateTypesGrid(bool isHat)
        {
            var self = (CASHair)(object)this;
            var casModel = Responder.Instance.CASModel;
            var colors = new[]
                {
                    new Color(0u),
                    new Color(0u),
                    new Color(0u),
                    new Color(0u)
                };
            self.mHairTypesGrid.Clear();
            var wornPart = self.GetWornPart();
            var resourceKey = ResourceKey.CreateUILayoutKey("GenericCasItem", 0u);
            var saveButtonEnabled = false;
            if (self.mHairType == CASHair.HairType.Hat)
            {
                self.mHatsShareButton.Enabled = false;
                self.mHatsDeleteButton.Enabled = false;
                self.mDesignButton.Enabled = CASHair.PartIsHat(wornPart);
            }
            var casFeaturedStoreItems = Responder.Instance.StoreUI.GetCASFeaturedStoreItems(BodyTypes.Hair, casModel.OutfitCategory, casModel.Age | casModel.Species | casModel.Gender, isHat);
            self.mContentTypeFilter.FilterObjects(casFeaturedStoreItems, out var shouldEnableCatalogProductFilter);
            foreach (IFeaturedStoreItem featuredStoreItem in casFeaturedStoreItems)
            {
                if (self.mHairType == CASHair.HairType.Hat != ((featuredStoreItem.CategoryFlags & 0x400000) != 0u))
                {
                    continue;
                }
                var windowByExportId = UIManager.LoadLayout(resourceKey).GetWindowByExportID(1);
                if (windowByExportId == null)
                {
                    continue;
                }
                windowByExportId.Tag = featuredStoreItem;
                windowByExportId.GetChildByID(35u, true);
                var window = windowByExportId.GetChildByID(32u, true) as Window;
                if (window?.Drawable is ImageDrawable imageDrawable)
                {
                    imageDrawable.Image = UIUtils.GetUIImageFromThumbnailKey(featuredStoreItem.ThumbKey);
                    window.Invalidate();
                }
                window = (Window)windowByExportId.GetChildByID(768u, true);
                window.Tag = featuredStoreItem;
                window.CreateTooltipCallbackFunction = self.StoreItemCreateTooltip;
                window.Visible = true;
                ((Window)windowByExportId.GetChildByID(771u, true)).Visible = featuredStoreItem.IsSale;
                var button = (Button)windowByExportId.GetChildByID(769u, true);
                button.Caption = featuredStoreItem.PriceString;
                button.Tag = windowByExportId;
                button.Click += self.OnBuyButtonClick;
                button.FocusAcquired += self.OnBuyButtonFocusAcquired;
                button.FocusLost += self.OnBuyButtonFocusLost;
                self.mHairTypesGrid.AddItem(new ItemGridCellItem(windowByExportId, featuredStoreItem));
            }
            var simHairGrowthState = ((CASLogic)casModel).mSimDescEditExisting.GetHairGrowthState();
            foreach (CASPart casPart in self.mPartsList)
            {
                if (Settings.kEnforceHairClassificationsInCAS && !casModel.CurrentlyEditingTransformedWerewolf() && !casModel.IsEditingUniform && !casModel.IsEditingMannequin && !string.IsNullOrEmpty(casModel.CurrentSimDescription.FirstName) && simHairGrowthState > HairGrowthStates.Unknown && !(casPart.TryGetHairGrowthState(out var partHairGrowthState) && (simHairGrowthState & partHairGrowthState) != HairGrowthStates.Unknown))
                {
                    continue;
                }
                var isWardrobePart = Responder.Instance.CASModel.ActiveWardrobeContains(casPart);
                var numPresets = CASUtils.PartDataNumPresets(casPart.Key);
                var customContentType = UIUtils.GetCustomContentType(casPart.Key);
                if (UIUtils.IsContentTypeDisabled(customContentType))
                {
                    continue;
                }
                ObjectDesigner.SetCASPart(casPart.Key);
                var defaultPresetId = ObjectDesigner.DefaultPresetId;
                var designPresetIndexFromId = ObjectDesigner.GetDesignPresetIndexFromId(defaultPresetId);
                var defaultPresetString = ObjectDesigner.GetDesignPreset(designPresetIndexFromId);
                if (string.IsNullOrEmpty(defaultPresetString))
                {
                    defaultPresetString = Simulator.LoadXMLString(new ResourceKey(casPart.Key.InstanceId, 0x0333406C, casPart.Key.GroupId));
                }
                var casPartPreset = new CASPartPreset(casPart, defaultPresetString);
                var wornPartPresetString = "";
                var replacedHairColorsPresetString = "";
                if (wornPart.Key == casPartPreset.mPart.Key)
                {
                    wornPartPresetString = Responder.Instance.CASModel.GetDesignPreset(wornPart);
                    replacedHairColorsPresetString = CASUtils.ReplaceHairColors(wornPartPresetString, colors);
                }
                if (casPartPreset.Valid && (self.mHairType == CASHair.HairType.Hair || ObjectDesigner.DefaultPresetId == uint.MaxValue))
                {
                    self.AddHairTypeGridItem(self.mHairTypesGrid, resourceKey, casPartPreset, isWardrobePart, ref shouldEnableCatalogProductFilter);
                    if (casPartPreset.mPart.Key == wornPart.Key && (self.mHairType == CASHair.HairType.Hair || CASUtils.DesignPresetCompare(wornPartPresetString, defaultPresetString)))
                    {
                        self.mHairTypesGrid.SelectedItem = self.mHairTypesGrid.Count - 1;
                        saveButtonEnabled = true;
                    }
                }
                if (self.mHairType != CASHair.HairType.Hat)
                {
                    continue;
                }
                for (var i = 0u; i < numPresets; i++)
                {
                    var presetId = CASUtils.PartDataGetPresetId(casPart.Key, i);
                    UIUtils.GetCustomContentType(casPart.Key, presetId);
                    casPartPreset = new CASPartPreset(casPart, presetId, CASUtils.PartDataGetPreset(casPart.Key, i));
                    if (!casPartPreset.Valid)
                    {
                        continue;
                    }
                    var hairTypeGridItemAdded = self.AddHairTypeGridItem(self.mHairTypesGrid, resourceKey, casPartPreset, isWardrobePart, ref shouldEnableCatalogProductFilter);
                    if (wornPart.Key != casPartPreset.mPart.Key || !CASUtils.DesignPresetCompare(replacedHairColorsPresetString, CASUtils.ReplaceHairColors(casPartPreset.mPresetString, colors)))
                    {
                        continue;
                    }
                    self.mSavedPresetId = casPartPreset.mPresetId;
                    saveButtonEnabled = true;
                    if (hairTypeGridItemAdded)
                    {
                        self.mHairTypesGrid.SelectedItem = self.mHairTypesGrid.Count - 1;
                        if (ObjectDesigner.IsUserDesignPreset(i))
                        {
                            self.mHatsShareButton.Enabled = true;
                            self.mHatsDeleteButton.Enabled = true;
                        }
                    }
                }
            }
            self.mHairTypesGrid.Tag = shouldEnableCatalogProductFilter;
            if (self.mHairStylesGrid.Tag == null)
            {
                self.mHairStylesGrid.Tag = false;
            }
            self.mSortButton.Tag = (bool)self.mHairTypesGrid.Tag || (bool)self.mHairStylesGrid.Tag;
            if (saveButtonEnabled)
            {
                self.mSaveButton.Enabled = false;
            }
            else if (self.mHairType == CASHair.HairType.Hat && CASHair.PartIsHat(wornPart))
            {
                var windowByExportId = UIManager.LoadLayout(resourceKey).GetWindowByExportID(1);
                if (windowByExportId != null)
                {
                    var window = windowByExportId.GetChildByID(32u, true) as Window;
                    if (window != null)
                    {
                        window.Visible = false;
                    }
                    window = windowByExportId.GetChildByID(36u, true) as Window;
                    if (window != null)
                    {
                        window.Visible = true;
                    }
                    self.mHairTypesGrid.AddTempItem(new ItemGridCellItem(windowByExportId, null));
                }
                self.mSaveButton.Enabled = true;
            }
            self.mUndoOnDelete = false;
            self.mContentTypeFilter.UpdateFilterButtonState();
        }
    }
}
