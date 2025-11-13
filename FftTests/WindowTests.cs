using System;
using FftCore;

namespace FftTests
{
    /// <summary>
    /// Tests for window functions
    /// </summary>
    public class WindowTests
    {
        private TestRunner runner;
        private const double TOLERANCE = 1e-9;

        public WindowTests(TestRunner runner)
        {
            this.runner = runner;
        }

        public void RunAll()
        {
            Console.WriteLine("\n=== Window Function Tests ===");
            TestHannSymmetry();
            TestHannEndpoints();
            TestHannPeak();
            TestHannProperties();
            TestLeakageReduction();
            TestComplexWindow();
        }

        /// <summary>
        /// Test Hann window symmetry: w[n] = w[N-1-n]
        /// </summary>
        private void TestHannSymmetry()
        {
            runner.RunTest("Window: Hann symmetry", () =>
            {
                int N = 128;
                double[] window = Windows.HannWindow(N);

                // Check symmetry
                for (int n = 0; n < N / 2; n++)
                {
                    runner.AssertEqual(window[n], window[N - 1 - n], TOLERANCE,
                        string.Format("Symmetry at n={0}", n));
                }
            });
        }

        /// <summary>
        /// Test Hann window endpoints: w[0] = w[N-1] = 0
        /// </summary>
        private void TestHannEndpoints()
        {
            runner.RunTest("Window: Hann endpoints are zero", () =>
            {
                int[] sizes = new int[] { 64, 128, 256, 1024 };

                foreach (int N in sizes)
                {
                    double[] window = Windows.HannWindow(N);
                    runner.AssertEqual(0.0, window[0], TOLERANCE,
                        string.Format("N={0}: First endpoint", N));
                    runner.AssertEqual(0.0, window[N - 1], TOLERANCE,
                        string.Format("N={0}: Last endpoint", N));
                }
            });
        }

        /// <summary>
        /// Test Hann window peak: w[N/2] ≈ 1.0
        /// </summary>
        private void TestHannPeak()
        {
            runner.RunTest("Window: Hann peak at center", () =>
            {
                int N = 256;
                double[] window = Windows.HannWindow(N);

                // Peak should be at center (≈1.0, but not exactly due to discrete sampling)
                double peak = window[N / 2];
                runner.AssertEqual(1.0, peak, 0.001, "Peak value at center");

                // Peak should be maximum
                for (int n = 0; n < N; n++)
                {
                    runner.Assert(window[n] <= 1.0 + TOLERANCE,
                        string.Format("All values <= 1.0 at n={0}", n));
                }
            });
        }

        /// <summary>
        /// Test Hann window properties (coherent gain, ENBW)
        /// </summary>
        private void TestHannProperties()
        {
            runner.RunTest("Window: Hann coherent gain", () =>
            {
                int N = 1024;
                double[] window = Windows.HannWindow(N);
                double cg = Windows.CoherentGain(window);

                // Hann window has coherent gain ≈ 0.5
                runner.AssertEqual(0.5, cg, 0.001, "Coherent gain ≈ 0.5");
            });

            runner.RunTest("Window: Hann ENBW", () =>
            {
                int N = 1024;
                double[] window = Windows.HannWindow(N);
                double enbw = Windows.EquivalentNoiseBandwidth(window);

                // Hann window has ENBW ≈ 1.5 bins
                runner.AssertEqual(1.5, enbw, 0.01, "ENBW ≈ 1.5 bins");
            });

            runner.RunTest("Window: Rectangular properties", () =>
            {
                int N = 512;
                double[] window = Windows.RectangularWindow(N);

                // Rectangular: CG = 1.0, ENBW = 1.0
                double cg = Windows.CoherentGain(window);
                double enbw = Windows.EquivalentNoiseBandwidth(window);

                runner.AssertEqual(1.0, cg, TOLERANCE, "Rectangular CG = 1.0");
                runner.AssertEqual(1.0, enbw, TOLERANCE, "Rectangular ENBW = 1.0");
            });
        }

