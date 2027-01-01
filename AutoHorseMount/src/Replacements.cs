using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Destrospean.AutoHorseMount;
using Sims3.Gameplay.Destrospean.AutoHorseMount.Interactions;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.Routing;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace Destrospean.AutoHorseMount
{
    public static class Replacements
    {
        public abstract class RoutingComponentPatch : RoutingComponent
        {
	        public new RouteAction GetRouteActionForSubPath(Route route, uint subPathIndex, Route processedPath)
			{
				if (subPathIndex >= processedPath.GetNumPaths())
				{
					return null;
				}
				var pathData = processedPath.GetPathData(subPathIndex);
				if (Owner is Sim sim)
				{
					var slaveObjects = new List<GameObject>();
					var slavesRoute = false;
					var isSlaveRoute = IsSlaveRoute(sim, ref slaveObjects, ref slavesRoute, processedPath);
					sim.SimRoutingComponent.UpdateWalkStyle();
					var simWalkStyleRules = new SimWalkStyleRules(sim);
					var adjustedWalkStyleForRoute = simWalkStyleRules.GetAdjustedWalkStyleForRoute(processedPath);
					var canUseStroller = pathData.PathType == PathType.kStrollerPath && SimWalkStyleRules.CanUseStrollerForRequestedWalkStyle(sim.SimRoutingComponent.SimWalkStyle);
					if (canUseStroller)
					{
						canUseStroller = SimWalkStyleRules.IsWalking(adjustedWalkStyleForRoute);
					}
					if (!canUseStroller && sim.SimRoutingComponent.UsingStroller)
					{
						return new GetOutOfStrollerRouteAction(sim, processedPath);
					}
					if (sim.Posture is Ocean.PondAndOceanRoutingPosture pondAndOceanRoutingPosture)
					{
						switch (pondAndOceanRoutingPosture.WalkStyleToUse)
						{
							case Sim.WalkStyle.Wade:
								if (pathData.PathType != PathType.WadePath && pathData.PathType != PathType.OceanPath && pathData.PathType != PathType.PortalPath)
								{
									return new Ocean.GoFromPondOrOceanWalkToStandingRouteAction(sim);
								}
								break;
							case Sim.WalkStyle.Run:
							case Sim.WalkStyle.IceSkate:
							case Sim.WalkStyle.IceSkateSlow:
							case Sim.WalkStyle.IceSkateSlowPostStumble:
							case Sim.WalkStyle.IceSkateSlowPostStumble2:
							case Sim.WalkStyle.CautiousWalkPond:
								if (pathData.PathType != PathType.FrozenPondPath)
								{
									return new Ocean.GoFromPondOrOceanWalkToStandingRouteAction(sim);
								}
								break;
						}
					}
					if (Umbrella.ShouldPutAwayUmbrella(sim, pathData.PathType, adjustedWalkStyleForRoute))
					{
						return new Umbrella.PutAwayUmbrellaRouteAction(sim, processedPath);
					}
					switch (pathData.PathType)
					{
						case PathType.SimPath:
						case PathType.HorseLanePath:
						case PathType.VehiclePath when sim.IsInRidingPosture:
						{
							if (!SetTravelPreference.SimTravelPreferences.TryGetValue(sim.SimDescription.SimDescriptionId, out var travelPreference))
							{
								travelPreference = SetTravelPreference.kDefaultTravelPreference;
							}
							switch (travelPreference)
							{
								case SetTravelPreference.TravelPreferences.Vehicle:
									break;
								case SetTravelPreference.TravelPreferences.Horse:
									var location = LotLocation.Invalid;
									World.GetLotLocation(sim.Position, ref location);
									if (!sim.IsOutside || location.mLevel != 0 || processedPath.GetDistanceRemaining() < Main.kDistanceToDestinationSoSimWillRideHorse)
									{
										goto case SetTravelPreference.TravelPreferences.Vehicle;
									}
									var horseSimDescriptions = SimDescription.GetSimDescriptionsInWorld().FindAll(x => x.IsHorse && x.CreatedSim != null && !x.CreatedSim.IsInBeingRiddenPosture && !((x.CreatedSim.InteractionQueue.RunningInteraction as SocialInteractionB)?.LinkedInteractionInstance is Sim.Mount) && BorrowHorseSituation.IsPermittedToRide(sim, x.CreatedSim) && (x.CreatedSim.GetDistanceToObjectSquared(sim) < Sim.CallPet.kMinCallPetDistanceSqr || IsValidTargetCallPet(sim, x.CreatedSim)) && !Boat.IsEitherSimInABoat(sim, x.CreatedSim));
									if (horseSimDescriptions.Count > 0 && sim.IsHuman && !(sim.CurrentInteraction is Sim.Mount || sim.IsInRidingPosture))
									{
										var horse = SetPreferredHorse.SimPreferredHorseMap.TryGetValue(sim.SimDescription.SimDescriptionId, out var horseSimDescriptionId) ? SimDescription.Find(horseSimDescriptionId)?.CreatedSim : null;
										if (horse == null || !horseSimDescriptions.Exists(x => x.CreatedSim == horse))
										{
											horse = horseSimDescriptions[RandomUtil.GetInt(horseSimDescriptions.Count - 1)].CreatedSim;
										}
										var priority = sim.CurrentInteraction.GetPriority();
										var callPet = (CallPet)CallPet.Singleton.CreateInstance(horse, sim, new InteractionPriority(priority.Level, priority.Value + 1f), false, true);
										var mount = (Mount)Mount.Singleton.CreateInstance(horse, sim, new InteractionPriority(priority.Level, priority.Value + 1f), false, true);
										callPet.NextInteraction = mount;
										mount.NextInteraction = sim.CurrentInteraction;
										sim.InteractionQueue.PushAsContinuation(horse.GetDistanceToObjectSquared(sim) < Sim.CallPet.kMinCallPetDistanceSqr ? (InteractionInstance)mount : callPet, sim.CurrentInteraction.MustRun);
										return null;
									}
									goto case SetTravelPreference.TravelPreferences.Vehicle;
							}
							if (processedPath.GetDistanceRemaining() > 1.5f && Umbrella.ShouldStartUsingUmbrella(sim, adjustedWalkStyleForRoute))
							{
								return new Umbrella.PullOutUmbrellaRouteAction(sim, processedPath);
							}
							if (mPreviousRouteAction is Ocean.FollowOceanPathAction)
							{
								return new Ocean.GoFromPondOrOceanWalkToStandingRouteAction(sim);
							}
							return isSlaveRoute ? new FollowSubPathRouteAction(Owner, processedPath, slaveObjects, slavesRoute) : new FollowSubPathRouteAction(Owner, processedPath);
						}
						case PathType.OceanPath:
							return new Ocean.FollowOceanPathAction(sim, processedPath);
						case PathType.WadePath:
							return new Ocean.StartWadingRouteAction(sim, processedPath);
						case PathType.FrozenPondPath:
							return new PondManager.StartRoutingOnPondRouteAction(sim, processedPath);
						case PathType.kStrollerPath:
							if (canUseStroller && sim.CarryingChildPosture != null)
							{
								if (sim.CarryingChildPosture.Stroller != null)
								{
									return new FollowSubPathRouteAction(sim, processedPath, slaveObjects, slavesRoute);
								}
								var stroller = Stroller.GetStroller(sim, LotManager.GetLotAtPoint(route.GetCurrentStartPoint()));
								if (stroller != null)
								{
									processedPath.AddObjectToIgnoreForRoute(stroller.ObjectId);
									return new GetInStrollerRouteAction(Owner as Sim, processedPath);
								}
							}
							return new FollowSubPathRouteAction(Owner, processedPath);
						case PathType.VehiclePath:
						{
							if (!SetTravelPreference.SimTravelPreferences.TryGetValue(sim.SimDescription.SimDescriptionId, out var travelPreference))
							{
								travelPreference = SetTravelPreference.kDefaultTravelPreference;
							}
							switch (travelPreference)
							{
								case SetTravelPreference.TravelPreferences.Vehicle:
									break;
								case SetTravelPreference.TravelPreferences.Horse:
									var horseSimDescriptions = SimDescription.GetSimDescriptionsInWorld().FindAll(x => x.IsHorse && x.CreatedSim != null && !x.CreatedSim.IsInBeingRiddenPosture && !((x.CreatedSim.InteractionQueue.RunningInteraction as SocialInteractionB)?.LinkedInteractionInstance is Sim.Mount) && BorrowHorseSituation.IsPermittedToRide(sim, x.CreatedSim) && (x.CreatedSim.GetDistanceToObjectSquared(sim) < Sim.CallPet.kMinCallPetDistanceSqr || IsValidTargetCallPet(sim, x.CreatedSim)) && !Boat.IsEitherSimInABoat(sim, x.CreatedSim));
									if (horseSimDescriptions.Count > 0 && sim.IsHuman && !(sim.CurrentInteraction is Sim.Mount || sim.IsInRidingPosture))
									{
										var horse = SetPreferredHorse.SimPreferredHorseMap.TryGetValue(sim.SimDescription.SimDescriptionId, out var horseSimDescriptionId) ? SimDescription.Find(horseSimDescriptionId)?.CreatedSim : null;
										if (horse == null || !horseSimDescriptions.Exists(x => x.CreatedSim == horse))
										{
											horse = horseSimDescriptions[RandomUtil.GetInt(horseSimDescriptions.Count - 1)].CreatedSim;
										}
										var priority = sim.CurrentInteraction.GetPriority();
										var callPet = (CallPet)CallPet.Singleton.CreateInstance(horse, sim, new InteractionPriority(priority.Level, priority.Value + 1f), false, true);
										var mount = (Mount)Mount.Singleton.CreateInstance(horse, sim, new InteractionPriority(priority.Level, priority.Value + 1f), false, true);
										callPet.NextInteraction = mount;
										mount.NextInteraction = sim.CurrentInteraction;
										sim.InteractionQueue.PushAsContinuation(horse.GetDistanceToObjectSquared(sim) < Sim.CallPet.kMinCallPetDistanceSqr ? (InteractionInstance)mount : callPet, sim.CurrentInteraction.MustRun);
										return null;
									}
									goto case SetTravelPreference.TravelPreferences.Vehicle;
							}
							return new GetInVehicleRouteAction(Owner as Sim, processedPath);
						}
						case PathType.BoatPath:
							if (sim.Posture is SittingInBoat sittingInBoat && sittingInBoat.Container is IBoat boat)
							{
								return boat.IsSlaveRoute(ref slaveObjects, ref slavesRoute, processedPath) ? new BoatFollowSubPathRouteAction(boat as GameObject, processedPath, slaveObjects, slavesRoute) : new BoatFollowSubPathRouteAction(boat as GameObject, processedPath);
							}
							return new GetInBoatRouteAction(Owner as Sim, processedPath);
						case PathType.kUFOPath:
							return new GetInUFORouteAction(Owner as Sim, processedPath);
						case PathType.PortalPath:
						{
							var gameObject = GameObject.GetObject(pathData.ObjectId);
							if (gameObject?.PortalComponent == null)
							{
								break;
							}
							if (gameObject.PortalComponent.GetPortalObjectType() == PortalObjectType.RouteThroughPortalObject)
							{
								return isSlaveRoute ? new PortalRouteThroughAction(Owner as Sim, processedPath, gameObject, pathData.PortalStartPos, slaveObjects, slavesRoute) : new PortalRouteThroughAction(Owner as Sim, processedPath, gameObject, pathData.PortalStartPos);
							}
							return new PortalAnimateThroughAction(Owner as Sim, processedPath, gameObject, pathData.PortalStartPos);
						}
						case PathType.PortalTraversalPath:
						{
							var preferredLaneSelected = mPreviousRouteAction is PortalRouteThroughAction portalRouteThroughAction && portalRouteThroughAction.PreferredLaneSelected;
							var gameObject = GameObject.GetObject(pathData.ObjectId);
							if (gameObject?.PortalComponent != null)
							{
								return isSlaveRoute ? new PortalTraversalAction(Owner as Sim, processedPath, gameObject, pathData.PortalStartPos, preferredLaneSelected, slaveObjects, slavesRoute) : new PortalTraversalAction(Owner as Sim, processedPath, gameObject, pathData.PortalStartPos, preferredLaneSelected);
							}
							break;
						}
						case PathType.ElevatedTrainPath:
							return new GetInHoverTrainRouteAction(Owner as Sim, processedPath, pathData.ObjectId);
					}
				}
				else
				{
					switch (Owner)
					{
						case IBoat boat:
							var slaveRiders = new List<GameObject>();
							var slavesRoute = false;
							return boat.IsSlaveRoute(ref slaveRiders, ref slavesRoute, processedPath) ? new BoatFollowSubPathRouteAction(Owner, processedPath, slaveRiders, slavesRoute) : new BoatFollowSubPathRouteAction(Owner, processedPath);
						case Vehicle _:
							switch (pathData.PathType)
							{
								case PathType.SimPath:
								case PathType.VehiclePath:
								case PathType.PortalPath:
								case PathType.HorseLanePath:
									return new VehicleFollowSubPathRouteAction(Owner, processedPath);
								case PathType.BoatPath:
									return new BoatFollowSubPathRouteAction(Owner, processedPath);
							}
							break;
						case ILargeBird _:
						case MarineLifeBase _:
							return new FollowSubPathRouteAction(Owner, processedPath);
					}
				}
				return null;
			}
	        
	        public static bool IsValidTargetCallPet(Sim actor, Sim target)
	        {
		        if (!target.IsPet || WildHorses.IsWildHorse(target) || target.IsWildAnimal)
		        {
			        return false;
		        }
		        var relationship = target.GetRelationship(actor, false);
		        if (relationship == null)
		        {
			        return false;
		        }
		        var distanceToObjectSquared = target.GetDistanceToObjectSquared(actor);
		        if (target.LotCurrent != actor.LotCurrent && distanceToObjectSquared > Sim.CallPet.kMaxCallPetDistanceSqr || target.Household != actor.Household && relationship.CurrentLTRLiking < Sim.CallPet.kMinCallPetLTR || distanceToObjectSquared < Sim.CallPet.kMinCallPetDistanceSqr)
		        {
			        return false;
		        }
		        return !target.IsInBeingRiddenPosture && !((target.InteractionQueue.RunningInteraction as SocialInteractionB)?.LinkedInteractionInstance is Sim.Mount);
	        }
        }
    }
}
