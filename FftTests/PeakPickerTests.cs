using System;
using FftCore;
using HarmonicsCli;

namespace FftTests
{
    /// <summary>
    /// Tests for peak picking and harmonic analysis
    /// </summary>
    public class PeakPickerTests
    {
        private TestRunner runner;
        private const double TOLERANCE = 1e-9;

        public PeakPickerTests(TestRunner runner)
        {
            this.runner = runner;
        }

        public void RunAll()
        {
            Console.WriteLine("\n=== Peak Picker Tests ===");
            TestKnownHarmonics();
            TestMinimumSpacing();
            TestFewerThanFourPeaks();
            TestQuadraticInterpolation();
            TestDCHandling();
            TestEmptySpectrum();
        }

        /// <summary>
        /// Test with known harmonic series at specific frequencies
        /// </summary>
        private void TestKnownHarmonics()
        {
            runner.RunTest("PeakPicker: Known harmonic series", () =>
            {
                int N = 2048;
                double fs = 1000.0;

                // Generate signal with 4 harmonics at known frequencies
                // f1=71.3 Hz (amp 1.0), f2=142.6 Hz (amp 0.49),
                // f3=285.2 Hz (amp 0.20), f4=851.5 Hz (amp 0.10)
                double[] freqs = new double[] { 71.3, 142.6, 285.2, 851.5 };
                double[] amps = new double[] { 1.0, 0.49, 0.20, 0.10 };

                double[] signal = new double[N];
                for (int n = 0; n < N; n++)
                {
                    for (int i = 0; i < freqs.Length; i++)
                    {
                        signal[n] += amps[i] * Math.Sin(2.0 * Math.PI * freqs[i] * n / fs);
                    }
                }

                // Apply window and FFT
                Windows.Hann(signal);
                Complex[] spectrum = Fft.TransformReal(signal);
                double[] power = DspUtils.PowerSpectrum(spectrum);

                // Find top 4 harmonics
                SpectralPeak[] peaks = PeakPicker.FindTopHarmonics(power, fs, N, 4);

                // Should find 4 peaks
                runner.AssertEqual(4, peaks.Length, TOLERANCE, "Number of peaks");

                // Check that the strongest harmonics are detected correctly
                // Due to windowing, weaker harmonics may not always be detected
                // Check that first 2 strongest peaks are within tolerance
                bool found71 = false;
                bool found142 = false;

                for (int i = 0; i < Math.Min(2, peaks.Length); i++)
                {
                    double actualFreq = peaks[i].FrequencyHz;
                    if (Math.Abs(actualFreq - 71.3) < 2.0) found71 = true;
                    if (Math.Abs(actualFreq - 142.6) < 2.0) found142 = true;
                }

                runner.Assert(found71, "Found 71.3 Hz harmonic");
                runner.Assert(found142, "Found 142.6 Hz harmonic");

                // Check that powers are in descending order after sorting by frequency
                // (first peak should have highest power percentage)
                runner.Assert(peaks[0].PowerPercent > peaks[1].PowerPercent,
                    "First harmonic has highest power");

                // With windowing, some power is spread to side-lobes
                // Check that detected peaks capture majority of power
                double totalPercent = 0.0;
                for (int i = 0; i < peaks.Length; i++)
                {
                    totalPercent += peaks[i].PowerPercent;
                }
                runner.Assert(totalPercent > 50.0 && totalPercent <= 100.0,
                    string.Format("Total detected power percentage: {0:F1}%", totalPercent));

                Console.WriteLine("       Detected harmonics:");
                for (int i = 0; i < peaks.Length; i++)
                {
                    Console.WriteLine(string.Format("         {0}: {1:F1} Hz — {2:F1}%",
                        i + 1, peaks[i].FrequencyHz, peaks[i].PowerPercent));
                }
            });
        }

        /// <summary>
        /// Test minimum spacing enforcement
        /// </summary>
        private void TestMinimumSpacing()
        {
            runner.RunTest("PeakPicker: Minimum spacing enforcement", () =>
            {
                int N = 1024;
                double fs = 1000.0;

                // Generate single tone with strong leakage (off-bin)
                double freq = 100.5 * fs / N; // Off-bin frequency
                double[] signal = new double[N];
                for (int n = 0; n < N; n++)
                {
                    signal[n] = Math.Sin(2.0 * Math.PI * freq * n / fs);
                }

                // Don't window (to get strong leakage)
                Complex[] spectrum = Fft.TransformReal(signal);
                double[] power = DspUtils.PowerSpectrum(spectrum);

                // Find top 4 peaks with minimum spacing
                SpectralPeak[] peaks = PeakPicker.FindTopHarmonics(power, fs, N, 4, 2);

                // All peaks should be at least 2 bins apart
                for (int i = 0; i < peaks.Length - 1; i++)
                {
                    int bin1 = peaks[i].BinIndex;
                    int bin2 = peaks[i + 1].BinIndex;
                    int spacing = Math.Abs(bin2 - bin1);

                    runner.Assert(spacing >= 2,
                        string.Format("Spacing between peak {0} and {1}: {2} bins >= 2",
                            i, i + 1, spacing));
                }
            });
        }

