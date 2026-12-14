using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Insect;
using Sims3.Gameplay.Objects.Spawners;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Destrospean.ExpandedAlchemy.Register
{
    public class ConsignmentRegister : Objects.Register.ConsignmentRegister
    {
        public new ObjectGuid CreateObjectCallBack(object customData, ref Simulator.ObjectInitParameters initData, Quality quality)
        {
            sItemsWereBought = true;
            var consignmentRegisterObjectData = (ConsignmentRegisterObjectData)customData;
            mObjectsForSale.Remove(consignmentRegisterObjectData);
            switch (consignmentRegisterObjectData.mObject)
            {
                case RockGemMetalBase rockGemMetal:
                {
                    var guid = rockGemMetal.Guid;
                    switch (rockGemMetal)
                    {
                        case Gem gem:
                            var newGem = gem.IsCut() ? Gem.MakeCutGem(guid, gem.CutName, gem.IsLargeSize, true) : (Gem)RockGemMetalBase.Make(guid, true);
                            newGem.mIsLargeSize = gem.IsLargeSize;
                            consignmentRegisterObjectData.Destroy();
                            return newGem.ObjectId;
                        case Metal metal:
                            var newMetal = metal.IsMatchingCut("smelted") ? Metal.MakeSmeltedMetal(guid, metal.mIsLargeSize, true) : (Metal)RockGemMetalBase.Make(guid, true);
                            newMetal.mIsLargeSize = metal.mIsLargeSize;
                            consignmentRegisterObjectData.Destroy();
                            return newMetal.ObjectId;
                        default:
                            consignmentRegisterObjectData.Destroy();
                            return RockGemMetalBase.Make(guid, true)?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
                    }
                }
                case Terrarium terrarium:
                {
                    var guid = terrarium.InsectType;
                    consignmentRegisterObjectData.Destroy();
                    return Insect.Create(guid)?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
                }
                default:
                    return consignmentRegisterObjectData.ObjectId;
            }
        }
        
        public override Dictionary<string, List<StoreItem>> ItemDictionary(Sim sim)
        {
            if (mObjectsForSale == null)
            {
                mObjectsForSale = new List<ConsignmentRegisterObjectData>();
            }
            var num = 0;
            while (num < mObjectsForSale.Count)
            {
                if (mObjectsForSale[num].IsExpired)
                {
                    mObjectsForSale.RemoveAt(num);
                }
                else
                {
                    num++;
                }
            }
            if (mObjectsForSale.Count < kNumberOfObjectsForSale)
            {
                var list = new List<ConsignmentRegisterData>(sData);
                foreach (var objectForSale in mObjectsForSale)
                {
                    for (var i = 0; i < list.Count; i++)
                    {
                        if (objectForSale.DataGuid == list[i].Guid)
                        {
                            list.RemoveAt(i);
                            break;
                        }
                    }
                }
                while (mObjectsForSale.Count < kNumberOfObjectsForSale && list.Count > 0)
                {
                    var weightedRandomObjectFromList = RandomUtil.GetWeightedRandomObjectFromList(list);
                    var consignmentRegisterObjectData = ConsignmentRegisterObjectData.Create(weightedRandomObjectFromList);
                    if (consignmentRegisterObjectData != null)
                    {
                        mObjectsForSale.Add(consignmentRegisterObjectData);
                    }
                    list.Remove(weightedRandomObjectFromList);
                }
            }
            var dictionary = new Dictionary<string, List<StoreItem>>();
            var storeItems = new List<StoreItem>();
            foreach (var objectForSale in mObjectsForSale)
            {
                storeItems.Add(new LimitedQuantityStoreItem(objectForSale.GetLocalizedName(), objectForSale.GetValue(), objectForSale, objectForSale.GetThumbnailKey(), objectForSale.GetStoreUiItemId(), CreateObjectCallBack, null, null, 1)
                    {
                        SetPurchasedPrice = false,
                        HideQuantity = true
                    });
            }
            if (Sim.ActiveActor != null)
            {
                var consignedObjects = new List<ConsignedObject>();
                foreach (var simDescription in Sim.ActiveActor.Household.SimDescriptions)
                {
                    if (sConsignedObjects.TryGetValue(simDescription.SimDescriptionId, out var value))
                    {
                        consignedObjects.AddRange(value);
                    }
                }
                if (consignedObjects.Count > 0)
                {
                    RandomUtil.RandomizeListOfObjects(consignedObjects);
                    for (var i = 0; i < kMaximumNumberOfPlayerItemsDisplayed && i < consignedObjects.Count; i++)
                    {
                        storeItems.Add(new LimitedQuantityStoreItem(LocalizeString("UserConsignedItem", consignedObjects[i].DisplayName, Sim.ActiveActor.Household.Name), ConsignmentRegisterData.GetRoundedValue(GetValueOfSale(consignedObjects[i], null)), consignedObjects[i].Object, consignedObjects[i].Thumbnail, consignedObjects[i].StoreUIItemID, null, null, null, 0)
                            {
                                SetPurchasedPrice = false,
                                HideQuantity = true
                            });
                    }
                }
            }
            dictionary.Add("All", storeItems);
            return dictionary;
        }
    }
}
