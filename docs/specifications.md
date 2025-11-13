# FFT Harmonics Analyzer - Technical Specifications

## 1. Project Overview

**Goal:** Build a C# 5.0 FFT-based harmonic analyzer that reads CSV signal data and identifies the top 4 frequency components with their power ratios.

**Constraints:**
- Language: C# 5.0 (.NET 4.5)
- No external dependencies (no NuGet packages)
- Self-contained FFT implementation
- Support for power-of-two sizes (512, 1024, 2048) and non-power-of-two (3000)

---

## 2. Architecture

### 2.1 Solution Structure

```
FftHarmonics.sln
├── FftCore (Class Library)
│   ├── Complex.cs         - Custom complex number struct
│   ├── Fft.cs             - FFT/IFFT implementation
│   ├── Windows.cs         - Windowing functions (Hann)
│   └── DspUtils.cs        - Utility functions
├── HarmonicsCli (Console Application)
│   ├── Program.cs         - Entry point & CLI parsing
│   ├── CsvReader.cs       - CSV parsing logic
│   └── PeakPicker.cs      - Spectral peak detection
└── FftTests (Test Project)
    ├── FftTests.cs        - Core FFT algorithm tests
    └── SpectralTests.cs   - Integration & spectral tests
```

### 2.2 Component Responsibilities

**FftCore:**
- Pure mathematical DSP operations
- No I/O or CLI dependencies
- Reusable library

**HarmonicsCli:**
- User interface (command-line)
- File I/O (CSV reading)
- Results formatting and display

**FftTests:**
- Unit tests for FFT correctness
- Integration tests for full pipeline
- Synthetic signal generation

---

## 3. Core FFT Implementation (FftCore)

### 3.1 Complex Number Struct

```csharp
public struct Complex
{
    public double Re;
    public double Im;

    // Operations: Add, Subtract, Multiply, Conjugate
    // Static: FromPolar(magnitude, phase)
    // Properties: Magnitude, MagnitudeSquared, Phase
}
```

**Requirements:**
- Immutable value semantics
- Efficient arithmetic operators
- No heap allocations

### 3.2 FFT Algorithm (Fft.cs)

**Implementation:** Iterative radix-2 Cooley-Tukey

**Public API:**
```csharp
public static class Fft
{
    public static void Transform(Complex[] x);     // In-place forward FFT
    public static void Inverse(Complex[] X);       // In-place inverse FFT
}
```

**Algorithm Steps:**

1. **Input validation:**
   - Check array length is power of 2
   - Throw ArgumentException if not

2. **Bit-reversal permutation:**
   - Reorder array elements for in-place computation
   - Use efficient bit-reversal algorithm

3. **Butterfly computation:**
   - Iterate through log₂(N) stages
   - Each stage processes pairs with stride = 2^stage
   - Apply twiddle factors: W(N, k) = e^(-i2πk/N)

4. **Twiddle factor optimization:**
   - Precompute per stage (not per butterfly)
   - Reuse Math.Sin/Cos results
   - Optional: cache by size if multiple transforms

**Normalization:**
- Forward: No scaling
- Inverse: Divide by N
- Ensures: IFFT(FFT(x)) = x

**Numerical Considerations:**
- Use double precision throughout
- Guard against divide-by-zero in IFFT
- Expected accuracy: < 1e-9 RMSE for round-trip

### 3.3 Windowing (Windows.cs)

```csharp
public static class Windows
{
    public static void Hann(double[] x);  // In-place application
}
```

**Hann window formula:**
```
w[n] = 0.5 * (1 - cos(2π * n / (N-1)))
x[n] = x[n] * w[n]
```

**Purpose:**
- Reduce spectral leakage for non-periodic signals
- Improve frequency resolution for off-bin tones

### 3.4 DSP Utilities (DspUtils.cs)

```csharp
public static class DspUtils
{
    // Round up to next power of 2
    public static int NextPow2(int n);

    // Zero-pad real array to specified length
    public static double[] ZeroPad(double[] x, int nfft);

    // Convert real array to complex (imag = 0)
    public static Complex[] ToComplex(double[] x);

    // Compute magnitude² for bins [0..kMax-1]
    public static double[] MagnitudeSquared(Complex[] X, int kMax);

    // Compute one-sided power spectrum (bins 1..N/2)
    public static double[] PowerSpectrum(Complex[] X);
}
```

---

## 4. CLI Application (HarmonicsCli)

### 4.1 Command-Line Interface

**Usage:**
```
HarmonicsCli.exe --csv <path> --fs <Hz> [options]
```

