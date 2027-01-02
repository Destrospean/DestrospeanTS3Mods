using Destrospean.Delegates;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Destrospean.Misc
{
    [Persistable(false)]
    public class ActionScriptTaskRepeating : ScriptTask
    {
        private Action[] mActions;

        public float Interval;

        public TimeUnit IntervalUnit;

        public ActionScriptTaskRepeating(params Action[] actions) : this(1f, TimeUnit.Minutes, actions)
        {
        }
        
        public ActionScriptTaskRepeating(float interval, TimeUnit intervalUnit, params Action[] actions)
        {
            Interval = interval;
            IntervalUnit = intervalUnit;
            mActions = actions;
        }
        
        public override void Simulate()
        {
            try
            {
                while (true)
                {
                    if (mActions != null)
                    {
                        foreach (var action in mActions)
                        {
                            action();
                        }
                    }
                    Simulator.Sleep((uint)SimClock.ConvertToTicks(Interval, IntervalUnit));
                }
            }
            catch (ResetException)
            {
            }
        }
        
        public void Start()
        {
            Simulator.AddObject(this);
        }

        public static void Start(params Action[] actions)
        {
            Start(1f, TimeUnit.Minutes, actions);
        }
        
        public static void Start(float interval, TimeUnit intervalUnit, params Action[] actions)
        {
            Simulator.AddObject(new ActionScriptTaskRepeating(interval, intervalUnit, actions));
        }
    }
}
