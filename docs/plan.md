# 1) scope & constraints

* **Language/runtime:** C# 5.0 (target .NET 4.5).
* **No external libs:** roll our own FFT + minimal CSV reader.
* **Input sizes:** 512, 1024, 2048, **and 3000** samples.
* **Deliverables:**

  1. `Fft` (iterative radix-2 Cooley–Tukey) + `Ifft`.
  2. Windowing (Hann).
  3. CLI app: reads CSV; prints top 4 harmonics with power ratios.
  4. Unit tests (use built-in MSTest, or a tiny ad-hoc test harness if you prefer pure-no-framework).

# 2) project layout

```
/FftHarmonics.sln
  /FftCore
    Fft.cs
    Windows.cs
    DspUtils.cs
  /HarmonicsCli
    Program.cs
    CsvReader.cs
    PeakPicker.cs
  /FftTests
    FftTests.cs
    SpectralTests.cs
```

# 3) algorithm choices

* **FFT:** in-place, iterative radix-2 Cooley–Tukey (bit-reversal + butterfly).

  * `Complex` struct (double re, im) to avoid System.Numerics dependency on older frameworks.
  * Precompute twiddle factors per stage.
* **Non-power-of-two handling:**

  * **Zero-pad to next power of two** (e.g., 3000 → 4096). Track original `Nraw` and `Nfft`.
  * (Optional later: Bluestein’s algorithm if you want exact arbitrary-N, but padding is fine for now.)
* **Window:** Hann by default (reduces leakage, simple to implement).
* **Spectrum:** real-signal optimization optional; simplest path: run complex FFT on real input (imag=0).
* **Power & normalization:**

  * Magnitude² per bin: `P[k] = re² + im²`.
  * **Exclude DC** from “harmonics” ranking unless it’s explicitly requested.
  * Normalize each bin’s power by **sum of powers over analysis range** to get percentages.
* **Frequency axis:** `f[k] = k * fs / Nfft`, for `k ∈ [0 .. Nfft/2]`.
* **Peak picking:**

  * Find top 4 local maxima in the **one-sided** spectrum (skip bin 0).
  * **Optional** parabolic peak interpolation around the max (k-1, k, k+1) to refine frequency and magnitude.
* **Numerical details:** doubles everywhere; guard against divide-by-zero; tolerance for tests ~1e-9 where relevant.

# 4) CLI behavior (HarmonicsCli)

**Usage examples**

```
HarmonicsCli.exe --csv path\signal.csv --fs 1000
HarmonicsCli.exe --csv path\signal.csv --fs 48000 --col 1 --skip 1 --no-window
```

**Options**

* `--csv <path>`: CSV with one column of samples **or** two columns `<time,value>`.
* `--fs <Hz>`: sampling rate (required unless time column provided).
* `--col <index>`: which column to read as value (default 0 if single-column; 1 if time+value).
* `--skip <n>`: header rows to skip (default 0).
* `--no-window`: disable windowing (for synthetic tests).
  **Output (example)**

```
гармоника 1: 71.3 Гц — 70%
гармоника 2: 142.6 Гц — 24%
гармоника 3: 285.2 Гц — 4%
гармоника 4: 851.5 Гц — 1%
```

# 5) FFT core (~200–300 LOC target)

* `struct Complex { double Re, Im; ... }`
* `static class Fft`

  * `public static void Transform(Complex[] x)`  // in-place
  * `public static void Inverse(Complex[] X)`    // reuse Transform with conjugation
  * helpers: `BitReversePermute`, `ButterflyStages`
* `static class Windows`

  * `public static void Hann(double[] x)`
* `static class DspUtils`

  * `NextPow2(int n)`
  * `ZeroPad(double[] x, int nfft)`
  * `ToComplex(double[] x)`
  * `MagnitudeSquared(Complex[] X, int kMax)`  // returns double[]

# 6) handling input sizes

* **512/1024/2048:** process directly with radix-2.
* **3000:** compute `nfft = NextPow2(3000) = 4096`, zero-pad, compute spectrum; frequency resolution becomes `fs/4096`. Report refined peak frequencies (with interpolation) and percentages based on analyzed band.

# 7) finding the “first 4 harmonics”

