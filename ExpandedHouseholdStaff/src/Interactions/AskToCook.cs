using System.Collections.Generic;
using Destrospean.Utils;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Destrospean.ExpandedHouseholdStaff.Services;
using Sims3.Gameplay.Destrospean.ExpandedHouseholdStaff.Situations;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Destrospean.ExpandedHouseholdStaff.Interactions
{
    public class AskToCook : SocialInteraction
	{
		public class Definition : FoodMenuInteractionDefinition<Sim, AskToCook>
		{
			public Definition()
			{
			}

			public Definition(string menuText, Recipe recipe, string[] menuPath, GameObject objectClickedOn, Recipe.MealDestination destination, Recipe.MealQuantity quantity, Recipe.MealRepetition repetition, bool wasHaveSomething, int cost) : base(menuText, recipe, menuPath, objectClickedOn, destination, quantity, repetition, wasHaveSomething, cost)
			{
			}
			
			public void AddFoodPrepInteractions(InteractionObjectPair iop, Sim simToCookFor, List<InteractionObjectPair> results, Sim cook)
			{
				if (simToCookFor.Household == null)
				{
					return;
				}
				var lotHome = simToCookFor.LotHome;
				if (lotHome == null)
				{
					return;
				}
				var mealTime = Food.GetCurrentMealTime();
				var pathBeginning = Localization.LocalizeString(LocalizationKey + ":Path", (cook.Service as CustomService)?.Profile.Title);
				List<Ingredient> lotIngredients = null;
				var sharedFridgeInventory = lotHome.GetSharedFridgeInventory(simToCookFor);
				if (sharedFridgeInventory?.Inventory != null)
				{
					lotIngredients = Recipe.GetCookableIngredients(sharedFridgeInventory.Inventory);
				}
				var cookableIngredients = Recipe.GetCookableIngredients(simToCookFor.Inventory);
				foreach (var recipe in Food.GetAvailableRecipes(iop.Target.LotCurrent, simToCookFor, false, false, false))
				{
					var cost = recipe.CalculateCost(cookableIngredients, lotIngredients);
					var menuText = simToCookFor.HasTrait(TraitNames.Vegetarian) ? recipe.GenericVegetarianName : recipe.GenericName;
					InteractionObjectPair interactionObjectPair;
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
							interactionObjectPair = new InteractionObjectPair(Create(menuText, recipe, new[]
								{
									pathBeginning,
									Localization.LocalizeString(LocalizationKey + "/Paths:Dessert")
								}, cook, Recipe.MealDestination.SurfaceOrEat, quantity, Recipe.MealRepetition.MakeOne, false, cost), iop.Target);
							results.Add(interactionObjectPair);
						}
					}
					else if (recipe.IsPetFood)
					{
						interactionObjectPair = new InteractionObjectPair(Create(menuText, recipe, new[]
							{
								pathBeginning,
								Localization.LocalizeString(LocalizationKey + "/Paths:Pet")
							}, cook, Recipe.MealDestination.SurfaceOnly, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, cost), iop.Target);
						results.Add(interactionObjectPair);
					}
					else if (recipe.IsAvailableFor(mealTime))
					{
						if (recipe.CanMakeSingleServing && (!simToCookFor.HasTrait(TraitNames.Vegetarian) || recipe.IsVegetarian || recipe.HasVegetarianAlternative))
						{
							interactionObjectPair = new InteractionObjectPair(Create(menuText, recipe, new[]
								{
									pathBeginning,
									Localization.LocalizeString(LocalizationKey + "/Paths:Single")
								}, cook, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Single, Recipe.MealRepetition.MakeOne, false, cost), iop.Target);
							results.Add(interactionObjectPair);
						}
						if (recipe.CanMakeGroupServing)
						{
							interactionObjectPair = new InteractionObjectPair(Create(menuText, recipe, new[]
								{
									pathBeginning,
									Localization.LocalizeString(LocalizationKey + "/Paths:Group")
								}, cook, Recipe.MealDestination.SurfaceOrEat, Recipe.MealQuantity.Group, Recipe.MealRepetition.MakeOne, false, cost), iop.Target);
							results.Add(interactionObjectPair);
						}
					}
				}
			}

			public override void AddInteractions(InteractionObjectPair iop, Sim actor, Sim target, List<InteractionObjectPair> results)
			{
				AddFoodPrepInteractions(iop, actor, results, target);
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

		public static bool PushPrepareFoodInteraction(Sim cook, Sim simToCookFor, string recipeKey, Recipe.MealQuantity quantity, Recipe.MealDestination destination)
		{
			var prepareFoodInteraction = GlobalFunctions.GetClosestObject(new List<Fridge>(cook.LotCurrent.GetObjects<Fridge>()), cook)?.CreatePrepareFoodInteraction(cook, simToCookFor, recipeKey, true, quantity, destination);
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
	}
}
