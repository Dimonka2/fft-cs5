using System;
using System.IO;
using HarmonicsCli;

namespace FftTests
{
    /// <summary>
    /// Tests for CSV reader
    /// </summary>
    public class CsvReaderTests
    {
        private TestRunner runner;
        private const double TOLERANCE = 1e-9;

        public CsvReaderTests(TestRunner runner)
        {
            this.runner = runner;
        }

        public void RunAll()
        {
            Console.WriteLine("\n=== CSV Reader Tests ===");
            TestSingleColumn();
            TestTwoColumnTimeValue();
            TestHeaderSkipping();
            TestInvalidData();
            TestNonUniformSampling();
        }

        private void TestSingleColumn()
        {
            runner.RunTest("CsvReader: Single column format", () =>
            {
                string tempFile = Path.GetTempFileName();
                try
                {
                    // Write test CSV
                    File.WriteAllText(tempFile, "1.0\n2.0\n3.0\n-1.5\n0.5");

                    // Read with specified fs
                    SignalData data = CsvReader.ReadCsv(tempFile, samplingRate: 1000.0);

                    runner.AssertEqual(5, data.Samples.Length, TOLERANCE, "Sample count");
                    runner.AssertEqual(1000.0, data.SamplingRate, TOLERANCE, "Sampling rate");
                    runner.AssertEqual(1.0, data.Samples[0], TOLERANCE, "First sample");
                    runner.AssertEqual(0.5, data.Samples[4], TOLERANCE, "Last sample");
                    runner.Assert(!data.SamplingRateDerived, "Sampling rate not derived");
                }
                finally
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                }
            });
        }

        private void TestTwoColumnTimeValue()
        {
            runner.RunTest("CsvReader: Time-value format with auto fs", () =>
            {
                string tempFile = Path.GetTempFileName();
                try
                {
                    // Write test CSV with 1000 Hz sampling (dt = 0.001s)
                    string csv = "0.000,1.0\n0.001,2.0\n0.002,3.0\n0.003,-1.5\n0.004,0.5";
                    File.WriteAllText(tempFile, csv);

                    // Read without specifying fs (should derive it)
                    SignalData data = CsvReader.ReadCsv(tempFile);

                    runner.AssertEqual(5, data.Samples.Length, TOLERANCE, "Sample count");
                    runner.AssertEqual(1000.0, data.SamplingRate, 1.0, "Derived fs ≈ 1000 Hz");
                    runner.Assert(data.SamplingRateDerived, "Sampling rate was derived");
                    runner.AssertEqual(1.0, data.Samples[0], TOLERANCE, "First sample");
                    runner.AssertEqual(0.5, data.Samples[4], TOLERANCE, "Last sample");
                }
                finally
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                }
            });
        }

        private void TestHeaderSkipping()
        {
            runner.RunTest("CsvReader: Header skipping", () =>
            {
                string tempFile = Path.GetTempFileName();
                try
                {
                    // Write CSV with header
                    string csv = "Time,Signal\n0.000,1.0\n0.001,2.0\n0.002,3.0";
                    File.WriteAllText(tempFile, csv);

                    // Read with skip=1
                    SignalData data = CsvReader.ReadCsv(tempFile, skipRows: 1);

                    runner.AssertEqual(3, data.Samples.Length, TOLERANCE, "Sample count");
                    runner.AssertEqual(1.0, data.Samples[0], TOLERANCE, "First sample");
                }
                finally
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                }
            });
        }

        private void TestInvalidData()
        {
            runner.RunTest("CsvReader: Invalid data detection", () =>
            {
                string tempFile = Path.GetTempFileName();
                try
                {
                    // Write CSV with NaN
                    File.WriteAllText(tempFile, "1.0\nNaN\n3.0");

                    bool caughtException = false;
                    try
                    {
                        CsvReader.ReadCsv(tempFile, samplingRate: 1000.0);
                    }
                    catch (InvalidDataException)
                    {
                        caughtException = true;
                    }

                    runner.Assert(caughtException, "Detected NaN in CSV");
                }
                finally
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                }
            });
        }

        private void TestNonUniformSampling()
        {
            runner.RunTest("CsvReader: Non-uniform sampling detection", () =>
            {
                string tempFile = Path.GetTempFileName();
                try
                {
                    // Non-uniform time steps
                    string csv = "0.000,1.0\n0.001,2.0\n0.003,3.0"; // Jump from 0.001 to 0.003
                    File.WriteAllText(tempFile, csv);

                    bool caughtException = false;
                    try
                    {
                        CsvReader.ReadCsv(tempFile); // Try to derive fs
                    }
                    catch (InvalidDataException ex)
                    {
                        caughtException = ex.Message.Contains("Non-uniform");
                    }

                    runner.Assert(caughtException, "Detected non-uniform sampling");
                }
                finally
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                }
            });
        }
    }
}
