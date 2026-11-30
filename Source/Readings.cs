using System;
using System.Globalization;

namespace StinkJars.Deployment
{
    internal enum RunState { Waiting, Installing, Complete, Failed }

    internal sealed class StepReading
    {
        internal readonly int Index;
        internal readonly int Count;

        private StepReading(int index, int count) { Index = index; Count = count; }

        internal static StepReading Parse(string index, string count)
        {
            int i, n;
            if (!Int32.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out i) ||
                !Int32.TryParse(count, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ||
                n < 1 || i < 0 || i > n) return null;
            return new StepReading(i, n);
        }

        internal static StepReading From(string index, string alternate, string count, string hostIndex, string hostCount)
        {
            return Parse(index, count) ?? Parse(alternate, count) ?? Parse(hostIndex, hostCount);
        }

        internal static int? Percent(StepReading step, RunState state)
        {
            if (state == RunState.Complete) return 100;
            // In an error branch, the instruction pointer describes the handler, not the failed action.
            if (step == null || state != RunState.Installing) return null;
            return Math.Min(99, (int)(100L * step.Index / step.Count));
        }
    }

    internal static class Readings
    {
        internal static string First(params string[] values)
        {
            foreach (string value in values)
                if (!String.IsNullOrWhiteSpace(value)) return value.Trim();
            return String.Empty;
        }

        internal static RunState State(string status, string action, StepReading step)
        {
            bool success = false;
            foreach (string part in (status ?? "").Split(',', ';'))
            {
                string token = part.Trim();
                if (String.Equals(token, "Error", StringComparison.OrdinalIgnoreCase)) return RunState.Failed;
                if (String.Equals(token, "Success", StringComparison.OrdinalIgnoreCase)) success = true;
            }
            if (success) return RunState.Complete;
            return String.IsNullOrWhiteSpace(action) && step == null ? RunState.Waiting : RunState.Installing;
        }

        internal static string Clock(string hostElapsed, string startUtc, DateTimeOffset now)
        {
            TimeSpan elapsed;
            // The TS owns this UTC anchor. A newly started window or a reset host clock cannot reset it.
            DateTimeOffset start;
            if (DateTimeOffset.TryParse(startUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out start) && start <= now)
            {
                elapsed = now - start;
            }
            else if (!TimeSpan.TryParse(hostElapsed, CultureInfo.InvariantCulture, out elapsed) || elapsed < TimeSpan.Zero)
                return "--:--:--";
            return String.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}",
                (long)elapsed.TotalHours, elapsed.Minutes, elapsed.Seconds);
        }
    }
}
