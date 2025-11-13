using System;

namespace FftCore
{
    /// <summary>
    /// Fast Fourier Transform implementation using in-place radix-2 Cooley-Tukey algorithm.
    /// </summary>
    public static class Fft
    {
        /// <summary>
        /// Performs in-place forward FFT on the input array.
        /// Array length must be a power of 2.
        /// </summary>
        /// <param name="x">Complex array to transform (modified in-place)</param>
        public static void Transform(Complex[] x)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }

            int N = x.Length;

            // Validate power of 2
            if (!DspUtils.IsPowerOf2(N))
            {
                throw new ArgumentException(
                    string.Format("Array length must be power of 2, got {0}", N), "x");
            }

            if (N <= 1)
            {
                return; // Nothing to do
            }

            // Step 1: Bit-reversal permutation
            BitReversePermute(x);

            // Step 2: Butterfly stages
            ButterflyStages(x, false);
        }

        /// <summary>
        /// Performs in-place inverse FFT on the input array.
        /// Array length must be a power of 2.
        /// </summary>
        /// <param name="X">Complex frequency-domain array (modified in-place to time-domain)</param>
        public static void Inverse(Complex[] X)
        {
            if (X == null)
            {
                throw new ArgumentNullException("X");
            }

            int N = X.Length;

            // Validate power of 2
            if (!DspUtils.IsPowerOf2(N))
            {
                throw new ArgumentException(
                    string.Format("Array length must be power of 2, got {0}", N), "X");
            }

            if (N <= 1)
            {
                return; // Nothing to do
            }

            // IFFT using conjugation trick:
            // IFFT(X) = conj(FFT(conj(X))) / N

            // Step 1: Conjugate input
            for (int i = 0; i < N; i++)
            {
                X[i] = X[i].Conjugate();
            }

            // Step 2: Apply forward FFT
            BitReversePermute(X);
            ButterflyStages(X, false);

            // Step 3: Conjugate output and scale by 1/N
            double scale = 1.0 / N;
            for (int i = 0; i < N; i++)
            {
                X[i] = new Complex(X[i].Re * scale, -X[i].Im * scale);
            }
        }

        /// <summary>
        /// Performs bit-reversal permutation on the array.
        /// This reorders the array for in-place FFT computation.
        /// </summary>
        private static void BitReversePermute(Complex[] x)
        {
            int N = x.Length;
            int bits = Log2(N);

            for (int i = 0; i < N; i++)
            {
                int j = BitReverse(i, bits);
                if (j > i)
                {
                    // Swap x[i] and x[j]
                    Complex temp = x[i];
                    x[i] = x[j];
                    x[j] = temp;
                }
            }
        }

        /// <summary>
        /// Reverses the bits of a number with specified bit width.
        /// </summary>
        private static int BitReverse(int n, int bits)
        {
            int reversed = 0;
            for (int i = 0; i < bits; i++)
            {
                reversed = (reversed << 1) | (n & 1);
                n >>= 1;
            }
            return reversed;
        }

        /// <summary>
        /// Computes log base 2 of a power-of-2 number.
        /// </summary>
        private static int Log2(int n)
        {
            int log = 0;
            while (n > 1)
            {
                n >>= 1;
                log++;
            }
            return log;
        }

        /// <summary>
        /// Performs the butterfly computation stages of the FFT.
        /// </summary>
        /// <param name="x">Array to process (already bit-reversed)</param>
        /// <param name="inverse">True for inverse FFT, false for forward</param>
        private static void ButterflyStages(Complex[] x, bool inverse)
        {
            int N = x.Length;
            int numStages = Log2(N);

            // Process each stage
            for (int stage = 1; stage <= numStages; stage++)
            {
                int blockSize = 1 << stage;        // 2^stage
                int halfBlock = blockSize >> 1;     // 2^(stage-1)

                // Compute twiddle factor step for this stage
                // W_N^k = e^(-i * 2π * k / N)
                double angleStep = -2.0 * Math.PI / blockSize;
                if (inverse)
                {
                    angleStep = -angleStep; // Positive for inverse
                }

                // Process each block in this stage
                for (int blockStart = 0; blockStart < N; blockStart += blockSize)
                {
                    // Process each butterfly in this block
                    for (int k = 0; k < halfBlock; k++)
                    {
                        // Compute twiddle factor
                        double angle = angleStep * k;
                        Complex W = new Complex(Math.Cos(angle), Math.Sin(angle));

                        // Butterfly indices
                        int i = blockStart + k;
                        int j = i + halfBlock;

                        // Butterfly computation
                        // Standard Cooley-Tukey butterfly:
                        //   temp = W * x[j]
                        //   x[j] = x[i] - temp
                        //   x[i] = x[i] + temp
                        Complex temp = W * x[j];
                        Complex xi = x[i];

                        x[i] = xi + temp;
                        x[j] = xi - temp;
                    }
                }
            }
        }

        /// <summary>
        /// Convenience method: Transform real-valued array.
        /// </summary>
        /// <param name="x">Real input array</param>
        /// <returns>Complex frequency-domain array</returns>
        public static Complex[] TransformReal(double[] x)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }

            Complex[] cx = DspUtils.ToComplex(x);
            Transform(cx);
            return cx;
        }

        /// <summary>
        /// Convenience method: Transform real array with zero-padding to next power of 2.
        /// </summary>
        /// <param name="x">Real input array (any length)</param>
        /// <param name="nfft">FFT size (must be power of 2 and >= x.Length)</param>
        /// <returns>Complex frequency-domain array of length nfft</returns>
        public static Complex[] TransformRealPadded(double[] x, int nfft)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }

            // Zero-pad to nfft
            double[] padded = DspUtils.ZeroPad(x, nfft);

            // Transform
            return TransformReal(padded);
        }

        /// <summary>
        /// Convenience method: Auto-pad to next power of 2 and transform.
        /// </summary>
        /// <param name="x">Real input array (any length)</param>
        /// <returns>Tuple: (FFT result, original length, padded length)</returns>
        public static Tuple<Complex[], int, int> TransformRealAutoPad(double[] x)
        {
            if (x == null)
            {
                throw new ArgumentNullException("x");
            }

            int originalLength = x.Length;
            int nfft = DspUtils.NextPow2(originalLength);

            Complex[] result = TransformRealPadded(x, nfft);

            return new Tuple<Complex[], int, int>(result, originalLength, nfft);
        }
    }
}
