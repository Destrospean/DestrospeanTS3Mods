using System.Collections.Generic;
using Destrospean.AutoHorseMount;
using Destrospean.Utils;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Destrospean.AutoHorseMount.Interactions;
using Sims3.Gameplay.Destrospean.Utils;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Situations;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Destrospean.AutoHorseMount
{
    public static class Main
    {
        [Tunable]
        public static float kDistanceToDestinationSoSimWillRideHorse = 50f;

        static Main()
        {
            CommonUtils.ReplaceMethod<RoutingComponent, Replacements.RoutingComponentPatch>(nameof(Replacements.RoutingComponentPatch.GetRouteActionForSubPath));
            var listeners = new List<EventListener>();
            LoadSaveManager.ObjectGroupsPreLoad += () =>
                {
                    InteractionTuningUtils.CopyTuning(typeof(Sim), typeof(Sim.CallPet.Definition), typeof(CallPet.Definition));
                    InteractionTuningUtils.CopyTuning(typeof(Sim), typeof(Sim.Mount.Definition), typeof(Mount.Definition));
                };
            World.sOnWorldLoadFinishedEventHandler += (sender, e) => DebugUtils.TryDisplayScriptError(() =>
                {
                    foreach (var household in Household.sHouseholdList)
                    {
                        household.HouseholdSimsChanged += OnHouseholdSimsChanged;
                    }
                    foreach (var sim in Queries.GetObjects<Sim>())
                    {
                        sim.AddInteraction(SetPreferredHorse.Singleton, true);
                        sim.AddInteraction(SetTravelPreference.Singleton, true);
                    }
                    listeners.Add(EventTracker.AddListener(EventTypeId.kSimDescriptionDisposed, OnSimDescriptionDisposedOrSimDied));
                    listeners.Add(EventTracker.AddListener(EventTypeId.kSimDied, OnSimDescriptionDisposedOrSimDied));
                    listeners.Add(EventTracker.AddListener(EventTypeId.kSimInstantiated, evt => DebugUtils.TryDisplayScriptError(() =>
                        {
                            if (evt.TargetObject is Sim sim)
                            {
                                sim.AddInteraction(SetPreferredHorse.Singleton, true);
                                sim.AddInteraction(SetTravelPreference.Singleton, true);
                            }
                            return ListenerAction.Keep;
                        }, out var retVal) ? ListenerAction.Keep : retVal));
                });
            World.sOnWorldQuitEventHandler += (sender, e) =>
                {
                    foreach (var household in Household.sHouseholdList)
                    {
                        household.HouseholdSimsChanged -= OnHouseholdSimsChanged;
                    }
                    foreach (var listener in listeners)
                    {
                        EventTracker.RemoveListener(listener);
                    }
                    listeners.Clear();
                };
            return;
            void OnHouseholdSimsChanged(HouseholdEvent householdEvent, IActor member, Household oldHousehold)
            {
                DebugUtils.TryDisplayScriptError(() =>
                    {
                        var entries = new Dictionary<ulong, ulong>();
                        foreach (var entry in SetPreferredHorse.SimPreferredHorseMap)
                        {
                            entries.Add(entry.Key, entry.Value);
                        }
                        foreach (var entry in entries)
                        {
                            var horse = SimDescription.Find(entry.Value)?.CreatedSim;
                            var rider = SimDescription.Find(entry.Key)?.CreatedSim;
                            if (horse == null || rider == null || !BorrowHorseSituation.IsPermittedToRide(rider, horse))
                            {
                                SetPreferredHorse.SimPreferredHorseMap.Remove(entry.Key);
                            }
                        }
                    });
            }
            ListenerAction OnSimDescriptionDisposedOrSimDied(Event evt)
            {
                return DebugUtils.TryDisplayScriptError(() =>
                    {
                        if (evt is SimDescriptionEvent simDescriptionEvent)
                        {
                            if (SimDescription.GetIMiniSimDescription(simDescriptionEvent.SimDescription.SimDescriptionId) == null)
                            {
                                SetTravelPreference.SimTravelPreferences.Remove(simDescriptionEvent.SimDescription.SimDescriptionId);
                            }
                            var entries = new Dictionary<ulong, ulong>();
                            foreach (var entry in SetPreferredHorse.SimPreferredHorseMap)
                            {
                                entries.Add(entry.Key, entry.Value);
                            }
                            foreach (var entry in entries)
                            {
                                if (entry.Key == simDescriptionEvent.SimDescription.SimDescriptionId || entry.Value == simDescriptionEvent.SimDescription.SimDescriptionId)
                                {
                                    SetPreferredHorse.SimPreferredHorseMap.Remove(entry.Key);
                                }
                            }
                        }
                        return ListenerAction.Keep;
                    }, out var retVal) ? ListenerAction.Keep : retVal;
            }
        }
    }
}
