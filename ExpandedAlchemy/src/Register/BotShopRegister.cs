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
    public class BotShopRegister : Objects.Register.BotShopRegister
    {
        public new ObjectGuid CreateObjectCallBack(object customData, ref Simulator.ObjectInitParameters initData, Quality quality)
        {
            sItemsWereBought = true;
            var botShopConsignmentRegisterObjectData = (BotShopConsignmentRegisterObjectData)customData;
            mObjectsForSale.Remove(botShopConsignmentRegisterObjectData);
            switch (botShopConsignmentRegisterObjectData.mObject)
            {
                case RockGemMetalBase rockGemMetal:
                {
                    var guid = rockGemMetal.Guid;
                    switch (rockGemMetal)
                    {
                        case Gem gem:
                            var newGem = gem.IsCut() ? Gem.MakeCutGem(guid, gem.CutName, gem.IsLargeSize, true) : (Gem)RockGemMetalBase.Make(guid, true);
                            newGem.mIsLargeSize = gem.IsLargeSize;
                            botShopConsignmentRegisterObjectData.Destroy();
                            return newGem.ObjectId;
                        case Metal metal:
                            var newMetal = metal.IsMatchingCut("smelted") ? Metal.MakeSmeltedMetal(guid, metal.mIsLargeSize, true) : (Metal)RockGemMetalBase.Make(guid, true);
                            newMetal.mIsLargeSize = metal.mIsLargeSize;
                            botShopConsignmentRegisterObjectData.Destroy();
                            return newMetal.ObjectId;
                        default:
                            botShopConsignmentRegisterObjectData.Destroy();
                            return RockGemMetalBase.Make(guid, true)?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
                    }
                }
                case Terrarium terrarium:
                {
                    var guid = terrarium.InsectType;
                    botShopConsignmentRegisterObjectData.Destroy();
                    return Insect.Create(guid)?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
                }
                default:
                    return botShopConsignmentRegisterObjectData.ObjectId;
            }
        }
        
        public override Dictionary<string, List<StoreItem>> ItemDictionary(Sim sim)
		{
			if (mObjectsForSale == null)
			{
				mObjectsForSale = new List<BotShopConsignmentRegisterObjectData>();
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
				var list = new List<BotShopConsignmentRegisterData>(sData);
				foreach (var item in mObjectsForSale)
				{
					for (var i = 0; i < list.Count; i++)
					{
						if (item.DataGuid == list[i].Guid)
						{
							list.RemoveAt(i);
							break;
						}
					}
				}
				while (mObjectsForSale.Count < kNumberOfObjectsForSale && list.Count > 0)
				{
					var weightedRandomObjectFromList = RandomUtil.GetWeightedRandomObjectFromList(list);
					var botShopConsignmentRegisterObjectData = BotShopConsignmentRegisterObjectData.Create(weightedRandomObjectFromList);
					if (botShopConsignmentRegisterObjectData != null)
					{
						mObjectsForSale.Add(botShopConsignmentRegisterObjectData);
					}
					list.Remove(weightedRandomObjectFromList);
				}
			}
			var dictionary = new Dictionary<string, List<StoreItem>>();
			var storeItems = new List<StoreItem>();
			foreach (var objectForSale in mObjectsForSale)
			{
				storeItems.Add(new LimitedQuantityStoreItemWithTooltip(objectForSale.GetLocalizedName(), objectForSale.GetValue(), objectForSale, objectForSale.GetThumbnailKey(), objectForSale.GetStoreUiItemId(), CreateObjectCallBack, null, null, 1, objectForSale.CreateTooltip)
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
						storeItems.Add(new LimitedQuantityStoreItemWithTooltip(LocalizeString("UserConsignedItem", consignedObjects[i].DisplayName, Sim.ActiveActor.Household.Name), BotShopConsignmentRegisterData.GetRoundedValue(GetValueOfSale(consignedObjects[i], null)), consignedObjects[i].Object, consignedObjects[i].Thumbnail, consignedObjects[i].StoreUIItemID, null, null, null, 0, consignedObjects[i].CreateTooltip)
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