**Required Arguments:**
- `--csv <path>`: Path to CSV file
- `--fs <Hz>`: Sampling frequency (can be auto-detected from time column)

**Optional Arguments:**
- `--col <index>`: Column index for signal values (default: auto-detect)
- `--skip <n>`: Number of header rows to skip (default: 0)
- `--no-window`: Disable Hann windowing (default: enabled)

**Exit Codes:**
- 0: Success
- 1: Invalid arguments
- 2: File not found
- 3: CSV parsing error
- 4: Processing error

### 4.2 CSV Reader (CsvReader.cs)

**Supported Formats:**

1. **Single column (values only):**
   ```
   1.234
   5.678
   -2.345
   ```
   Requires `--fs` parameter

2. **Two columns (time, value):**
   ```
   0.000,1.234
   0.001,5.678
   0.002,-2.345
   ```
   Auto-detects fs from uniform Δt

3. **With header:**
   ```
   Time,Signal
   0.000,1.234
   ```
   Use `--skip 1`

**Validation:**
- Check for NaN/Inf values → fail with line number
- Validate uniform sampling (for time column) → tolerance ≤ 0.1% jitter
- Warn if sample count < 16
- Warn if derived fs is non-integer

**Output:**
```csharp
public class SignalData
{
    public double[] Samples;
    public double SamplingRate;
    public int OriginalLength;
}
```

### 4.3 Peak Picker (PeakPicker.cs)

```csharp
public class SpectralPeak
{
    public double FrequencyHz;
    public double PowerPercent;
}

public static class PeakPicker
{
    public static SpectralPeak[] FindTopHarmonics(
        double[] powerSpectrum,
        double fs,
        int nfft,
        int count = 4);
}
```

**Algorithm:**

1. **Exclude DC (bin 0)** from analysis

2. **Local maxima detection:**
   - Peak at k if: P[k] > P[k-1] AND P[k] > P[k+1]
   - Handle edge cases (k=1, k=N/2)

3. **Rank by power:**
   - Sort peaks descending by power
   - Take top N peaks

4. **Minimum spacing enforcement:**
   - After selecting peak, exclude neighbors within ±2 bins
   - Prevents selecting same lobe multiple times

5. **Quadratic interpolation (optional):**
   - Refine peak location using parabolic fit
   - Uses 3 points: (k-1, P[k-1]), (k, P[k]), (k+1, P[k+1])
   - Delta = 0.5 * (P[k-1] - P[k+1]) / (P[k-1] - 2*P[k] + P[k+1])
   - Refined frequency: (k + delta) * fs / nfft

6. **Power percentage:**
   - Compute Psum = Σ P[k] for k ∈ [1..N/2]
   - Percentage[i] = 100 * P[i] / Psum

7. **Sort by frequency:**
   - Final output sorted ascending by frequency
   - Matches "гармоника 1/2/3/4" convention

### 4.4 Output Formatting

**Standard output:**
```
гармоника 1: 71.3 Гц — 70%
гармоника 2: 142.6 Гц — 24%
гармоника 3: 285.2 Гц — 4%
гармоника 4: 851.5 Гц — 1%
```

**Format rules:**
- Frequencies: 1 decimal place
- Percentages: whole numbers (or 1 decimal if needed for clarity)
- Sort by frequency (ascending)
- Labels: гармоника 1, 2, 3, 4

**Edge case messages:**

- All zeros: `"Сигнал не содержит значимого спектрального содержания"`
- Short signal: `"Предупреждение: сигнал слишком короткий (N < 16), низкое разрешение"`
- DC dominant: `"Предупреждение: постоянная составляющая = XX% (исключена из рейтинга)"`
- Non-uniform sampling: `"Ошибка: неравномерная дискретизация обнаружена в строке X"`

---

## 5. Test Specifications (FftTests)

### 5.1 FFT Correctness Tests

**Test: Impulse Response**
```
Input:  x = [1, 0, 0, ..., 0]
Expected: |X[k]| = 1 for all k
Tolerance: < 1e-9
```

**Test: Integer Bin Sinusoid**
```
Input:  x[n] = sin(2π * 64 * n / 1024), N=1024, no window
Expected: Peak at bin 64, |X[64]| >> |X[other]|
Tolerance: Peak is > 99% of total power
```

**Test: Round-trip Accuracy**
```
Input:  Random array, N ∈ {512, 1024, 2048}
Expected: IFFT(FFT(x)) ≈ x
Tolerance: RMSE < 1e-9
```

**Test: Conjugate Symmetry**
```
Input:  Real signal
Expected: X[k] = conj(X[N-k]) for k ∈ [1..N/2-1]
Tolerance: < 1e-9
```

