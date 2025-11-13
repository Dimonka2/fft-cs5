# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

FFT Harmonics Analyzer - A C# 5.0 (.NET Framework 4.5) implementation of FFT-based harmonic analysis for signal processing with **zero external dependencies**.

**Key Constraint:** This project targets C# 5.0 and .NET Framework 4.5, which means:
- No LINQ expressions
- No `System.Numerics.Complex` (we roll our own `Complex` struct)
- No async/await
- No modern C# language features (e.g., expression-bodied members, string interpolation, pattern matching)

## Build & Test Commands

### Building the Solution

```bash
# Build entire solution (Debug)
msbuild FftHarmonics.sln /p:Configuration=Debug

# Build entire solution (Release)
msbuild FftHarmonics.sln /p:Configuration=Release

# Build specific project
msbuild FftCore\FftCore.csproj /p:Configuration=Debug
```

### Running Tests

The project uses a **custom test harness** (no MSTest or NUnit dependencies):

```bash
# Run all tests
FftTests\bin\Debug\FftTests.exe

# Or from the build directory
cd FftTests\bin\Debug
FftTests.exe
```

Test output shows `[PASS]` or `[FAIL]` for each test with a summary at the end.

### Running the CLI Application

```bash
# Basic usage
HarmonicsCli\bin\Debug\HarmonicsCli.exe --csv signal.csv --fs 1000

# With options
HarmonicsCli.exe --csv signal.csv --fs 48000 --col 1 --skip 1 --no-window
```

Expected output format (Russian text):
```
гармоника 1: 71.3 Гц — 70%
гармоника 2: 142.6 Гц — 24%
гармоника 3: 285.2 Гц — 4%
гармоника 4: 851.5 Гц — 1%
```

## Architecture Overview

### Three-Layer Structure

1. **FftCore** (class library) - Core algorithms, no I/O
   - `Complex.cs`: Complex number struct with arithmetic operators
   - `DspUtils.cs`: DSP utilities (zero-padding, power spectrum, frequency axis)
   - `Fft.cs`: In-place radix-2 Cooley-Tukey FFT/IFFT (TODO: Phase 3)
   - `Windows.cs`: Windowing functions (Hann) (TODO: Phase 4)

2. **HarmonicsCli** (console app) - User interface and I/O
   - `Program.cs`: Entry point, argument parsing, main pipeline
   - `CsvReader.cs`: CSV parsing with format auto-detection (TODO: Phase 6)
   - `PeakPicker.cs`: Spectral peak detection with interpolation (TODO: Phase 5)

3. **FftTests** (console app) - Custom test harness
   - `TestRunner.cs`: Lightweight test framework (Assert, AssertEqual, RunTest)
   - `Program.cs`: Test execution entry point
   - `ComplexTests.cs`: Tests for Complex struct (COMPLETE)
   - `DspUtilsTests.cs`: Tests for DSP utilities (COMPLETE)
   - `FftTests.cs`: FFT correctness tests (TODO: Phase 3)
   - `SpectralTests.cs`: End-to-end integration tests (TODO: Phase 8)

### Key Algorithmic Decisions

**FFT Implementation:**
- **Algorithm:** In-place, iterative radix-2 Cooley-Tukey (bit-reversal + butterfly stages)
- **Twiddle factors:** Precomputed per stage to avoid repeated `Math.Sin/Cos` calls
- **IFFT:** Reuses `Transform()` via conjugation: `IFFT(X) = conj(FFT(conj(X))) / N`
- **Target:** ~150-200 LOC for core FFT

**Non-Power-of-Two Handling:**
- Zero-pad to next power of 2 (e.g., 3000 → 4096)
- Track both `Nraw` (original length) and `Nfft` (padded length)
- Frequency resolution becomes `fs/Nfft`

**Peak Detection Strategy:**
1. Build one-sided power spectrum (bins 1 to Nfft/2, **exclude DC bin 0**)
2. Find local maxima: `P[k] > P[k-1] && P[k] > P[k+1]`
3. Rank by power descending, enforce minimum bin spacing (≥2-3 bins)
4. Apply quadratic interpolation for frequency refinement
5. Calculate percentages: `100 * P[k] / Σ(P[1..Nfft/2])`
6. Sort final results by frequency ascending (not power)

**Windowing:**
- Hann window by default: `w[n] = 0.5 * (1 - cos(2π·n/(N-1)))`
- Applied in-place to reduce spectral leakage
- Can be disabled via `--no-window` flag for synthetic tests

**Numerical Precision:**
- All calculations use `double` precision
- Test tolerance: ~1e-9 for round-trip errors
- Guard against divide-by-zero in normalization

## Implementation Status & Roadmap

**Current Status:** Phase 2 complete (20/96 tasks, 21% complete)

**Completed Phases:**
- ✅ Phase 1: Project setup, solution structure, custom TestRunner
- ✅ Phase 2: Complex struct (24 tests passing), DspUtils (24 tests passing)

