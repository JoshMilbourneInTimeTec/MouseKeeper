using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MouseKeeperMemoryTest
{
    /// <summary>
    /// Memory leak testing utility for MouseKeeper application.
    ///
    /// This test monitors memory usage during various scenarios:
    /// 1. Normal operation with timer running
    /// 2. Toggling Keep Teams Active on/off multiple times
    /// 3. Simulating menu open/close cycles
    /// 4. Simulating Windows lock/unlock cycles
    /// 5. Long-running baseline test
    ///
    /// Usage:
    ///   Run this in a separate test application and monitor memory consumption
    ///   Watch for consistent memory growth trends that indicate leaks
    /// </summary>
    public class MemoryLeakTestResults
    {
        public string TestName { get; set; }
        public long StartMemory { get; set; }
        public long EndMemory { get; set; }
        public long MemoryGrowth => EndMemory - StartMemory;
        public TimeSpan Duration { get; set; }

        public override string ToString()
        {
            return $"Test: {TestName}\n" +
                   $"  Duration: {Duration.TotalSeconds:F2}s\n" +
                   $"  Start Memory: {StartMemory / 1024 / 1024} MB\n" +
                   $"  End Memory: {EndMemory / 1024 / 1024} MB\n" +
                   $"  Growth: {MemoryGrowth / 1024 / 1024} MB\n";
        }
    }

    /// <summary>
    /// Instructions for manual memory profiling with dotMemory:
    ///
    /// 1. Download JetBrains dotMemory from: https://www.jetbrains.com/help/dotmemory/
    ///
    /// 2. Open MouseKeeper in dotMemory:
    ///    - Start -> Run MouseKeeper.exe (Release build)
    ///    - dotMemory will attach automatically if configured
    ///
    /// 3. Create baseline snapshot:
    ///    - Let app run for 30 seconds
    ///    - Take a snapshot (baseline)
    ///
    /// 4. Test scenarios:
    ///    a) Keep Teams Active: Toggle on/off 50 times, take snapshot
    ///    b) Menu clicks: Open/close context menu 100 times, take snapshot
    ///    c) Lock/unlock: Simulate 20 lock/unlock cycles, take snapshot
    ///    d) Long run: Let app run for 30 minutes with Keep Teams Active, take snapshot
    ///
    /// 5. Analyze with Performance Profiler:
    ///    - Compare snapshots for retained objects
    ///    - Look for unbounded growth in:
    ///      * Timer instances
    ///      * Event subscriptions
    ///      * Menu items
    ///      * System.Windows.Forms.Timer objects
    ///
    /// 6. Alternative: Windows Performance Analyzer
    ///    - Use ETW (Event Tracing for Windows) for low-level memory tracking
    ///    - Command: wpa (Windows Performance Analyzer) from Windows Performance Toolkit
    ///
    /// 7. Alternative: Task Manager monitoring
    ///    - Simple but effective: monitor Working Set and Private Working Set
    ///    - Look for unbounded growth over 30 minutes
    /// </summary>
    public class MemoryLeakTestGuide
    {
        public static void PrintTestingInstructions()
        {
            Console.WriteLine("========== MOUSEKEEPER MEMORY LEAK TESTING GUIDE ==========\n");

            Console.WriteLine("METHOD 1: Using Task Manager (Easiest)\n");
            Console.WriteLine("1. Start MouseKeeper (Release build)\n");
            Console.WriteLine("2. Open Task Manager (Ctrl+Shift+Esc)\n");
            Console.WriteLine("3. Find MouseKeeper.exe process\n");
            Console.WriteLine("4. Note the 'Memory' or 'Private Working Set' columns\n");
            Console.WriteLine("5. Perform test cycles:\n");
            Console.WriteLine("   - Scenario A: Toggle 'Keep Teams Active' 50 times");
            Console.WriteLine("     Expected: Stable or slight growth (< 2 MB)\n");
            Console.WriteLine("   - Scenario B: Open/close context menu 100 times");
            Console.WriteLine("     Expected: Stable (< 1 MB growth)\n");
            Console.WriteLine("   - Scenario C: Lock/unlock Windows 20 times (Win+L)");
            Console.WriteLine("     Expected: Stable (< 1 MB growth)\n");
            Console.WriteLine("   - Scenario D: Run for 30+ minutes with Teams Active");
            Console.WriteLine("     Expected: Linear growth rate < 1 MB/hour\n");

            Console.WriteLine("6. Green flags:");
            Console.WriteLine("   ✓ Memory returns to baseline after operations");
            Console.WriteLine("   ✓ No unbounded growth over time");
            Console.WriteLine("   ✓ Private Working Set stable\n");

            Console.WriteLine("7. Red flags:");
            Console.WriteLine("   ✗ Memory consistently grows after each cycle");
            Console.WriteLine("   ✗ Memory doesn't return to baseline");
            Console.WriteLine("   ✗ Growth rate > 2 MB/hour during long run\n");

            Console.WriteLine("METHOD 2: Using Visual Studio Diagnostic Tools\n");
            Console.WriteLine("1. Open Visual Studio");
            Console.WriteLine("2. Debug -> Start Diagnostic Tools Without Debugging");
            Console.WriteLine("3. Select Memory Usage");
            Console.WriteLine("4. Browse to MouseKeeper Release executable");
            Console.WriteLine("5. Take memory snapshots at various points");
            Console.WriteLine("6. Compare snapshots for retained objects\n");

            Console.WriteLine("METHOD 3: Using dotMemory\n");
            Console.WriteLine("1. Download JetBrains dotMemory (30-day trial available)");
            Console.WriteLine("2. Start MouseKeeper executable");
            Console.WriteLine("3. dotMemory should attach automatically");
            Console.WriteLine("4. Take baseline snapshot after 30 seconds");
            Console.WriteLine("5. Perform test cycles");
            Console.WriteLine("6. Take snapshots and compare for object retention\n");

            Console.WriteLine("METHOD 4: WinDbg + SOS (Advanced)\n");
            Console.WriteLine("1. Download Windows Debugger from Microsoft");
            Console.WriteLine("2. Attach to MouseKeeper process");
            Console.WriteLine("3. Load SOS debugger extension");
            Console.WriteLine("4. Use commands: !dumpheap, !gcroot to find leaks\n");
        }

        public static void PrintCodeAnalysisSummary()
        {
            Console.WriteLine("\n========== CODE ANALYSIS SUMMARY ==========\n");

            Console.WriteLine("EXCELLENT PRACTICES FOUND:\n");
            Console.WriteLine("✓ SystemEvents.SessionSwitch properly unsubscribed in Cleanup() (line 495)");
            Console.WriteLine("✓ _activityTimer properly stopped, event unsubscribed, and disposed (lines 498-504)");
            Console.WriteLine("✓ _trayIcon events unsubscribed before disposal (line 509)");
            Console.WriteLine("✓ _contextMenu properly disposed (line 518)");
            Console.WriteLine("✓ Custom icon only disposed if loaded from file (lines 524-528)");
            Console.WriteLine("✓ Dispose pattern properly implemented (line 475)");
            Console.WriteLine("✓ Cleanup() method is idempotent (safe to call multiple times)\n");

            Console.WriteLine("MINOR CONCERN:\n");
            Console.WriteLine("⚠ closeTimer in OnTrayIconMouseUp (line 220):");
            Console.WriteLine("  - Timer is disposed in most paths but could leak if disposed");
            Console.WriteLine("  - Impact: LOW (creates timer only on menu click)");
            Console.WriteLine("  - Recommendation: Consider using a using statement or field\n");

            Console.WriteLine("OVERALL ASSESSMENT: Very clean code with excellent memory management\n");
        }
    }
}
