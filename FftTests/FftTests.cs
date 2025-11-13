using System;
using FftCore;

namespace FftTests
{
    /// <summary>
    /// Core FFT algorithm correctness tests
    /// </summary>
    public class FftTests
    {
        private TestRunner runner;
        private const double TOLERANCE = 1e-9;

        public FftTests(TestRunner runner)
        {
            this.runner = runner;
        }

        public void RunAll()
        {
            Console.WriteLine("\n=== FFT Correctness Tests ===");
            TestImpulseResponse();
            TestIntegerBinSinusoid();
            TestRoundTrip();
            TestConjugateSymmetry();
            TestParseval();
            TestMultipleSizes();
            TestDCSignal();
        }

        /// <summary>
        /// Test 1: Impulse response
        /// Input: x = [1, 0, 0, ..., 0]
        /// Expected: |X[k]| = 1 for all k
        /// </summary>
        private void TestImpulseResponse()
        {
            runner.RunTest("FFT: Impulse response", () =>
            {
                int N = 64;
                Complex[] x = new Complex[N];
                x[0] = new Complex(1.0, 0.0);
                for (int i = 1; i < N; i++)
                {
                    x[i] = Complex.Zero;
                }

                Fft.Transform(x);

                // All bins should have magnitude = 1
                for (int k = 0; k < N; k++)
                {
                    double mag = x[k].Magnitude;
                    runner.AssertEqual(1.0, mag, TOLERANCE,
                        string.Format("Magnitude at bin {0}", k));
                }
            });
        }

        /// <summary>
        /// Test 2: Integer bin sinusoid
        /// Input: sin(2π * binIndex * n / N)
        /// Expected: Single peak at binIndex with high energy concentration
        /// </summary>
        private void TestIntegerBinSinusoid()
        {
            runner.RunTest("FFT: Integer bin sinusoid (no leakage)", () =>
            {
                int N = 1024;
                int binIndex = 64; // Frequency bin
                double[] x = new double[N];

                // Generate sine wave at exact bin frequency
                for (int n = 0; n < N; n++)
                {
                    x[n] = Math.Sin(2.0 * Math.PI * binIndex * n / N);
                }

                Complex[] X = Fft.TransformReal(x);
                double[] power = DspUtils.PowerSpectrum(X);

                // Find peak
                int peakBin = 0;
                double peakPower = 0.0;
                for (int k = 0; k < power.Length; k++)
                {
                    if (power[k] > peakPower)
                    {
                        peakPower = power[k];
                        peakBin = k;
                    }
                }

                // Peak should be at expected bin
                runner.AssertEqual(binIndex, peakBin, TOLERANCE, "Peak bin location");

                // Peak should contain >99% of total energy
                double totalPower = 0.0;
                for (int k = 1; k < power.Length; k++) // Skip DC
                {
                    totalPower += power[k];
                }

                double concentration = peakPower / totalPower;
                runner.Assert(concentration > 0.99,
                    string.Format("Energy concentration {0:F4} > 0.99", concentration));
            });
        }

        /// <summary>
        /// Test 3: Round-trip accuracy
        /// IFFT(FFT(x)) should equal x within numerical tolerance
        /// </summary>
        private void TestRoundTrip()
        {
            runner.RunTest("FFT: Round-trip accuracy (512)", () =>
            {
                TestRoundTripSize(512);
            });

            runner.RunTest("FFT: Round-trip accuracy (1024)", () =>
            {
                TestRoundTripSize(1024);
            });

            runner.RunTest("FFT: Round-trip accuracy (2048)", () =>
            {
                TestRoundTripSize(2048);
            });
        }

        private void TestRoundTripSize(int N)
        {
            // Generate random signal
            Random rand = new Random(12345); // Fixed seed for reproducibility
            Complex[] original = new Complex[N];
            for (int i = 0; i < N; i++)
            {
                original[i] = new Complex(rand.NextDouble() * 2.0 - 1.0,
                                         rand.NextDouble() * 2.0 - 1.0);
            }

            // Copy for comparison
            Complex[] copy = new Complex[N];
            Array.Copy(original, copy, N);

            // Forward transform
            Fft.Transform(copy);

            // Inverse transform
            Fft.Inverse(copy);

            // Compare
            double rmse = DspUtils.RMSE(original, copy);
            runner.Assert(rmse < TOLERANCE,
                string.Format("RMSE {0:E} < {1:E}", rmse, TOLERANCE));
        }

