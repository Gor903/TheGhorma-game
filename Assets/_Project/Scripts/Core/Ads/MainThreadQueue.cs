using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Not the plugin's own executor: there one failing action drops every action after it.
    public sealed class MainThreadQueue
    {
        readonly object gate = new object();
        List<Action> waiting = new List<Action>();
        List<Action> running = new List<Action>();

        public void Post(Action action)
        {
            lock (gate) waiting.Add(action);
        }

        // An action posted while this runs waits for the next call.
        public void Run(Action<Exception> report)
        {
            lock (gate)
            {
                if (waiting.Count == 0) return;
                (waiting, running) = (running, waiting);
            }
            foreach (Action action in running)
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    report(e);
                }
            }
            running.Clear();
        }
    }
}
