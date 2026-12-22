using System;
using System.Diagnostics;
using System.Globalization;

namespace WinIsland
{
    /// <summary>Measures the island's own cost (CPU, memory, redraws) so it can be checked on any PC in About.</summary>
    sealed class PerfStats
    {
        readonly Process self = Process.GetCurrentProcess();
        readonly DateTime started = DateTime.UtcNow;
        TimeSpan lastCpu; DateTime lastWall; double cpuPct = -1, peakCpu;
        long frames, frameTicks, windowFrames; DateTime windowStart = DateTime.UtcNow; double fps;
        int ticks;

        public long Frames { get { return frames; } }

        public PerfStats() { lastCpu = self.TotalProcessorTime; lastWall = DateTime.UtcNow; }

        /// <summary>One screen update, with its draw time in Stopwatch ticks.</summary>
        public void AddFrame(long stopwatchTicks) { frames++; windowFrames++; frameTicks += stopwatchTicks; }

        /// <summary>Called once a second from the data timer. Samples CPU every 5 seconds (cheap).</summary>
        public void Tick()
        {
            if (++ticks % 5 != 0) return;
            try
            {
                self.Refresh();
                TimeSpan cpu = self.TotalProcessorTime; DateTime now = DateTime.UtcNow;
                double wall = (now - lastWall).TotalMilliseconds;
                if (wall > 0)
                {
                    // Same scale as Task Manager: percent of the whole machine.
                    cpuPct = (cpu - lastCpu).TotalMilliseconds / wall / Environment.ProcessorCount * 100.0;
                    if ((now - started).TotalSeconds > 20 && cpuPct > peakCpu) peakCpu = cpuPct;  // ignore start-up
                }
                lastCpu = cpu; lastWall = now;
                double span = (now - windowStart).TotalSeconds;
                if (span > 0) fps = windowFrames / span;
                windowFrames = 0; windowStart = now;
            }
            catch { }
        }

        public string Summary()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            double avgMs = frames > 0 ? frameTicks * 1000.0 / Stopwatch.Frequency / frames : 0;
            long mem = 0;
            try { self.Refresh(); mem = self.PrivateMemorySize64; } catch { }
            string cpu = cpuPct < 0 ? "measuring…" : cpuPct.ToString("0.0", c) + "% (peak " + peakCpu.ToString("0.0", c) + "%)";
            return "Performance — CPU " + cpu +
                   " · memory " + (mem / 1048576.0).ToString("0", c) + " MB" +
                   " · " + fps.ToString("0.0", c) + " screen updates/s" +
                   " · " + avgMs.ToString("0.00", c) + " ms per update";
        }
    }
}
