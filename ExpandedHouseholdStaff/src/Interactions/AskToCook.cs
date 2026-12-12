using System.Collections.Generic;
using Destrospean.Utils;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Destrospean.ExpandedHouseholdStaff.Services;
using Sims3.Gameplay.Destrospean.ExpandedHouseholdStaff.Situations;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Sims3.Gameplay.Destrospean.ExpandedHouseholdStaff.Interactions
{
    public class AskToCook : SocialInteraction
	{
		public class Cook : Fridge_Have
		{
			public new class Definition : FoodMenuInteractionDefinition<Fridge, Cook>
			{
				static Definition()
				{
					Maid.AddInappropriateAction(TryFindSnack, false);
				}
				
				public Definition()
				{
				}

				public Definition(string menuText, Recipe recipe, string[] menuPath, GameObject objectClickedOn, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, bool wasHaveSomething, int cost) : base(menuText, recipe, menuPath, objectClickedOn, destination, quantity, repetition, wasHaveSomething, cost)
				{
				}

				public override void AddInteractions(InteractionObjectPair iop, Sim sim, Fridge fridge, List<InteractionObjectPair> results)
				{
					if (sim == null)
					{
						return;
					}
					var lotHasCounter = Food.LotHasUsableCounter(fridge.LotCurrent);
					var lotHasStove = Food.LotHasUsableStove(fridge.LotCurrent);
					var lotHasMicrowave = Food.LotHasUsableMicrowave(fridge.LotCurrent);
					var lotHasGrill = Food.LotHasUsableGrill(fridge.LotCurrent);
					var lotCurrent = fridge.LotCurrent;
					if (lotCurrent == sim.LotHome || (lotCurrent.IsResidentialLot && sim.Household.IsGreetedOnLot(lotCurrent, ObjectGuid.InvalidObjectGuid)))
					{
						AddFoodPrepInteractions(iop, sim, results, null);
					}
					Food.StringIndices stringIndex;
					if ((sim.HasTrait(TraitNames.PartyAnimal) || sim.BuffManager.HasElement(BuffNames.Blizzard)) && Party.IsInvolvedInAnyTypeOfParty(sim))
					{
						stringIndex = Food.StringIndices.PartySnack;
					}
					else if (sim.HasTrait(TraitNames.Evil))
					{
						stringIndex = Food.StringIndices.EvilSnack;
					}
					else if (sim.HasTrait(TraitNames.EnvironmentallyConscious))
					{
						stringIndex = Food.StringIndices.OrganicSnack;
					}
					else if (sim.HasTrait(TraitNames.Good))
					{
						stringIndex = Food.StringIndices.GoodSnack;
					}
					else
					{
						stringIndex = !sim.TraitManager.HasElement(TraitNames.Mooch) || lotCurrent == sim.LotHome ? Food.StringIndices.HaveSnack : Food.StringIndices.MoochSnack;
					}
					var menuPath = new[]
						{
							Food.GetString(stringIndex) + Localization.Ellipsis
						};
					foreach (var snack in Recipe.Snacks)
					{
						if ((snack.CookingProcessData.UsesAMicrowave && sim.SimDescription.ChildOrBelow) || (snack.AdultOnly && (sim.SimDescription.TeenOrBelow || sim.SimDescription.IsPregnant)) || Fridge.sExcludeList.Contains(snack.Key))
						{
							continue;
						}
						switch (snack.Key)
						{
						case "VampireJuice":
						case "VampireJuiceEP7":
							if (!sim.SimDescription.IsVampire)
							{
								continue;
							}
							break;
						case "PineappleJuice":
						case "VirginPineappleJuice":
						case "CoconutJuice":
						case "VirginCoconutJuice":
							continue;
						}
						if (snack.DoesLotHaveRightTech(lotHasCounter, lotHasStove, lotHasMicrowave, lotHasGrill, Recipe.MealQuantity.Single) == Recipe.CanMakeFoodTestResult.Pass)
						{
							results.Add(new InteractionObjectPair(Create(snack.GenericName, snack, menuPath, null, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, 0), iop.Target));
						}
					}
				}

				public override FoodMenuInteractionDefinition<Fridge, Cook> Create(string menuText, Recipe recipe, string[] menuPath, GameObject objectClickedOn, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, bool bWasHaveSomething, int cost)
				{
					return new Definition(menuText, recipe, menuPath, objectClickedOn, destination, quantity, repetition, bWasHaveSomething, cost);
				}

				public override bool SpecificTest(Sim actor, Fridge target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.FridgeInventory == null && target.LotCurrent != null && !target.LotCurrent.IsCommunityLot || isAutonomous && actor.SimDescription.IsRobot)
					{
						return false;
					}
					if (ChosenRecipe == null)
					{
						return !target.InUse;
					}
					return Food.PrepareTestResultCheckAndGrayedOutPieMenuSet(actor, ChosenRecipe, Food.CanMake(ChosenRecipe, true, true, Recipe.MealTime.DO_NOT_CHECK, Repetition, target.LotCurrent, actor, Quantity, Cost, ObjectClickedOn), ref greyedOutTooltipCallback);
				}

				public static InteractionObjectPair TryFindSnack(MaidSituation situation)
				{
					var fridges = Queries.GetObjects<Fridge>(situation.Lot);
					if (fridges == null || fridges.Length == 0)
					{
						return null;
					}
					var interactionObjectPairs = new List<InteractionObjectPair>();
					var randomObjectFromList = RandomUtil.GetRandomObjectFromList(fridges);
					if (randomObjectFromList == null)
					{
						return interactionObjectPairs.Count == 0 ? null : RandomUtil.GetRandomObjectFromList(interactionObjectPairs);
					}
					var lotHasCounter = Food.LotHasUsableCounter(randomObjectFromList.LotCurrent);
					var lotHasStove = Food.LotHasUsableStove(randomObjectFromList.LotCurrent);
					var lotHasMicrowave = Food.LotHasUsableMicrowave(randomObjectFromList.LotCurrent);
					var lotHasGrill = Food.LotHasUsableGrill(randomObjectFromList.LotCurrent);
					foreach (var snack in Recipe.Snacks)
					{
						if ((snack.CookingProcessData.UsesAMicrowave && situation.Worker.SimDescription.ChildOrBelow) || snack.DoesLotHaveRightTech(lotHasCounter, lotHasStove, lotHasMicrowave, lotHasGrill, Recipe.MealQuantity.Single) != Recipe.CanMakeFoodTestResult.Pass)
						{
							continue;
						}
						interactionObjectPairs.Add(new InteractionObjectPair((Singleton as Definition)?.Create(snack.GenericName, snack, null, null, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, 0), randomObjectFromList));
					}
					return interactionObjectPairs.Count == 0 ? null : RandomUtil.GetRandomObjectFromList(interactionObjectPairs);
				}
			}

			public new static InteractionDefinition Singleton = new Definition();
			
			public override void Init(ref InteractionInstanceParameters parameters)
			{
				base.Init(ref parameters);
				Initialize(ref parameters);
			}
			
			public override void Initialize(ref InteractionInstanceParameters parameters)
			{
				var definition = parameters.InteractionDefinition as Definition;
				MenuText = definition.MenuText;
				MenuPath = definition.MenuPath;
				mbWasHaveSomething = definition.WasHaveSomething;
				Destination = definition.Destination;
				Quantity = definition.Quantity;
				if (definition.ChosenRecipe == null)
				{
					if (Autonomous && Actor.SimDescription.IsVampire)
					{
						if (GameUtils.IsInstalled(ProductVersion.EP7))
						{
							ChosenRecipe = Recipe.NameToRecipeHash["VampireJuiceEP7"];
						}
						else
						{
							ChosenRecipe = Recipe.NameToRecipeHash["VampireJuice"];
						}
					}
					else if (Autonomous && Actor.SimDescription.IsZombie)
					{
						ChosenRecipe = Recipe.NameToRecipeHash["BrainFreeze"];
					}
					else
					{
						var lotCurrent = parameters.Actor.LotCurrent;
						if (lotCurrent != null && lotCurrent.GetSims(ShouldCookFor).Count > 1)
						{
							Quantity = Recipe.MealQuantity.Group;
						}
						ChosenRecipe = Food.ChooseRecipeRandomly(parameters.Target.LotCurrent, parameters.Actor as Sim, parameters.Autonomous, null, Quantity);
						if (!ChosenRecipe.CanMakeGroupServing && Quantity == Recipe.MealQuantity.Group)
						{
							Quantity = Recipe.MealQuantity.Single;
						}
					}
					ObjectClickedOn = parameters.Target as GameObject;
				}
				else
				{
					ChosenRecipe = definition.ChosenRecipe;
					ObjectClickedOn = definition.ObjectClickedOn;
					Repetition = definition.Repetition;
				}
			}
			
			public override bool Run()
			{
				if (CheckForCancelAndCleanup())
				{
					return false;
				}
				if (!Target.RouteToOpen(this, true))
				{
					return false;
				}
				if (Target.InUse)
				{
					Actor.AddExitReason(ExitReason.RouteFailed);
					return false;
				}
				mImpassableRegion.AddMember(Actor);
				mImpassableRegion.AddMember(Target);
				mImpassableRegion.UpdateFootprint();
				StandardEntry();
				if (Actor.SimDescription.TeenOrAbove && !ChosenRecipe.IsSnack)
				{
					Actor.SkillManager.AddElement(SkillNames.Cooking);
				}
				var success = true;
				var chosenIngredients = new List<Ingredient>();
				if (UseUpIngredientsFrom(ChosenRecipe, Actor, ref chosenIngredients, Quantity) || Actor.IsNPC)
				{
					Fridge.EnterStateMachine(this);
					if (!(GlobalFunctions.CreateObjectOutOfWorld(ChosenRecipe.ObjectToCreateInFridge, ChosenRecipe.ModelCodeVersion) is IRemovableFromFridgeAsInitialRecipeStep removableFromFridgeAsInitialRecipeStep))
					{
						return false;
					}
					removableFromFridgeAsInitialRecipeStep.AddToUseList(Actor);
					try
					{
						Target.PutOnFridgeShelf(removableFromFridgeAsInitialRecipeStep);
						((IPartOfCookingProcess)removableFromFridgeAsInitialRecipeStep).CookingProcess = new CookingProcess(ChosenRecipe, chosenIngredients, ObjectClickedOn, Target.LotCurrent, Destination, Quantity, Repetition, MenuText, MenuPath, removableFromFridgeAsInitialRecipeStep as IPartOfCookingProcess, Actor);
						removableFromFridgeAsInitialRecipeStep.InitializeForRecipe(ChosenRecipe, false);
						CookingProcess.MoveToNextStep(removableFromFridgeAsInitialRecipeStep as IPartOfCookingProcess, Actor);
						SetActor(removableFromFridgeAsInitialRecipeStep.ActorNameForFridge, removableFromFridgeAsInitialRecipeStep);
						if (mbWasHaveSomething)
						{
							AnimateSim("Ponder");
						}
						AnimateSim("Remove - " + removableFromFridgeAsInitialRecipeStep.ActorNameForFridge);
						TriggerWatchCookingReactionBroadcaster();
					}
					catch
					{
						removableFromFridgeAsInitialRecipeStep.Destroy();
						throw;
					}
					CarrySystem.EnterWhileHolding(Actor, removableFromFridgeAsInitialRecipeStep, false);
					if (CheckForCancelAndCleanup())
					{
						return false;
					}
					if (Actor.HasTrait(TraitNames.NaturalCook))
					{
						TraitTipsManager.ShowTraitTip(13271263770231522448uL, Actor, TraitTipsManager.TraitTipCounterIndex.NaturalCook, TraitTipsManager.kNaturalCookCountOfMealsCooked);
					}
					if (Actor.HasTrait(TraitNames.Vegetarian))
					{
						TraitTipsManager.ShowTraitTip(13271263770231522928uL, Actor, TraitTipsManager.TraitTipCounterIndex.Vegetarian, TraitTipsManager.kVegetarianCountOfMealsCooked);
					}
					PushNextInteraction(removableFromFridgeAsInitialRecipeStep, (GameObject)removableFromFridgeAsInitialRecipeStep);
					AnimateSim("Exit - Standing");
				}
				else
				{
					success = false;
				}
				StandardExit();
				if (success)
				{
					ActiveTopic.AddToSim(Actor, "Has Made Food");
				}
				return success;
			}
		}

		public class Definition : FoodMenuInteractionDefinition<Sim, AskToCook>
		{
			public Definition()
			{
			}

			public Definition(string menuText, Recipe recipe, string[] menuPath, GameObject objectClickedOn, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, bool wasHaveSomething, int cost) : base(menuText, recipe, menuPath, objectClickedOn, destination, quantity, repetition, wasHaveSomething, cost)
			{
			}

			public override void AddInteractions(InteractionObjectPair iop, Sim actor, Sim target, List<InteractionObjectPair> results)
			{
				if (actor.Household == null)
				{
					return;
				}
				var lotHome = actor.LotHome;
				if (lotHome == null)
				{
					return;
				}
				var mealTime = Food.GetCurrentMealTime();
				var pathBeginning = Localization.LocalizeString(LocalizationKey + ":Path", (target.Service as CustomService)?.Profile.Title);
				List<Ingredient> lotIngredients = null;
				var sharedFridgeInventory = lotHome.GetSharedFridgeInventory(actor);
				if (sharedFridgeInventory?.Inventory != null)
				{
					lotIngredients = Recipe.GetCookableIngredients(sharedFridgeInventory.Inventory);
				}
				var cookableIngredients = Recipe.GetCookableIngredients(actor.Inventory);
				foreach (var recipe in Food.GetAvailableRecipes(iop.Target.LotCurrent, target, false, false, false))
				{
					var cost = recipe.CalculateCost(cookableIngredients, lotIngredients);
					var menuText = actor.HasTrait(TraitNames.Vegetarian) ? recipe.GenericVegetarianName : recipe.GenericName;
					if (recipe.IsDessert)
					{
						var isCommunityLot = recipe.CanMakeSingleServing && iop.Target.LotCurrent.IsCommunityLot;
						var quantity = Recipe.MealQuantity.Group;
						if (isCommunityLot)
						{
							quantity = Recipe.MealQuantity.Single;
						}
						if (recipe.CanMakeGroupServing || isCommunityLot)
						{
							results.Add(new InteractionObjectPair(Create(menuText, recipe, new[]
								{
									pathBeginning,
									Localization.LocalizeString(LocalizationKey + "/Paths:Dessert")
								}, target, Recipe.MealDestination.SurfaceOrEat, quantity, Recipe.MealRepetition.MakeOne, false, cost), iop.Target));
						}
					}
					else if (recipe.IsPetFood)
					{
						results.Add(new InteractionObjectPair(Create(menuText, recipe, new[]
							{
								pathBeginning,
								Localization.LocalizeString(LocalizationKey + "/Paths:Pet")
							}, target, Recipe.MealDestination.SurfaceOnly, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, cost), iop.Target));
					}
					else if (recipe.IsAvailableFor(mealTime))
					{
						if (recipe.CanMakeSingleServing && (!actor.HasTrait(TraitNames.Vegetarian) || recipe.IsVegetarian || recipe.HasVegetarianAlternative))
						{
							results.Add(new InteractionObjectPair(Create(menuText, recipe, new[]
								{
									pathBeginning,
									Localization.LocalizeString(LocalizationKey + "/Paths:Single")
								}, target, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, cost), iop.Target));
						}
						if (recipe.CanMakeGroupServing)
						{
							results.Add(new InteractionObjectPair(Create(menuText, recipe, new[]
								{
									pathBeginning,
									Localization.LocalizeString(LocalizationKey + "/Paths:Group")
								}, target, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Group, Recipe.MealRepetition.MakeOne, false, cost), iop.Target));
						}
					}
				}
			}

			public override FoodMenuInteractionDefinition<Sim, AskToCook> Create(string menuText, Recipe recipe, string[] menuPath, GameObject objectClickedOn, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, bool wasHaveSomething, int cost)
			{
				return new Definition(menuText, recipe, menuPath, objectClickedOn, destination, quantity, repetition, wasHaveSomething, cost);
			}

			public override bool SpecificTest(Sim actor, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return (ServiceSituation.FindServiceSituationInvolving(target) as CustomServiceSituation)?.Worker?.Service is CustomService service && service.Profile.CanBeAskedToCook && Food.PrepareTestResultCheckAndGrayedOutPieMenuSet(target, ChosenRecipe, Food.CanMake(ChosenRecipe, true, true, Recipe.MealTime.DO_NOT_CHECK, Repetition, target.LotCurrent, target, Quantity, Cost, ObjectClickedOn), ref greyedOutTooltipCallback);
			}
		}
		
		public static readonly string LocalizationKey = typeof(AskToCook).GetLocalizationKey();

		public static InteractionDefinition Singleton = new Definition();

		public static InteractionInstance CreatePrepareFoodInteraction(Fridge fridge, Sim cook, Sim simToCookFor, string recipeKey, bool autonomous, Recipe.MealQuantity quantity, Recipe.MealDestination destination)
		{
			Recipe recipe = null;
			var skill = cook.SkillManager.GetSkill<Cooking>(SkillNames.Cooking);
			if (recipeKey != null && skill != null && skill.KnownRecipes.Contains(recipeKey))
			{
				Recipe.NameToRecipeHash.TryGetValue(recipeKey, out recipe);
			}
			if (recipe == null)
			{
				recipe = Food.ChooseRecipeRandomly(cook.LotCurrent, cook, simToCookFor, autonomous, null, quantity);
			}

			if (recipe == null)
				return null;
			var cost = recipe.CalculateCost(simToCookFor);
			var parameters = new InteractionInstanceParameters(new InteractionObjectPair(new Cook.Definition("", recipe, new string[0], fridge, destination, quantity, Recipe.MealRepetition.MakeOne, false, cost), fridge), cook, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, true);
			return Cook.Singleton.CreateInstanceFromParameters(ref parameters);
		}
		
		public static bool PushPrepareFoodInteraction(Sim cook, Sim simToCookFor, string recipeKey, Recipe.MealQuantity quantity, Recipe.MealDestination destination)
		{
			var prepareFoodInteraction = CreatePrepareFoodInteraction(GlobalFunctions.GetClosestObject(new List<Fridge>(cook.LotCurrent.GetObjects<Fridge>()), cook), cook, simToCookFor, recipeKey, true, quantity, destination);
			if (prepareFoodInteraction == null)
			{
				return false;
			}
			prepareFoodInteraction.SetPriority(new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior, Babysitter.GetNewInteractionPriorityValue(cook)));
			cook.InteractionQueue.AddAfterCheckingForDuplicates(prepareFoodInteraction);
			return true;
		}
		
		public override bool Run()
		{
			Actor.EnterSocializingPosture(Target);
			Actor.SocialComponent.UpdateUI = false;
			Target.SocialComponent.UpdateUI = false;
			Actor.SocialComponent.StartSocializingWith(Target);
			InitiateSocialUI(Actor, Target);
			Actor.SynchronizationLevel = Sim.SyncLevel.NotStarted;
			Target.SynchronizationLevel = Sim.SyncLevel.NotStarted;
			if (!BeginSocialInteraction(new SocialInteractionB.Definition(null, "abc", false), false, true))
			{
				return true;
			}
			BeginCommodityUpdates();
			mCurrentStateMachine = StateMachineClient.Acquire(Simulator.CurrentTask, "social_AskFor");
			ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.DoubleBalloonData("balloon_frypan", "balloon_question");
			balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
			balloonData.Duration = ThoughtBalloonDuration.Medium;
			Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			mCurrentStateMachine.SetActor("x", Actor);
			mCurrentStateMachine.SetActor("y", Target);
			mCurrentStateMachine.EnterState("x", "Enter");
			mCurrentStateMachine.EnterState("y", "Enter");
			mCurrentStateMachine.RequestState(false, "y", "Friendly");
			mCurrentStateMachine.RequestState(true, "x", "Friendly");
			EndCommodityUpdates(true);
			Actor.ClearSynchronizationData();
			EventTracker.SendEvent(EventTypeId.kSocialInteraction, Actor, Target);
			EventTracker.SendEvent(new SocialEvent(EventTypeId.kSocialInteraction, Actor, Target, "Chat", true, !Rejected, false, CommodityTypes.Undefined));
			return InteractionDefinition is Definition definition && PushPrepareFoodInteraction(Target, Actor, definition.ChosenRecipe.Key, definition.Quantity, definition.Destination);
		}
		
		public static bool UseUpIngredientsForOneServing(Recipe recipe, Sim sim, ref List<Ingredient> chosenIngredients)
		{
			if (sim.Household?.SharedFridgeInventory == null)
			{
				return false;
			}
			var toRemoveFromFridge = new List<Ingredient>();
			var toRemoveFromSim = new List<Ingredient>();
			var cost = recipe.CalculateCost(Recipe.GetCookableIngredients(sim.Inventory), Recipe.GetCookableIngredients(sim.Household.SharedFridgeInventory.Inventory), ref toRemoveFromSim, ref toRemoveFromFridge, out var remainingIngredients);
			if (cost == int.MinValue)
			{
				return false;
			}
			foreach (var ingredient in toRemoveFromSim)
			{
				sim.Inventory.RemoveByForce(ingredient);
			}
			foreach (var ingredient in toRemoveFromFridge)
			{
				sim.Household.SharedFridgeInventory.Inventory.RemoveByForce(ingredient);
			}
			chosenIngredients.AddRange(toRemoveFromSim);
			chosenIngredients.AddRange(toRemoveFromFridge);
			if (cost > 0)
			{
				foreach (var ingredientData in remainingIngredients)
				{
					var data = ingredientData;
					if (ingredientData.IsAbstract)
					{
						data = IngredientData.GetCheapestIngredientOfAbstractType(ingredientData.Key, true);
					}
					var ingredient = Ingredient.Create(data, Recipe.kFridgeQualityOfIngredientsPurchased, false, false, PlayerDisclosure.Exposed);
					if (ingredient != null)
					{
						chosenIngredients.Add(ingredient);
					}
				}
				var household = sim.Household;
				if (sim.LotCurrent.Household != null)
				{
					household = sim.LotCurrent.Household;
				}
				if (cost > household.FamilyFunds)
				{
					household.UnpaidBills += cost;
					sim.ShowTNSIfSelectable(Localization.LocalizeString("Gameplay/Objects/CookingObjects/Food:NotEnoughMoneyUnpaidBills", sim, cost), StyledNotification.NotificationStyle.kGameMessageNegative, ObjectGuid.InvalidObjectGuid, sim.ObjectId);
				}
				else
				{
					household.ModifyFamilyFunds(-cost);
					Tutorialette.TriggerLesson(Lessons.Groceries, sim);
				}
			}
			return true;
		}
		
		public static bool UseUpIngredientsFrom(Recipe recipe, Sim sim, ref List<Ingredient> chosenIngredients, Recipe.MealQuantity quantity)
		{
			return UseUpIngredientsForOneServing(recipe, sim, ref chosenIngredients);
		}
	}
}
