using System;

namespace FftCore
{
    /// <summary>
    /// Window functions for spectral analysis.
    /// Windows reduce spectral leakage when analyzing non-periodic signals.
    /// </summary>
    public static class Windows
    {
        /// <summary>
        /// Applies Hann (Hanning) window to a signal in-place.
        /// The Hann window reduces spectral leakage with moderate frequency resolution.
        /// Formula: w[n] = 0.5 * (1 - cos(2π * n / (N-1)))
        /// </summary>
        /// <param name="x">Signal array to window (modified in-place)</param>
        public static void Hann(double[] x)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }

            int N = x.Length;
            if (N <= 1)
            {
                return; // Nothing to do
            }

            double[] window = HannWindow(N);

            // Apply window
            for (int n = 0; n < N; n++)
            {
                x[n] *= window[n];
            }
        }

        /// <summary>
        /// Generates Hann window coefficients.
        /// Returns an array of window values that can be applied to a signal.
        /// </summary>
        /// <param name="N">Window length</param>
        /// <returns>Array of window coefficients</returns>
        public static double[] HannWindow(int N)
        {
            if (N <= 0)
            {
                throw new ArgumentException("Window length must be positive", "N");
            }

            double[] window = new double[N];

            if (N == 1)
            {
                window[0] = 1.0;
                return window;
            }

            // Hann window formula: w[n] = 0.5 * (1 - cos(2π * n / (N-1)))
            double factor = 2.0 * Math.PI / (N - 1);

            for (int n = 0; n < N; n++)
            {
                window[n] = 0.5 * (1.0 - Math.Cos(factor * n));
            }

            return window;
        }

        /// <summary>
        /// Applies Hann window to a complex signal in-place.
        /// </summary>
        /// <param name="x">Complex signal array (modified in-place)</param>
        public static void Hann(Complex[] x)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }

            int N = x.Length;
            if (N <= 1)
            {
                return;
            }

            double[] window = HannWindow(N);

            // Apply window to both real and imaginary parts
            for (int n = 0; n < N; n++)
            {
                x[n] = new Complex(x[n].Re * window[n], x[n].Im * window[n]);
            }
        }

        /// <summary>
        /// Computes the coherent gain of a window.
        /// This is the average value of the window, used for amplitude correction.
        /// </summary>
        /// <param name="window">Window coefficients</param>
        /// <returns>Coherent gain (average window value)</returns>
        public static double CoherentGain(double[] window)
        {
            if (window == null || window.Length == 0)
            {
                throw new ArgumentException("Window cannot be null or empty");
            }

            double sum = 0.0;
            for (int i = 0; i < window.Length; i++)
            {
                sum += window[i];
            }

            return sum / window.Length;
        }

        /// <summary>
        /// Computes the equivalent noise bandwidth (ENBW) of a window.
        /// ENBW quantifies the spectral resolution loss due to windowing.
        /// </summary>
        /// <param name="window">Window coefficients</param>
        /// <returns>ENBW in bins</returns>
        public static double EquivalentNoiseBandwidth(double[] window)
        {
            if (window == null || window.Length == 0)
            {
                throw new ArgumentException("Window cannot be null or empty");
            }

            int N = window.Length;
            double sumSquared = 0.0;
            double sum = 0.0;

            for (int i = 0; i < N; i++)
            {
                sum += window[i];
                sumSquared += window[i] * window[i];
            }

            return N * sumSquared / (sum * sum);
        }

        /// <summary>
        /// Returns a rectangular (boxcar) window - all coefficients = 1.
        /// This is equivalent to no windowing.
        /// </summary>
        /// <param name="N">Window length</param>
        /// <returns>Array of ones</returns>
        public static double[] RectangularWindow(int N)
        {
            if (N <= 0)
            {
                throw new ArgumentException("Window length must be positive", "N");
            }

            double[] window = new double[N];
            for (int i = 0; i < N; i++)
            {
                window[i] = 1.0;
            }

            return window;
        }
    }
}
