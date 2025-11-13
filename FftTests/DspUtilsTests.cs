using System;
using FftCore;

namespace FftTests
{
    /// <summary>
    /// Tests for DSP utility functions
    /// </summary>
    public class DspUtilsTests
    {
        private TestRunner runner;

        public DspUtilsTests(TestRunner runner)
        {
            this.runner = runner;
        }

        public void RunAll()
        {
            Console.WriteLine("\n=== DSP Utilities Tests ===");
            TestNextPow2();
            TestIsPowerOf2();
            TestZeroPad();
            TestToComplex();
            TestMagnitudeSquared();
            TestPowerSpectrum();
            TestFrequencyAxis();
            TestRMSE();
        }

        private void TestNextPow2()
        {
            runner.RunTest("DspUtils: NextPow2 - powers of 2", () =>
            {
                runner.AssertEqual(1, DspUtils.NextPow2(1), 1e-10, "NextPow2(1)");
                runner.AssertEqual(2, DspUtils.NextPow2(2), 1e-10, "NextPow2(2)");
                runner.AssertEqual(512, DspUtils.NextPow2(512), 1e-10, "NextPow2(512)");
                runner.AssertEqual(1024, DspUtils.NextPow2(1024), 1e-10, "NextPow2(1024)");
            });

            runner.RunTest("DspUtils: NextPow2 - non-powers of 2", () =>
            {
                runner.AssertEqual(4, DspUtils.NextPow2(3), 1e-10, "NextPow2(3) = 4");
                runner.AssertEqual(4, DspUtils.NextPow2(4), 1e-10, "NextPow2(4) = 4");
                runner.AssertEqual(8, DspUtils.NextPow2(5), 1e-10, "NextPow2(5) = 8");
                runner.AssertEqual(1024, DspUtils.NextPow2(513), 1e-10, "NextPow2(513) = 1024");
                runner.AssertEqual(4096, DspUtils.NextPow2(3000), 1e-10, "NextPow2(3000) = 4096");
            });
        }

        private void TestIsPowerOf2()
        {
            runner.RunTest("DspUtils: IsPowerOf2", () =>
            {
                runner.Assert(DspUtils.IsPowerOf2(1), "1 is power of 2");
                runner.Assert(DspUtils.IsPowerOf2(2), "2 is power of 2");
                runner.Assert(DspUtils.IsPowerOf2(4), "4 is power of 2");
                runner.Assert(DspUtils.IsPowerOf2(1024), "1024 is power of 2");

                runner.Assert(!DspUtils.IsPowerOf2(3), "3 is not power of 2");
                runner.Assert(!DspUtils.IsPowerOf2(5), "5 is not power of 2");
                runner.Assert(!DspUtils.IsPowerOf2(1023), "1023 is not power of 2");
                runner.Assert(!DspUtils.IsPowerOf2(3000), "3000 is not power of 2");
                runner.Assert(!DspUtils.IsPowerOf2(0), "0 is not power of 2");
                runner.Assert(!DspUtils.IsPowerOf2(-1), "Negative is not power of 2");
            });
        }

        private void TestZeroPad()
        {
            runner.RunTest("DspUtils: ZeroPad - basic", () =>
            {
                double[] input = new double[] { 1.0, 2.0, 3.0 };
                double[] padded = DspUtils.ZeroPad(input, 8);

                runner.AssertEqual(8, padded.Length, 1e-10, "Output length");
                runner.AssertEqual(1.0, padded[0], 1e-10, "First element");
                runner.AssertEqual(2.0, padded[1], 1e-10, "Second element");
                runner.AssertEqual(3.0, padded[2], 1e-10, "Third element");
                runner.AssertEqual(0.0, padded[3], 1e-10, "Fourth element (zero)");
                runner.AssertEqual(0.0, padded[7], 1e-10, "Last element (zero)");
            });

            runner.RunTest("DspUtils: ZeroPad - same size", () =>
            {
                double[] input = new double[] { 1.0, 2.0, 3.0 };
                double[] padded = DspUtils.ZeroPad(input, 3);

                runner.AssertEqual(3, padded.Length, 1e-10, "Output length");
                runner.AssertEqual(1.0, padded[0], 1e-10, "First element");
                runner.AssertEqual(2.0, padded[1], 1e-10, "Second element");
                runner.AssertEqual(3.0, padded[2], 1e-10, "Third element");
            });

            runner.RunTest("DspUtils: ZeroPad - 3000 to 4096", () =>
            {
                double[] input = new double[3000];
                for (int i = 0; i < 3000; i++)
                {
                    input[i] = i + 1.0;
                }
                double[] padded = DspUtils.ZeroPad(input, 4096);

                runner.AssertEqual(4096, padded.Length, 1e-10, "Output length");
                runner.AssertEqual(1.0, padded[0], 1e-10, "First element");
                runner.AssertEqual(3000.0, padded[2999], 1e-10, "Last original element");
                runner.AssertEqual(0.0, padded[3000], 1e-10, "First padded zero");
                runner.AssertEqual(0.0, padded[4095], 1e-10, "Last padded zero");
            });
        }

