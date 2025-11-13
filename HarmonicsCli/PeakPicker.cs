using System;
using System.Collections.Generic;
using FftCore;

namespace HarmonicsCli
{
    /// <summary>
    /// Represents a spectral peak with frequency and power information.
    /// </summary>
    public class SpectralPeak
    {
        /// <summary>
        /// Frequency in Hz
        /// </summary>
        public double FrequencyHz { get; set; }

        /// <summary>
        /// Power as percentage of total
        /// </summary>
        public double PowerPercent { get; set; }

        /// <summary>
        /// Bin index (for debugging)
        /// </summary>
        public int BinIndex { get; set; }

        /// <summary>
        /// Raw power value (for debugging)
        /// </summary>
        public double RawPower { get; set; }

        public SpectralPeak(double frequencyHz, double powerPercent)
        {
            FrequencyHz = frequencyHz;
            PowerPercent = powerPercent;
        }

        public override string ToString()
        {
            return string.Format("{0:F1} Hz — {1:F1}%", FrequencyHz, PowerPercent);
        }
    }

    /// <summary>
    /// Peak picking and harmonic analysis for spectral data.
    /// </summary>
    public static class PeakPicker
    {
        /// <summary>
        /// Finds the top N harmonics in a power spectrum.
        /// </summary>
        /// <param name="powerSpectrum">One-sided power spectrum (bins 0..N/2)</param>
        /// <param name="fs">Sampling frequency in Hz</param>
        /// <param name="nfft">FFT size</param>
        /// <param name="count">Number of peaks to find (default 4)</param>
        /// <param name="minSpacing">Minimum bin spacing between peaks (default 2)</param>
        /// <returns>Array of spectral peaks, sorted by frequency ascending</returns>
        public static SpectralPeak[] FindTopHarmonics(
            double[] powerSpectrum,
            double fs,
            int nfft,
            int count = 4,
            int minSpacing = 2)
        {
            if (powerSpectrum == null)
            {
                throw new ArgumentNullException("powerSpectrum");
            }
            if (fs <= 0)
            {
                throw new ArgumentException("Sampling frequency must be positive", "fs");
            }
            if (nfft <= 0)
            {
                throw new ArgumentException("FFT size must be positive", "nfft");
            }
            if (count <= 0)
            {
                throw new ArgumentException("Count must be positive", "count");
            }

            // Step 1: Find local maxima (excluding DC bin 0)
            List<int> localMaxBins = FindLocalMaxima(powerSpectrum);

            if (localMaxBins.Count == 0)
            {
                return new SpectralPeak[0]; // No peaks found
            }

            // Step 2: Sort by power (descending)
            localMaxBins.Sort((a, b) => powerSpectrum[b].CompareTo(powerSpectrum[a]));

            // Step 3: Select top N peaks with minimum spacing
            List<int> selectedBins = SelectPeaksWithSpacing(localMaxBins, powerSpectrum, count, minSpacing);

            if (selectedBins.Count == 0)
            {
                return new SpectralPeak[0];
            }

            // Step 4: Compute total power (excluding DC) for percentage calculation
            double totalPower = 0.0;
            for (int k = 1; k < powerSpectrum.Length; k++)
            {
                totalPower += powerSpectrum[k];
            }

            if (totalPower <= 0)
            {
                return new SpectralPeak[0]; // No signal power
            }

            // Step 5: Refine frequency and compute percentages
            List<SpectralPeak> peaks = new List<SpectralPeak>();
            double df = fs / nfft; // Frequency resolution

            foreach (int bin in selectedBins)
            {
                // Quadratic interpolation for sub-bin accuracy
                double refinedBin = RefineFrequencyEstimate(powerSpectrum, bin);
                double frequency = refinedBin * df;

                // Power percentage
                double power = powerSpectrum[bin];
                double percentage = 100.0 * power / totalPower;

                SpectralPeak peak = new SpectralPeak(frequency, percentage)
                {
                    BinIndex = bin,
                    RawPower = power
                };

                peaks.Add(peak);
            }

            // Step 6: Sort by frequency (ascending) for output
            peaks.Sort((a, b) => a.FrequencyHz.CompareTo(b.FrequencyHz));

            return peaks.ToArray();
        }

