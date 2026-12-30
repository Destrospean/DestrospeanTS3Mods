using System.Collections.Generic;
using Destrospean.Utils;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Destrospean.AutoHorseMount.Interactions;
using Sims3.Gameplay.Destrospean.Utils;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.ObjectComponents;
using Sims3.SimIFace;

namespace Destrospean.AutoHorseMount
{
    public class Main
    {
        [Tunable]
        protected static bool kInstantiator;

        static Main()
        {
            CommonUtils.ReplaceMethod<RoutingComponent, Replacements.RoutingComponentPatch>(nameof(Replacements.RoutingComponentPatch.GetRouteActionForSubPath));
            var listeners = new List<EventListener>();
            LoadSaveManager.ObjectGroupsPreLoad += () =>
                {
                    Sim.Mount.Singleton = new Mount.Definition();
                    InteractionTuningUtils.CopyTuning(typeof(Sim), typeof(Sim.Mount.Definition), typeof(Mount.Definition));
                };
            World.sOnWorldLoadFinishedEventHandler += (sender, e) => DebugUtils.TryDisplayScriptError(() =>
                {
                    listeners.Add(EventTracker.AddListener(EventTypeId.kSimInstantiated, evt => DebugUtils.TryDisplayScriptError(() =>
                        {
                            if (evt.TargetObject is Sim sim)
                            {
                            }
                            return ListenerAction.Keep;
                        }, out var retVal) ? ListenerAction.Keep : retVal));
                });
            World.sOnWorldQuitEventHandler += (sender, e) =>
                {
                    foreach (var listener in listeners)
                    {
                        EventTracker.RemoveListener(listener);
                    }
                    listeners.Clear();
                };
        }
    }
}
