using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;

namespace Sims3.Gameplay.Destrospean.AutoHorseMount.Interactions
{
    public class CallPet : Sim.CallPet
	{
		public new class Definition : InteractionDefinition<Sim, Sim, CallPet>
		{
			private readonly Sim.CallPet.Definition mBaseDefinition = new Sim.CallPet.Definition();
			
			public override bool Test(Sim actor, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return mBaseDefinition.Test(actor, target, isAutonomous, ref greyedOutTooltipCallback);
			}

			public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
			{
				mBaseDefinition.PopulatePieMenuPicker(ref parameters, out listObjs, out headers, out NumSelectableRows);
			}
		}
		
		public InteractionInstance NextInteraction;
		
		public new static InteractionDefinition Singleton = new Definition();

		public override bool Run()
		{
			if (Target == Actor)
			{
				mCallTargetSimDesc = GetSelectedObject() as SimDescription;
			}
			else
			{
				mCallTargetSimDesc = Target.SimDescription;
			}
			var target = mCallTargetSimDesc?.CreatedSim;
			if (target == null)
			{
				return false;
			}
			if (Actor.IsInRidingPosture)
			{
				if (!Actor.Posture.GetStandingTransition().RunInteraction())
				{
					return false;
				}
				Actor.ClearExitReasons();
			}
			Actor.RouteTurnToFace(target.Position);
			EnterStateMachine("CallPet", "Enter", "x");
			AnimateSim("Call Pet");
			var relationship = Actor.GetRelationship(target, true);
			if (relationship.LTR.Liking < kLTRLikingThreshold && !RandomUtil.RandomChance01(kAcceptChance))
			{
				return false;
			}
			Actor.LoopIdle();
			DoTimedLoop(target.TraitManager.HasAnyElement(TraitNames.LazyPet, TraitNames.LazyHorse, TraitNames.ShyPet) ? RandomUtil.GetFloat(kLazyOrShyPetWaitTimeSimMinutes[0], kLazyOrShyPetWaitTimeSimMinutes[1]) : RandomUtil.GetFloat(kNormalPetWaitTimeSimMinutes[0], kNormalPetWaitTimeSimMinutes[1]));
			AnimateSim("Exit");
			BeginCommodityUpdates();
			var beCalledOverPet = Sim.BeCalledOverPet.Singleton.CreateInstance(Actor, target, GetPriority(), false, true);
			beCalledOverPet.LinkedInteractionInstance = this;
			target.InteractionQueue.Add(beCalledOverPet);
			var succeeded = DoLoop(ExitReason.Default);
			EndCommodityUpdates(succeeded);
			if (Actor.HasExitReason(ExitReason.Finished))
			{
				succeeded = RandomUtil.CoinFlip() ? Actor.InteractionQueue.TryPushAsContinuation(this, new SocialInteractionA.Definition("Pet On Floor Auto Accept", new string[0], null, false), target) : Actor.InteractionQueue.TryPushAsContinuation(this, new SocialInteractionA.Definition("PraisePet", new string[0], null, false), target);
			}
			return succeeded && (NextInteraction == null || Actor.InteractionQueue.PushAsContinuation(this, NextInteraction, MustRun, true));
		}
	}
}
