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

        public float Interval = 1f;

        public ActionScriptTaskRepeating(params Action[] actions)
        {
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
                    Simulator.Sleep((uint)SimClock.ConvertToTicks(Interval, TimeUnit.Minutes));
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
            Simulator.AddObject(new ActionScriptTaskRepeating(actions));
        }
    }
}