**Next Phase (Critical Path):**
- 🔄 Phase 3: Core FFT implementation (in-place radix-2)
  - Required tests: impulse, integer-bin sine, round-trip, conjugate symmetry, Parseval
  - Must support sizes: 512, 1024, 2048, 4096

**Remaining Phases:**
- Phase 4: Windowing (Hann window)
- Phase 5: Peak detection with interpolation
- Phase 6: CSV reader with auto-format detection
- Phase 7: CLI application with argument parsing
- Phase 8: Integration & end-to-end tests
- Phase 9: Documentation & polish

See `docs/roadmap.md` for detailed task breakdown and progress tracking.

## CSV Format Support

The CLI must support two CSV formats:

**1. Values only (single column):**
```
1.234
5.678
-2.345
```
Requires `--fs` parameter.

**2. Time-value pairs (two columns):**
```
0.000,1.234
0.001,5.678
0.002,-2.345
```
Auto-detects sampling rate from uniform Δt. Validates uniformity within ±0.1% tolerance.

**3. With headers:**
Use `--skip 1` to skip header rows.

## Testing Philosophy

**Test-Driven Approach:**
- Write tests before implementation where possible
- All core algorithms must have unit tests
- Numerical tolerance: ~1e-9 for FFT round-trip errors
- Integration tests use synthetic signals with known spectra

**Custom TestRunner Usage:**
```csharp
var runner = new TestRunner();
runner.RunTest("Test Name", () => {
    runner.Assert(condition, "message");
    runner.AssertEqual(expected, actual, tolerance, "message");
});
runner.PrintSummary();
return runner.GetExitCode();
```

**Critical Test Cases (Phase 3):**
1. **Impulse:** δ[0]=1, rest 0 → |X[k]|=1 for all k
2. **Integer-bin sine:** sin(2π·64·n/1024) → peak at bin 64
3. **Round-trip:** IFFT(FFT(x)) ≈ x, RMSE < 1e-9
4. **Conjugate symmetry:** Real input → X[k] = conj(X[N-k])
5. **Parseval:** Σ|x|² ≈ (1/N)·Σ|X|²

## Edge Cases to Handle

1. **All-zero signal:** Print "no significant spectral content"
2. **NaN/Inf in CSV:** Fail with friendly message and line number
3. **Non-uniform sampling:** Reject unless jitter ≤ epsilon
4. **Short inputs (N<16):** Warn about coarse resolution
5. **DC dominance (>20%):** Print DC percentage separately
6. **Fewer than 4 peaks:** Handle gracefully, report what's found
7. **Non-power-of-2 sizes:** Zero-pad automatically

## Performance Targets

- **N=1024:** < 2 ms
- **N=4096:** < 10 ms
- **Complexity:** O(N log N)
- **Memory:** O(N) working set, in-place where possible

Optimization strategies:
- Precompute twiddle factors per stage
- In-place butterfly operations (no temporary arrays)
- Avoid allocations in inner loops
- Cache twiddle tables by size (optional)

## Code Style Notes

**C# 5.0 Constraints:**
- Use `string.Format()` instead of string interpolation
- Use property getters like `get { return value; }` (no expression bodies)
- No LINQ - use explicit loops
- Avoid `var` for clarity in public APIs

**Naming Conventions:**
- Types: PascalCase (`Complex`, `DspUtils`)
- Public members: PascalCase (`Transform`, `Magnitude`)
- Parameters/locals: camelCase (`nfft`, `sampleRate`)
- Constants: ALL_CAPS or PascalCase with const keyword

**Documentation:**
- Use XML documentation comments (`/// <summary>`) for public APIs
- Add inline comments for complex algorithms (bit-reversal, butterfly)
- Keep comments focused on "why", not "what"

## Common Development Workflow

1. **Adding new functionality:**
   - Check `docs/roadmap.md` for current phase
   - Write tests first (TDD approach)
   - Implement in FftCore (algorithms) or HarmonicsCli (I/O)
   - Run tests: `FftTests.exe`
   - Update roadmap.md progress

2. **Debugging FFT issues:**
   - Start with impulse test (simplest)
   - Verify bit-reversal permutation separately
   - Check twiddle factor computation
   - Validate butterfly operations on small N (8, 16)
   - Use known test vectors from FFTW or NumPy

3. **Adding new tests:**
   - Add test method to appropriate `*Tests.cs` file
   - Register in `Program.cs` Main() using `runner.RunTest()`
   - Follow existing naming: `Test_ComponentName_Scenario()`

## References

- **Detailed specifications:** `docs/plan.md` (algorithm choices, acceptance criteria)
- **Implementation roadmap:** `docs/roadmap.md` (phase breakdown, progress tracking)
- **User documentation:** `README.md` (build instructions, usage)

## Git & Version Control

- Build outputs (bin/, obj/) are **tracked** in this repository
- .gitignore only excludes: .vs/, *.suo, *.user, TestResults/, .vscode/
- Commit after each phase milestone
- Run all tests before committing