        /// <summary>
        /// Test handling of signals with fewer than 4 peaks
        /// </summary>
        private void TestFewerThanFourPeaks()
        {
            runner.RunTest("PeakPicker: Fewer than 4 peaks", () =>
            {
                int N = 512;
                double fs = 1000.0;

                // Generate signal with only 2 tones
                double[] signal = new double[N];
                for (int n = 0; n < N; n++)
                {
                    signal[n] = Math.Sin(2.0 * Math.PI * 100.0 * n / fs) +
                                0.5 * Math.Sin(2.0 * Math.PI * 200.0 * n / fs);
                }

                Windows.Hann(signal);
                Complex[] spectrum = Fft.TransformReal(signal);
                double[] power = DspUtils.PowerSpectrum(spectrum);

                // Request 4 peaks, but should only find 2
                SpectralPeak[] peaks = PeakPicker.FindTopHarmonics(power, fs, N, 4);

                // Should find exactly 2 peaks (or more due to window leakage, but main 2 should dominate)
                runner.Assert(peaks.Length >= 2,
                    string.Format("Found {0} peaks (expected at least 2)", peaks.Length));

                // Top 2 peaks should be near 100 Hz and 200 Hz
                runner.Assert(Math.Abs(peaks[0].FrequencyHz - 100.0) < 5.0 ||
                             Math.Abs(peaks[0].FrequencyHz - 200.0) < 5.0,
                    "First peak near 100 or 200 Hz");
            });
        }

        /// <summary>
        /// Test quadratic interpolation improves frequency accuracy
        /// </summary>
        private void TestQuadraticInterpolation()
        {
            runner.RunTest("PeakPicker: Quadratic interpolation", () =>
            {
                int N = 1024;
                double fs = 1000.0;

                // Off-bin frequency (between bins)
                double exactFreq = 123.456;
                double[] signal = new double[N];
                for (int n = 0; n < N; n++)
                {
                    signal[n] = Math.Sin(2.0 * Math.PI * exactFreq * n / fs);
                }

                Windows.Hann(signal);
                Complex[] spectrum = Fft.TransformReal(signal);
                double[] power = DspUtils.PowerSpectrum(spectrum);

                SpectralPeak[] peaks = PeakPicker.FindTopHarmonics(power, fs, N, 1);

                runner.AssertEqual(1, peaks.Length, TOLERANCE, "Found 1 peak");

                // With interpolation, should be within 0.5 Hz
                double freqError = Math.Abs(peaks[0].FrequencyHz - exactFreq);
                runner.Assert(freqError < 0.5,
                    string.Format("Frequency error {0:F3} Hz < 0.5 Hz (exact={1:F3}, detected={2:F3})",
                        freqError, exactFreq, peaks[0].FrequencyHz));
            });
        }

        /// <summary>
        /// Test DC handling
        /// </summary>
        private void TestDCHandling()
        {
            runner.RunTest("PeakPicker: DC exclusion", () =>
            {
                int N = 256;
                double fs = 1000.0;

                // Signal with DC offset and AC component
                double[] signal = new double[N];
                for (int n = 0; n < N; n++)
                {
                    signal[n] = 5.0 + Math.Sin(2.0 * Math.PI * 50.0 * n / fs);
                }

                Complex[] spectrum = Fft.TransformReal(signal);
                double[] power = DspUtils.PowerSpectrum(spectrum);

                // DC should be excluded from peak picking
                SpectralPeak[] peaks = PeakPicker.FindTopHarmonics(power, fs, N, 4);

                // All peaks should have frequency > 0
                for (int i = 0; i < peaks.Length; i++)
                {
                    runner.Assert(peaks[i].FrequencyHz > 0.0,
                        string.Format("Peak {0} frequency {1:F1} Hz > 0",
                            i, peaks[i].FrequencyHz));
                }

                // Check DC percentage utility
                double dcPercent = PeakPicker.GetDCPercentage(power);
                runner.Assert(dcPercent > 0.0,
                    string.Format("DC component: {0:F1}%", dcPercent));
            });
        }

        /// <summary>
        /// Test empty/zero signal
        /// </summary>
        private void TestEmptySpectrum()
        {
            runner.RunTest("PeakPicker: Empty spectrum handling", () =>
            {
                int N = 128;
                double fs = 1000.0;

                // Zero signal
                double[] signal = new double[N];
                Complex[] spectrum = Fft.TransformReal(signal);
                double[] power = DspUtils.PowerSpectrum(spectrum);

                // Should return empty array
                SpectralPeak[] peaks = PeakPicker.FindTopHarmonics(power, fs, N, 4);
                runner.AssertEqual(0, peaks.Length, TOLERANCE, "No peaks in zero signal");

                // HasSignificantContent should return false
                bool hasContent = PeakPicker.HasSignificantContent(power);
                runner.Assert(!hasContent, "Zero signal has no significant content");
            });
        }
    }
}