**Test: Parseval's Theorem**
```
Input:  Any signal
Expected: Σ|x[n]|² ≈ (1/N) * Σ|X[k]|²
Tolerance: < 0.1% relative error
```

### 5.2 Windowing Tests

**Test: Leakage Reduction**
```
Input:  Off-bin sinusoid (f = 64.5 * fs/N)
Compare: Windowed vs non-windowed
Expected: Windowed has lower side-lobe levels
Measure: Peak side-lobe ratio improves by > 20 dB
```

### 5.3 Size Handling Tests

**Test: Power-of-Two Sizes**
```
Sizes: 512, 1024, 2048
Expected: Process without padding
```

**Test: Non-Power-of-Two (3000)**
```
Input size: 3000
Expected: Zero-pad to 4096
Verify: Correct frequency axis (fs/4096)
```

### 5.4 Peak Picking Tests

**Test: Known Harmonic Series**
```
Input:  Sum of sines at [71.3, 142.6, 285.2, 851.5] Hz
        Amplitudes: [1.0, 0.49, 0.20, 0.10]
        fs = 1000 Hz, N = 2048
Expected: Detected frequencies within ±0.5 Hz
          Power ratios within ±2% of expected
```

**Test: Minimum Spacing**
```
Input:  Single tone with strong leakage
Expected: Top 4 peaks span different frequency regions
          No two peaks within ±2 bins
```

### 5.5 CSV Reader Tests

**Test: Single Column**
```
Format: One value per line
Expected: Correct array, requires --fs
```

**Test: Time-Value Pairs**
```
Format: time,value per line
Expected: Auto-detect fs, validate uniformity
```

**Test: Invalid Data**
```
Input:  NaN, Inf, non-numeric
Expected: Clear error with line number
```

### 5.6 Integration Tests

**Test: End-to-End Pipeline**
```
1. Generate synthetic CSV (4 harmonics)
2. Run CLI on it
3. Parse output
4. Validate frequencies and percentages
```

---

## 6. Performance Requirements

**Time Complexity:** O(N log N)

**Memory:**
- In-place FFT: O(1) additional beyond input
- Total working set: O(N) for arrays

**Speed Target:**
- N=4096: < 10 ms on typical desktop
- N=1024: < 2 ms

**Optimization Techniques:**
- Precompute twiddle factors per stage
- Avoid repeated Math.Sin/Cos calls
- Use bit-shift for power-of-2 operations
- No LINQ (for C# 5.0 compatibility and performance)

---

## 7. Error Handling

**Validation Errors:**
- Invalid command-line arguments → print usage and exit(1)
- File not found → clear message and exit(2)
- CSV parsing errors → show line number and exit(3)

**Processing Errors:**
- All-zero signal → print message, exit(0)
- Non-uniform sampling → reject with error
- NaN/Inf in calculations → fail gracefully

**Warnings (non-fatal):**
- Signal too short (N < 16)
- DC component > 20% of total power
- Inferred fs is non-integer from time column

---

## 8. Edge Cases

| Case | Handling |
|------|----------|
| N < 4 | Error: "Signal too short for FFT" |
| All zeros | Message: "No spectral content" |
| DC-only | Warn and report 0 harmonics |
| Fewer than 4 peaks | Report available peaks (1-3) |
| Non-uniform Δt | Error with tolerance check (0.1%) |
| Missing --fs for value-only CSV | Error: "Sampling rate required" |
| Zero-padding (3000→4096) | Transparent, correct frequency axis |

---

## 9. Acceptance Criteria

**Core FFT:**
- ✓ Passes all correctness tests (impulse, round-trip, symmetry, Parseval)
- ✓ Supports sizes: 512, 1024, 2048, 3000 (via padding)
- ✓ ~200-300 LOC for FFT core (excluding utilities)

**CLI:**
- ✓ Reads single-column and time-value CSV formats
- ✓ Outputs exactly 4 peaks in specified Russian format
- ✓ Handles --fs, --col, --skip, --no-window flags correctly

**Tests:**
- ✓ All unit tests pass
- ✓ Integration test with synthetic data validates end-to-end
- ✓ Edge cases handled gracefully

**Quality:**
- ✓ No external dependencies
- ✓ Clean, readable code
- ✓ Comprehensive error messages
- ✓ Documentation for public APIs

---

## 10. Future Extensions (Out of Scope)

- Bluestein's algorithm for arbitrary N (currently: zero-padding)
- Other windows (Blackman, Kaiser)
- Multi-column CSV processing (batch mode)
- Spectral plot export
- Harmonic distortion metrics (THD, SINAD)
- Real-time processing / streaming