* We’re not guaranteed a single fundamental in arbitrary data. Strategy:

  1. Build one-sided power spectrum (k=1..Nfft/2).
  2. Suppress narrow “shoulders”: compare to neighbors (simple local-max test).
  3. Rank by power (descending) and take top 4 distinct peaks, enforcing **min bin spacing** (e.g., ≥ 2–3 bins) to avoid picking the same lobe.
  4. For each, compute frequency (with optional quadratic interpolation) and **percentage = 100 * Pk / ΣP(all bins, k=1..Nfft/2)**.
  5. Sort by frequency in ascending order for the output list (so it reads like “гармоника 1/2/3/4”).

# 8) unit tests (no third-party libs)

If you can use MSTest (ships with VS), great. Otherwise, a tiny console test harness is fine. Suggested test set:

**FFT correctness**

* **Impulse test:** x[0]=1, rest 0 → |X[k]| == 1 for all k.
* **Delta bin sinusoid:** x[n] = sin(2π * 64 * n / N) with N=1024, fs arbitrary → single peak at bin 64 (after window OFF), energy in that bin dominates.
* **Round-trip:** IFFT(FFT(x)) ≈ x (RMSE < 1e-9) on random vector.
* **Conjugate symmetry:** For real input, X[k] == conj(X[N-k]) within tol.
* **Parseval (approx):** Σ|x|² ≈ (1/N) Σ|X|² (depending on normalization chosen).

**Window & leakage**

* **Off-bin sinusoid:** frequency at 64.5 bins shows leakage; with Hann window, side lobes drop notably; ensure peak index ≈ 64–65 and total energy conserved within tolerance.

**Sizes**

* N ∈ {512, 1024, 2048, 3000} (the latter zero-pads to 4096). Ensure code paths behave and frequencies / peak counts are correct.

**Harmonic picker**

* Synthetic sum of sines at known freqs and amplitudes → top 4 match expected order and % within tolerance.

# 9) CSV formats supported

* **Values only:** one column of numeric samples. Requires `--fs`.
* **Time,value:** two columns; `--fs` optional (derive `fs` from uniform Δt; validate uniformity within epsilon).
* Allow optional header line (skip via `--skip 1`).

# 10) output computation details

* Use **one-sided** spectrum up to `Nfft/2`.
* Power sum `Psum` excludes DC (bin 0).
* Percentages: `pct = 100 * Pk / Psum`, round to one decimal (or nearest whole) per your sample text.
* Frequencies in Hz with one decimal (e.g., `71.3 Гц`).
* If `fs` derived from time column is noisy, print a warning and the inferred `fs`.

# 11) edge cases & safeguards

* **All zeros / near-zero:** print “no significant spectral content”.
* **NaN/Inf in CSV:** filter or fail with a friendly message and line index.
* **Non-uniform sampling (time,value):** reject with a clear error unless jitter ≤ small epsilon.
* **Short inputs (<16):** warn that resolution is too coarse.
* **DC dominance:** still exclude from ranking, but consider printing DC % separately if >20%.

# 12) performance & accuracy

* Time complexity: O(N log N).
* Avoid per-stage `Math.Sin/Cos` by precomputing twiddles each stage.
* Use doubles; no unsafe code; in-place arrays to minimize allocations.
* Optional: cache twiddle tables by size if multiple runs happen in one process.

# 13) acceptance criteria

* Core FFT + IFFT pass tests above.
* CLI reads CSV and prints 4 peaks exactly in the requested style.
* Works for 512/1024/2048 directly and for 3000 via zero-padding with sensible results.
* Total FFT core around 200–300 LOC (excluding CLI/testing/CSV).

# 14) suggested source data for testing

**Synthetic (deterministic)**

1. **Single tone:** fs=1000 Hz, N=1024, f=71.3 Hz, amplitude 1.0.
2. **Harmonic series:** fs=1000 Hz, N=2048; f₁=71.3 Hz with amplitudes {1.0, 0.6, 0.24, 0.1} at 1×,2×,4×,12× to mimic your example proportions.
3. **Off-bin tones:** fs=1000 Hz, N=1024; f=142.6 Hz (not integer bin) to exercise interpolation & leakage.
4. **Noisy mix:** sum of three sines + white noise (σ=0.1) to test robustness.
5. **DC offset:** add +0.5 to confirm DC exclusion.

**Realistic**

* Short snips of:

  * A recorded 50/60 Hz mains hum captured via soundcard (export to CSV).
  * A musical note (A4 ≈ 440 Hz) to see fundamental + harmonics.
  * Any sensor log (accelerometer, vibration) with known sample rate.

**CSV generation (simple)**

* Provide a tiny helper in tests to **write CSV** for each synthetic case so tests are reproducible (no external tools needed).