        /// <summary>
        /// Test 4: Conjugate symmetry for real input
        /// For real input: X[k] = conj(X[N-k])
        /// </summary>
        private void TestConjugateSymmetry()
        {
            runner.RunTest("FFT: Conjugate symmetry (real input)", () =>
            {
                int N = 256;
                double[] xReal = new double[N];
                Random rand = new Random(54321);

                for (int i = 0; i < N; i++)
                {
                    xReal[i] = rand.NextDouble() * 2.0 - 1.0;
                }

                Complex[] X = Fft.TransformReal(xReal);

                // Check symmetry: X[k] = conj(X[N-k])
                for (int k = 1; k < N / 2; k++)
                {
                    Complex Xk = X[k];
                    Complex XNminusK = X[N - k];
                    Complex conjXNminusK = XNminusK.Conjugate();

                    double diffRe = Math.Abs(Xk.Re - conjXNminusK.Re);
                    double diffIm = Math.Abs(Xk.Im - conjXNminusK.Im);

                    runner.Assert(diffRe < TOLERANCE && diffIm < TOLERANCE,
                        string.Format("Symmetry at k={0}: diff=({1:E}, {2:E})", k, diffRe, diffIm));
                }
            });
        }

        /// <summary>
        /// Test 5: Parseval's theorem
        /// Energy conservation: sum|x|² ≈ (1/N) * sum|X|²
        /// </summary>
        private void TestParseval()
        {
            runner.RunTest("FFT: Parseval's theorem (energy conservation)", () =>
            {
                int N = 512;
                Random rand = new Random(98765);
                double[] x = new double[N];

                for (int i = 0; i < N; i++)
                {
                    x[i] = rand.NextDouble() * 2.0 - 1.0;
                }

                // Compute time-domain energy
                double energyTime = 0.0;
                for (int i = 0; i < N; i++)
                {
                    energyTime += x[i] * x[i];
                }

                // Transform and compute frequency-domain energy
                Complex[] X = Fft.TransformReal(x);
                double energyFreq = 0.0;
                for (int k = 0; k < N; k++)
                {
                    energyFreq += X[k].MagnitudeSquared;
                }
                energyFreq /= N; // Parseval scaling

                // Compare
                double relativeError = Math.Abs(energyTime - energyFreq) / energyTime;
                runner.Assert(relativeError < 1e-9,
                    string.Format("Energy time={0:F6}, freq={1:F6}, rel_error={2:E}",
                        energyTime, energyFreq, relativeError));
            });
        }

        /// <summary>
        /// Test 6: Multiple sizes (512, 1024, 2048)
        /// Verify FFT works correctly for all required sizes
        /// </summary>
        private void TestMultipleSizes()
        {
            int[] sizes = new int[] { 512, 1024, 2048, 4096 };

            foreach (int N in sizes)
            {
                runner.RunTest(string.Format("FFT: Size {0} functionality", N), () =>
                {
                    // Simple test: transform a known pattern
                    double[] x = new double[N];
                    for (int i = 0; i < N; i++)
                    {
                        x[i] = Math.Cos(2.0 * Math.PI * 10 * i / N);
                    }

                    Complex[] X = Fft.TransformReal(x);
                    runner.AssertEqual(N, X.Length, TOLERANCE, "Output length");

                    // Verify DC component
                    runner.Assert(Math.Abs(X[0].Im) < TOLERANCE, "DC is real");
                });
            }
        }

        /// <summary>
        /// Test 7: DC signal (constant value)
        /// DC signal should have all energy in bin 0
        /// </summary>
        private void TestDCSignal()
        {
            runner.RunTest("FFT: DC signal (constant)", () =>
            {
                int N = 128;
                double dcValue = 5.0;
                double[] x = new double[N];

                for (int i = 0; i < N; i++)
                {
                    x[i] = dcValue;
                }

                Complex[] X = Fft.TransformReal(x);

                // Bin 0 should be N * dcValue
                double expectedDC = N * dcValue;
                runner.AssertEqual(expectedDC, X[0].Re, TOLERANCE * N, "DC bin value");

                // All other bins should be ~zero
                for (int k = 1; k < N; k++)
                {
                    runner.Assert(X[k].Magnitude < TOLERANCE * N,
                        string.Format("Bin {0} magnitude < threshold", k));
                }
            });
        }
    }
}