        /// <summary>
        /// Test leakage reduction: off-bin sinusoid with and without windowing
        /// </summary>
        private void TestLeakageReduction()
        {
            runner.RunTest("Window: Leakage reduction (off-bin tone)", () =>
            {
                int N = 1024;
                double fs = 1000.0;
                double freq = 64.5 * fs / N; // Off-bin frequency

                // Generate off-bin sinusoid
                double[] signal = new double[N];
                for (int n = 0; n < N; n++)
                {
                    signal[n] = Math.Sin(2.0 * Math.PI * freq * n / fs);
                }

                // Test WITHOUT window
                double[] signalNoWindow = new double[N];
                Array.Copy(signal, signalNoWindow, N);
                Complex[] spectrumNoWindow = Fft.TransformReal(signalNoWindow);
                double[] powerNoWindow = DspUtils.PowerSpectrum(spectrumNoWindow);

                // Find peak and measure side-lobe level (without window)
                int peakBin = FindPeakBin(powerNoWindow);
                double maxSideLobe_NoWindow = FindMaxSideLobeLevel(powerNoWindow, peakBin, 5);

                // Test WITH Hann window
                double[] signalWithWindow = new double[N];
                Array.Copy(signal, signalWithWindow, N);
                Windows.Hann(signalWithWindow);
                Complex[] spectrumWithWindow = Fft.TransformReal(signalWithWindow);
                double[] powerWithWindow = DspUtils.PowerSpectrum(spectrumWithWindow);

                // Find peak and measure side-lobe level (with window)
                int peakBinWindowed = FindPeakBin(powerWithWindow);
                double maxSideLobe_WithWindow = FindMaxSideLobeLevel(powerWithWindow, peakBinWindowed, 5);

                // Compute side-lobe suppression in dB
                double peakPower_NoWindow = powerNoWindow[peakBin];
                double peakPower_WithWindow = powerWithWindow[peakBinWindowed];

                double sideLobeRatio_NoWindow = maxSideLobe_NoWindow / peakPower_NoWindow;
                double sideLobeRatio_WithWindow = maxSideLobe_WithWindow / peakPower_WithWindow;

                double suppression_dB = 10.0 * Math.Log10(sideLobeRatio_NoWindow / sideLobeRatio_WithWindow);

                // Hann window should provide > 20 dB side-lobe suppression
                runner.Assert(suppression_dB > 20.0,
                    string.Format("Side-lobe suppression {0:F1} dB > 20 dB", suppression_dB));

                Console.WriteLine(string.Format("       Side-lobe suppression: {0:F1} dB", suppression_dB));
            });
        }

        /// <summary>
        /// Test applying window to complex signal
        /// </summary>
        private void TestComplexWindow()
        {
            runner.RunTest("Window: Complex signal windowing", () =>
            {
                int N = 128;
                Complex[] signal = new Complex[N];

                for (int n = 0; n < N; n++)
                {
                    signal[n] = new Complex(1.0, 0.5);
                }

                Windows.Hann(signal);

                // Check endpoints are zero
                runner.AssertEqual(0.0, signal[0].Re, TOLERANCE, "First endpoint real");
                runner.AssertEqual(0.0, signal[0].Im, TOLERANCE, "First endpoint imag");
                runner.AssertEqual(0.0, signal[N - 1].Re, TOLERANCE, "Last endpoint real");
                runner.AssertEqual(0.0, signal[N - 1].Im, TOLERANCE, "Last endpoint imag");

                // Check center is scaled by ~1.0
                runner.AssertEqual(1.0, signal[N / 2].Re, 0.01, "Center real");
                runner.AssertEqual(0.5, signal[N / 2].Im, 0.01, "Center imag");
            });
        }

        /// <summary>
        /// Find the bin with maximum power
        /// </summary>
        private int FindPeakBin(double[] power)
        {
            int peakBin = 0;
            double peakPower = power[0];

            for (int k = 1; k < power.Length; k++)
            {
                if (power[k] > peakPower)
                {
                    peakPower = power[k];
                    peakBin = k;
                }
            }

            return peakBin;
        }

        /// <summary>
        /// Find maximum side-lobe level (excluding main lobe)
        /// </summary>
        private double FindMaxSideLobeLevel(double[] power, int peakBin, int excludeRadius)
        {
            double maxSideLobe = 0.0;

            for (int k = 1; k < power.Length; k++) // Skip DC
            {
                // Skip bins near the peak (main lobe)
                if (Math.Abs(k - peakBin) <= excludeRadius)
                {
                    continue;
                }

                if (power[k] > maxSideLobe)
                {
                    maxSideLobe = power[k];
                }
            }

            return maxSideLobe;
        }
    }
}
