# MouseKeeper Memory Testing - Quick Reference Card

## 🚀 Quick Start (5 minutes)

### Using Windows Task Manager
```
1. Press Ctrl+Shift+Esc (Task Manager)
2. Find MouseKeeper.exe process
3. Note "Memory" or "Private Working Set" column → this is your baseline
4. Perform test below
5. Check if memory returns to baseline
```

### Test Sequence
```
Toggle "Keep Teams Active" on/off: 50 times
├─ Expected: Memory stable or +1 MB max
└─ Time: ~2 minutes

Open/close context menu: 50 times (left-click tray icon)
├─ Expected: Memory stable
└─ Time: ~2 minutes

Simulate lock/unlock: 10 times (Win+L then unlock)
├─ Expected: Memory stable
└─ Time: ~1 minute
```

### ✅ Pass Criteria
- Memory returns to baseline after each test
- No memory growth > 2 MB
- Application remains responsive

---

## 📊 Expected Memory Baseline

| Metric | Expected Range |
|--------|-----------------|
| Private Working Set | 25-35 MB |
| Virtual Memory | 100-150 MB |
| Handles | 200-300 |

---

## 🔍 Memory Leak Indicators (Red Flags)

| Indicator | Status |
|-----------|--------|
| Memory grows after each toggle | ❌ RED FLAG |
| Memory doesn't return to baseline | ❌ RED FLAG |
| Memory grows linearly over time | ❌ RED FLAG |
| Growth rate > 2 MB/hour when idle | ❌ RED FLAG |
| Process handles constantly increase | ❌ RED FLAG |

---

## 🟢 Healthy Indicators (Green Flags)

| Indicator | Status |
|-----------|--------|
| Memory stable after operations | ✅ GOOD |
| Memory returns to baseline | ✅ GOOD |
| No unbounded growth | ✅ GOOD |
| Consistent memory usage | ✅ GOOD |
| Handle count stable | ✅ GOOD |

---

## 🛠️ Advanced Testing Tools

### Visual Studio (Built-in)
```
Debug → Start Diagnostic Tools Without Debugging
├─ Select: Memory Usage
├─ Browse: MouseKeeper.exe (Release build)
└─ Monitor: Memory snapshots during usage
```

### JetBrains dotMemory (30-day trial)
```
1. Download: https://www.jetbrains.com/help/dotmemory/
2. Start MouseKeeper executable
3. dotMemory attaches automatically
4. Take snapshots before/after operations
5. Analyze retained objects
```

### Windows Performance Analyzer
```
# Requires Windows Performance Toolkit (free)
# Advanced: ETW-based memory profiling
```

---

## 📝 Test Checklist

### Pre-Test Setup
- [ ] Build in Release mode: `dotnet build MouseKeeper.sln -c Release`
- [ ] Close unnecessary applications
- [ ] Note baseline memory in Task Manager
- [ ] Disable antivirus real-time scanning (if possible)

### Test Execution
- [ ] Run quick test (5 min) with Task Manager
- [ ] Run standard test (30 min) with VS Diagnostics
- [ ] Run long-term test (2 hrs) if needed

### Test Verification
- [ ] Memory growth < 2 MB after quick test
- [ ] No unbounded growth in standard test
- [ ] Memory remains < 50 MB throughout
- [ ] Application responsive and stable

### Analysis
- [ ] All tests passed: ✅ **NO MEMORY LEAKS DETECTED**
- [ ] Any red flags found: ⚠️ **INVESTIGATE FURTHER**

---

## 🎯 Test Scenarios

### Scenario 1: Teams Active Toggle
```
Duration: 2 minutes
Action: Toggle "Keep Teams Active" 50 times rapidly
Expected: Memory stable (±1 MB)
Validates: Timer lifecycle, event handling
```

### Scenario 2: Menu Interactions
```
Duration: 2 minutes
Action: Open/close context menu 50 times
Expected: Memory stable
Validates: Close timer disposal, menu cleanup
```

### Scenario 3: Lock/Unlock Cycles
```
Duration: 5 minutes
Action: Lock (Win+L) and unlock Windows 10 times
Expected: Memory stable (±1 MB)
Validates: SessionSwitch event handling, timer pause/resume
```

### Scenario 4: Long-Running Idle
```
Duration: 30 minutes
Action: Let app run with "Keep Teams Active" enabled
Expected: Linear growth < 1 MB/hour
Validates: No unbounded accumulation of objects
```

### Scenario 5: Rapid Toggles Under Load
```
Duration: 5 minutes
Action: Toggle feature 100+ times while toggling menu
Expected: Memory stable or minimal growth
Validates: Concurrent cleanup operations
```

---

## 📈 Memory Profiling Output Example

### Expected Output (GOOD)
```
Time    Private WS    Virtual    Handles    Status
0s      28 MB         120 MB     250        ✅ Baseline
60s     28 MB         120 MB     250        ✅ Stable
120s    29 MB         120 MB     251        ✅ Slight growth expected
300s    29 MB         125 MB     250        ✅ Stable
```

### Red Flag Output (BAD)
```
Time    Private WS    Virtual    Handles    Status
0s      28 MB         120 MB     250        Baseline
60s     32 MB         130 MB     270        ⚠️ Growing
120s    36 MB         140 MB     290        ❌ Unbounded growth
300s    45 MB         160 MB     350        ❌ Critical leak likely
```

---

## 🔧 Common Memory Leak Causes

If you find a leak, check:

1. **Event Subscriptions**
   - All events unsubscribed in `Cleanup()`?
   - Static events (SystemEvents) properly handled?

2. **Resource Disposal**
   - All Timers disposed?
   - UI components (NotifyIcon, ContextMenu) disposed?
   - Icons properly disposed (file vs system)?

3. **Circular References**
   - Any objects holding references to parent?
   - Event handlers capturing `this`?

4. **Collections**
   - Any unbounded collections?
   - Collections cleared on exit?

---

## 💾 Memory Testing Configuration

### For CI/CD Pipeline
```bash
# Build and memory test
dotnet build MouseKeeper.sln -c Release
# Run automated memory profiler (if available)
dotnet test --filter "MemoryLeakTest"
```

### Automated Testing Script (PowerShell)
```powershell
# Monitor process memory every 10 seconds for 5 minutes
$process = Get-Process MouseKeeper
for ($i = 0; $i -lt 30; $i++) {
    $mb = [math]::Round($process.WorkingSet64 / 1MB, 2)
    Write-Host "$(Get-Date -Format HH:mm:ss) - Memory: $mb MB"
    Start-Sleep -Seconds 10
}
```

---

## 📞 Quick Troubleshooting

### Q: Memory keeps growing
A: Check Task Manager's "Private Working Set" column for actual growth. Sometimes "Memory" column is misleading.

### Q: Visual Studio shows high memory
A: VS Diagnostics can add overhead. Compare with Task Manager baseline.

### Q: Should I test Release vs Debug?
A: Always test Release build. Debug build has GC tracking overhead.

### Q: How long should I test?
A:
- Quick: 5 minutes (with Task Manager)
- Standard: 30 minutes (with profiler)
- Stress: 2+ hours (for confidence)

---

## 📚 Related Documentation

- [Full Assessment Report](MEMORY_LEAK_ASSESSMENT.md)
- [Testing Guide](MemoryLeakTest.cs)
- [Source Code](MouseKeeper/MouseKeeperTrayContext.cs)

---

**Last Updated:** 2025-11-26
**Assessment Status:** ✅ PASS - No memory leaks detected
