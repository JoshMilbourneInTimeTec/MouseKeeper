# .gitignore Updates

**Commit:** 3623d40
**Date:** 2025-11-26

## Changes Made

Updated `.gitignore` to include development and testing artifacts that should not be tracked in version control.

## New Entries Added

### Memory Profiling and Testing
```
*.dmprof              # dotMemory profiling files
*.nprof               # ANTS Memory Profiler files
*.etl                 # Event Tracing for Windows traces
*.etl.zip             # Compressed ETL traces
dmprof-*.zip          # dotMemory export archives
```

### Visual Studio Diagnostics
```
.diagnostics/         # VS diagnostic files directory
*.diagsession         # Visual Studio diagnostic sessions
```

### Test Results and Coverage
```
TestResults/          # Test result artifacts
*.trx                 # Test results XML
*.coverage            # Code coverage data
*.coveragexml         # Code coverage XML reports
```

### Local Development
```
local-settings.json   # Local configuration (should not be committed)
*.local.config        # Local config overrides
```

## Why These Entries Matter

### Memory Profiling Files
- Large binary files from dotMemory and ANTS profilers
- Not needed in version control
- Should be regenerated locally when profiling is needed
- Reduces repository size

### Diagnostic Sessions
- Visual Studio generates diagnostic files during profiling
- Can be regenerated when needed
- Should not be part of the repository

### Test Results
- Ephemeral files generated during test runs
- Repository history shouldn't track test execution results
- Test code should be tracked, not test results

### Local Configuration
- Developer-specific settings that vary by machine
- Prevents merge conflicts from local configurations
- Each developer should have their own local settings

## How This Supports Memory Testing

With these .gitignore entries:

1. **dotMemory profiling** results won't clutter the repository
2. **Visual Studio diagnostics** from memory testing won't be tracked
3. **Test coverage reports** can be generated locally without affecting version control
4. **Local configuration** won't cause merge conflicts

## Checking the Update

To verify the .gitignore was updated correctly:

```bash
# View the updated .gitignore
git show HEAD:.gitignore

# Check what files are currently ignored
git status
```

## Memory Testing Workflow

The memory testing documentation files are **intentionally NOT ignored** so they remain part of the repository:

- `MEMORY_LEAK_ASSESSMENT.md` - Technical analysis (commit when ready)
- `MEMORY_TESTING_QUICK_REFERENCE.md` - Testing guide (commit when ready)
- `MEMORY_TESTING_SUMMARY.txt` - Executive summary (commit when ready)
- `MemoryLeakTest.cs` - Testing code (commit when ready)
- `README_MEMORY_TESTING.txt` - Documentation index (commit when ready)

These are valuable documentation and should be committed to the repository once reviewed.

## Next Steps

1. Review memory testing documentation files
2. Decide if they should be committed to the repository
3. If committing: `git add MEMORY_*.* MemoryLeakTest.cs README_MEMORY_TESTING.txt`
4. Create a commit for the memory testing documentation

## Future Considerations

If your project adds:
- **NUnit/xUnit test projects** - Add `*.TestResults/`
- **BenchmarkDotNet** - Add `BenchmarkDotNet.Artifacts/`
- **Roslyn analyzers** - Add `.roslyn-analyzers/`
- **Performance profilers** - Add profiler-specific output directories

These can be added to .gitignore as needed.
