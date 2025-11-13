using System;

namespace FftCore
{
    /// <summary>
    /// Digital signal processing utility functions.
    /// </summary>
    public static class DspUtils
    {
        /// <summary>
        /// Rounds up to the next power of 2.
        /// </summary>
        /// <param name="n">Input value (must be positive)</param>
        /// <returns>Smallest power of 2 that is >= n</returns>
        public static int NextPow2(int n)
        {
            if (n <= 0)
            {
                throw new ArgumentException("Input must be positive", "n");
            }

            // If already power of 2, return it
            if ((n & (n - 1)) == 0)
            {
                return n;
            }

            // Find the next power of 2
            int power = 1;
            while (power < n)
            {
                power <<= 1;
                if (power <= 0) // Overflow check
                {
                    throw new ArgumentException("Input too large, would overflow", "n");
                }
            }
            return power;
        }

        /// <summary>
        /// Checks if a number is a power of 2.
        /// </summary>
        public static bool IsPowerOf2(int n)
        {
            return n > 0 && (n & (n - 1)) == 0;
        }

        /// <summary>
        /// Zero-pads an array to the specified length.
        /// </summary>
        /// <param name="x">Input array</param>
        /// <param name="nfft">Target length (must be >= input length)</param>
        /// <returns>New array with zeros appended</returns>
        public static double[] ZeroPad(double[] x, int nfft)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }
            if (nfft < x.Length)
            {
                throw new ArgumentException("Target length must be >= input length", "nfft");
            }

            double[] result = new double[nfft];
            Array.Copy(x, result, x.Length);
            // Remaining elements are already zero-initialized
            return result;
        }

        /// <summary>
        /// Converts a real-valued array to complex (imaginary parts = 0).
        /// </summary>
        /// <param name="x">Input real array</param>
        /// <returns>Complex array with Im = 0</returns>
        public static Complex[] ToComplex(double[] x)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }

            Complex[] result = new Complex[x.Length];
            for (int i = 0; i < x.Length; i++)
            {
                result[i] = new Complex(x[i], 0.0);
            }
            return result;
        }

        /// <summary>
        /// Computes magnitude squared for the first kMax bins.
        /// </summary>
        /// <param name="X">Complex spectrum</param>
        /// <param name="kMax">Number of bins to compute (typically N/2 + 1)</param>
        /// <returns>Array of power values</returns>
        public static double[] MagnitudeSquared(Complex[] X, int kMax)
        {
            if (X == null)
            {
                throw new ArgumentNullException("X");
            }
            if (kMax < 0 || kMax > X.Length)
            {
                throw new ArgumentException("kMax out of range", "kMax");
            }

            double[] power = new double[kMax];
            for (int i = 0; i < kMax; i++)
            {
                power[i] = X[i].MagnitudeSquared;
            }
            return power;
        }

        /// <summary>
        /// Computes one-sided power spectrum (bins 0 to N/2).
        /// For real input signals, only half the spectrum contains unique information.
        /// </summary>
        /// <param name="X">Complex FFT output (length N)</param>
        /// <returns>One-sided power spectrum (length N/2 + 1)</returns>
        public static double[] PowerSpectrum(Complex[] X)
        {
            if (X == null)
            {
                throw new ArgumentNullException("X");
            }

            int N = X.Length;
            int numBins = N / 2 + 1;
            double[] power = new double[numBins];

            // Compute power for one-sided spectrum
            for (int i = 0; i < numBins; i++)
            {
                power[i] = X[i].MagnitudeSquared;
            }

            return power;
        }

        /// <summary>
        /// Computes the frequency axis for FFT output.
        /// </summary>
        /// <param name="nfft">FFT size</param>
        /// <param name="fs">Sampling frequency in Hz</param>
        /// <returns>Frequency values in Hz for bins [0..nfft/2]</returns>
        public static double[] FrequencyAxis(int nfft, double fs)
        {
            if (nfft <= 0)
            {
                throw new ArgumentException("FFT size must be positive", "nfft");
            }
            if (fs <= 0)
            {
                throw new ArgumentException("Sampling frequency must be positive", "fs");
            }

            int numBins = nfft / 2 + 1;
            double[] freqs = new double[numBins];
            double df = fs / nfft;

            for (int i = 0; i < numBins; i++)
            {
                freqs[i] = i * df;
            }

            return freqs;
        }

        /// <summary>
        /// Computes root mean square error between two arrays.
        /// </summary>
        public static double RMSE(double[] a, double[] b)
        {
            if (a == null || b == null)
            {
                throw new ArgumentNullException("Input arrays cannot be null");
            }
            if (a.Length != b.Length)
            {
                throw new ArgumentException("Arrays must have same length");
            }

            double sumSquaredError = 0.0;
            for (int i = 0; i < a.Length; i++)
            {
                double diff = a[i] - b[i];
                sumSquaredError += diff * diff;
            }

            return Math.Sqrt(sumSquaredError / a.Length);
        }

        /// <summary>
        /// Computes RMSE between complex arrays (comparing magnitudes).
        /// </summary>
        public static double RMSE(Complex[] a, Complex[] b)
        {
            if (a == null || b == null)
            {
                throw new ArgumentNullException("Input arrays cannot be null");
            }
            if (a.Length != b.Length)
            {
                throw new ArgumentException("Arrays must have same length");
            }

            double sumSquaredError = 0.0;
            for (int i = 0; i < a.Length; i++)
            {
                double diffRe = a[i].Re - b[i].Re;
                double diffIm = a[i].Im - b[i].Im;
                sumSquaredError += diffRe * diffRe + diffIm * diffIm;
            }

            return Math.Sqrt(sumSquaredError / a.Length);
        }
    }
}
