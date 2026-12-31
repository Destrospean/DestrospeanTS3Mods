using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Destrospean.AutoHorseMount.Interactions
{
    public class Mount : Sim.Mount
	{
		public new class Definition : InteractionDefinition<Sim, Sim, Mount>
		{
			private readonly Sim.Mount.Definition mBaseDefinition = new Sim.Mount.Definition();
			
			public override bool Test(Sim actor, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return mBaseDefinition.Test(actor, target, isAutonomous, ref greyedOutTooltipCallback);
			}
		}
		
		public InteractionInstance NextInteraction;
		
		public new static InteractionDefinition Singleton = new Definition();
		
		public override bool Run()
		{
			if (Target.Posture is TiedToPost)
			{
				mHitchingPost = Target.Posture.Container as IHitchingPost;
				if (!mHitchingPost?.GetUntieDefinition().CreateInstance(Target, Actor, GetPriority(), Autonomous, CancellableByPlayer).RunInteractionWithoutCleanup() ?? false)
				{
					return false;
				}
				Actor.RemoveExitReason(ExitReason.Finished);
			}
			if (!SafeToSync() || !(GlobalFunctions.CreateObjectOutOfWorld("horseMountDismountJig", ProductVersion.EP5) is SocialJigTwoPersonMountHorse socialJigTwoPersonMountHorse))
			{
				return false;
			}
			socialJigTwoPersonMountHorse.RegisterParticipants(Actor, Target);
			if (mHitchingPost != null)
			{
				mHitchingPost.SetHiddenFlags(HiddenFlags.Footprint);
				if (socialJigTwoPersonMountHorse.TryPlaceJigAndSetSide(Target.Position, Target.ForwardVector))
				{
					socialJigTwoPersonMountHorse.AddToWorld();
				}
				mHitchingPost.SetHiddenFlags(HiddenFlags.Nothing);
				mHitchingPost = null;
			}
			SocialJig = socialJigTwoPersonMountHorse;
			if (BeginSocialInteraction(new SocialInteractionB.Definition(null, Sim.LocalizeString(Target.IsFemale, "BeingMounted"), false), true, false))
			{
				var relationship = Relationship.Get(Actor, Target, false);
				var mountAcceptThreshold = Target.HasTrait(TraitNames.UntrainedHorse) ? TraitTuning.UntrainedHorseSaddleLtrThreshold : RidingSkill.kMinLtrForMountAccept;
				if (relationship == null && mountAcceptThreshold > 0f || relationship != null && relationship.CurrentLTRLiking < mountAcceptThreshold)
				{
					RunGenericPetReject();
					return false;
				}
				Umbrella.PopUmbrellaPostureIfNecessary(Actor, false);
				mLookAtsDisabled = true;
				Actor.LookAtManager.DisableLookAts();
				Target.LookAtManager.DisableLookAts();
				BeginCommodityUpdates();
				if (!SaddleHorse(out var isBareback, socialJigTwoPersonMountHorse.UsingLeftSide))
				{
					return false;
				}
				RidingPosture.AnimateAndStartRiding(Actor, Target, isBareback, socialJigTwoPersonMountHorse.IsMirrored);
				if (Target.SimDescription.HorseManager != null)
				{
					Target.SimDescription.HorseManager.mWasMountedFromLeft = socialJigTwoPersonMountHorse.UsingLeftSide;
				}
				FinishLinkedInteraction(true);
				EndCommodityUpdates(true);
				WaitForSyncComplete();
				if (NextInteraction != null)
				{
					Actor.InteractionQueue.PushAsContinuation(this, NextInteraction, MustRun, true);
				}
				return true;
			}
			return false;
		}
	}
}