        /// <summary>
        /// Finds local maxima in the power spectrum.
        /// A bin is a local maximum if it's greater than both neighbors.
        /// Excludes DC (bin 0).
        /// </summary>
        private static List<int> FindLocalMaxima(double[] power)
        {
            List<int> maxima = new List<int>();
            int N = power.Length;

            // Skip bin 0 (DC) and last bin (may not have right neighbor)
            for (int k = 1; k < N - 1; k++)
            {
                if (power[k] > power[k - 1] && power[k] > power[k + 1])
                {
                    maxima.Add(k);
                }
            }

            // Check last bin if it's greater than its left neighbor
            if (N > 2 && power[N - 1] > power[N - 2])
            {
                maxima.Add(N - 1);
            }

            return maxima;
        }

        /// <summary>
        /// Selects top N peaks with minimum spacing constraint.
        /// </summary>
        private static List<int> SelectPeaksWithSpacing(
            List<int> candidates,
            double[] power,
            int count,
            int minSpacing)
        {
            List<int> selected = new List<int>();
            bool[] excluded = new bool[power.Length];

            foreach (int bin in candidates)
            {
                if (excluded[bin])
                {
                    continue; // Already excluded due to spacing
                }

                // Add this peak
                selected.Add(bin);

                // Exclude neighbors within minSpacing
                for (int k = Math.Max(1, bin - minSpacing);
                     k <= Math.Min(power.Length - 1, bin + minSpacing);
                     k++)
                {
                    excluded[k] = true;
                }

                if (selected.Count >= count)
                {
                    break; // Found enough peaks
                }
            }

            return selected;
        }

        /// <summary>
        /// Refines frequency estimate using quadratic interpolation.
        /// Uses 3 points: (k-1, P[k-1]), (k, P[k]), (k+1, P[k+1])
        /// Returns refined bin index (may be fractional).
        /// </summary>
        private static double RefineFrequencyEstimate(double[] power, int k)
        {
            // Edge cases: can't interpolate at boundaries
            if (k <= 0 || k >= power.Length - 1)
            {
                return k;
            }

            double pLeft = power[k - 1];
            double pCenter = power[k];
            double pRight = power[k + 1];

            // Parabolic interpolation formula
            // delta = 0.5 * (pLeft - pRight) / (pLeft - 2*pCenter + pRight)
            double denominator = pLeft - 2.0 * pCenter + pRight;

            if (Math.Abs(denominator) < 1e-12)
            {
                return k; // Avoid division by zero, peak is at k
            }

            double delta = 0.5 * (pLeft - pRight) / denominator;

            // Sanity check: delta should be in [-0.5, 0.5]
            if (delta < -0.5) delta = -0.5;
            if (delta > 0.5) delta = 0.5;

            return k + delta;
        }

        /// <summary>
        /// Checks if the signal has sufficient spectral content.
        /// </summary>
        public static bool HasSignificantContent(double[] powerSpectrum, double threshold = 1e-10)
        {
            if (powerSpectrum == null || powerSpectrum.Length == 0)
            {
                return false;
            }

            double totalPower = 0.0;
            for (int k = 1; k < powerSpectrum.Length; k++) // Skip DC
            {
                totalPower += powerSpectrum[k];
            }

            return totalPower > threshold;
        }

        /// <summary>
        /// Computes DC component percentage.
        /// </summary>
        public static double GetDCPercentage(double[] powerSpectrum)
        {
            if (powerSpectrum == null || powerSpectrum.Length == 0)
            {
                return 0.0;
            }

            double totalPower = 0.0;
            for (int k = 0; k < powerSpectrum.Length; k++)
            {
                totalPower += powerSpectrum[k];
            }

            if (totalPower <= 0)
            {
                return 0.0;
            }

            return 100.0 * powerSpectrum[0] / totalPower;
        }
    }
}
