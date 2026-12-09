using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LiveSPICE.SolverHost
{
    /// <summary>
    /// Solves circuits for another process, see Circuit.SolverProcess. Requests are read from stdin and responses are
    /// written to stdout. Exits when stdin is closed.
    /// </summary>
    public static class Program
    {
        public static int Main()
        {
            var input = Console.OpenStandardInput();
            var output = Console.OpenStandardOutput();
            // stdout carries the responses, anything else written to the console goes to stderr.
            Console.SetOut(Console.Error);
            Circuit.SolverProcess.RunHost(input, output, SetBackground);
            // Don't wait for solves still running for a process that is gone.
            Environment.Exit(0);
            return 0;
        }

        // Solving uses several cores. When the process that started this is running a simulation, solve with low
        // priority, so the solver doesn't take time from its audio thread.
        //
        // On macOS this used to be "background" priority (PRIO_DARWIN_BG), but that also confines the process to the
        // efficiency cores and throttles it: updating the Mesa Mark IIC++ after a knob change took 12.4 s instead of
        // 2.4 s. A lower nice value keeps the solver below the host's normal threads, and the audio thread (which runs
        // with real-time priority) above it, without restricting it to the slow cores. An unprivileged process can't
        // raise its priority again, so once lowered it stays lowered; that only matters for solving a new circuit,
        // while nothing is playing, when there is nothing to compete with.
        private static void SetBackground(bool Background)
        {
            try
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                    setpriority(PRIO_PROCESS, 0, Background ? BackgroundNice : 0);
                else
                    Process.GetCurrentProcess().PriorityClass = Background ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Normal;
            }
            catch (Exception) { }
        }

        private const int PRIO_PROCESS = 0;
        private const int BackgroundNice = 10;
        [DllImport("libc")]
        private static extern int setpriority(int which, int who, int prio);
    }
}