        private void TestToComplex()
        {
            runner.RunTest("DspUtils: ToComplex", () =>
            {
                double[] input = new double[] { 1.0, 2.0, 3.0, -4.0 };
                Complex[] output = DspUtils.ToComplex(input);

                runner.AssertEqual(4, output.Length, 1e-10, "Output length");
                runner.AssertEqual(1.0, output[0].Re, 1e-10, "First real");
                runner.AssertEqual(0.0, output[0].Im, 1e-10, "First imag");
                runner.AssertEqual(2.0, output[1].Re, 1e-10, "Second real");
                runner.AssertEqual(0.0, output[1].Im, 1e-10, "Second imag");
                runner.AssertEqual(-4.0, output[3].Re, 1e-10, "Last real");
                runner.AssertEqual(0.0, output[3].Im, 1e-10, "Last imag");
            });
        }

        private void TestMagnitudeSquared()
        {
            runner.RunTest("DspUtils: MagnitudeSquared", () =>
            {
                Complex[] input = new Complex[]
                {
                    new Complex(3.0, 4.0),   // |z|² = 25
                    new Complex(1.0, 0.0),   // |z|² = 1
                    new Complex(0.0, 1.0),   // |z|² = 1
                    new Complex(5.0, 12.0)   // |z|² = 169
                };

                double[] power = DspUtils.MagnitudeSquared(input, 4);

                runner.AssertEqual(4, power.Length, 1e-10, "Output length");
                runner.AssertEqual(25.0, power[0], 1e-9, "First power");
                runner.AssertEqual(1.0, power[1], 1e-9, "Second power");
                runner.AssertEqual(1.0, power[2], 1e-9, "Third power");
                runner.AssertEqual(169.0, power[3], 1e-9, "Fourth power");
            });
        }

        private void TestPowerSpectrum()
        {
            runner.RunTest("DspUtils: PowerSpectrum", () =>
            {
                // Create a simple 8-point spectrum
                Complex[] input = new Complex[8];
                for (int i = 0; i < 8; i++)
                {
                    input[i] = new Complex(i + 1.0, 0.0);
                }

                double[] power = DspUtils.PowerSpectrum(input);

                // One-sided spectrum should have N/2 + 1 = 5 bins
                runner.AssertEqual(5, power.Length, 1e-10, "Output length");
                runner.AssertEqual(1.0, power[0], 1e-9, "Bin 0");
                runner.AssertEqual(4.0, power[1], 1e-9, "Bin 1");
                runner.AssertEqual(9.0, power[2], 1e-9, "Bin 2");
                runner.AssertEqual(16.0, power[3], 1e-9, "Bin 3");
                runner.AssertEqual(25.0, power[4], 1e-9, "Bin 4 (Nyquist)");
            });
        }

        private void TestFrequencyAxis()
        {
            runner.RunTest("DspUtils: FrequencyAxis", () =>
            {
                int nfft = 1024;
                double fs = 1000.0; // 1 kHz sampling rate
                double[] freqs = DspUtils.FrequencyAxis(nfft, fs);

                // One-sided: N/2 + 1 = 513 bins
                runner.AssertEqual(513, freqs.Length, 1e-10, "Number of frequency bins");

                // Check specific frequencies
                runner.AssertEqual(0.0, freqs[0], 1e-9, "DC bin");

                double df = fs / nfft; // ~0.9766 Hz
                runner.AssertEqual(df, freqs[1], 1e-9, "First bin");
                runner.AssertEqual(fs / 2.0, freqs[512], 1e-6, "Nyquist bin (500 Hz)");
            });

            runner.RunTest("DspUtils: FrequencyAxis - 3000→4096 case", () =>
            {
                int nfft = 4096;
                double fs = 1000.0;
                double[] freqs = DspUtils.FrequencyAxis(nfft, fs);

                runner.AssertEqual(2049, freqs.Length, 1e-10, "Number of bins");
                runner.AssertEqual(0.0, freqs[0], 1e-9, "DC");
                runner.AssertEqual(fs / nfft, freqs[1], 1e-9, "Resolution ~0.244 Hz");
                runner.AssertEqual(500.0, freqs[2048], 1e-6, "Nyquist");
            });
        }

        private void TestRMSE()
        {
            runner.RunTest("DspUtils: RMSE - identical arrays", () =>
            {
                double[] a = new double[] { 1.0, 2.0, 3.0, 4.0 };
                double[] b = new double[] { 1.0, 2.0, 3.0, 4.0 };
                double rmse = DspUtils.RMSE(a, b);
                runner.AssertEqual(0.0, rmse, 1e-10, "RMSE of identical arrays");
            });

            runner.RunTest("DspUtils: RMSE - different arrays", () =>
            {
                double[] a = new double[] { 1.0, 2.0, 3.0 };
                double[] b = new double[] { 2.0, 3.0, 4.0 };
                double rmse = DspUtils.RMSE(a, b);
                // Each element differs by 1, so RMSE = sqrt(1²+1²+1²)/3) = 1
                runner.AssertEqual(1.0, rmse, 1e-10, "RMSE calculation");
            });

            runner.RunTest("DspUtils: RMSE - complex arrays", () =>
            {
                Complex[] a = new Complex[]
                {
                    new Complex(1.0, 0.0),
                    new Complex(2.0, 0.0),
                    new Complex(3.0, 0.0)
                };
                Complex[] b = new Complex[]
                {
                    new Complex(1.0, 0.0),
                    new Complex(2.0, 0.0),
                    new Complex(3.0, 0.0)
                };
                double rmse = DspUtils.RMSE(a, b);
                runner.AssertEqual(0.0, rmse, 1e-10, "RMSE of identical complex arrays");
            });
        }
    }
}
