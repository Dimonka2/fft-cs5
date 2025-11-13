using System;

namespace FftTests
{
    /// <summary>
    /// Main entry point for test execution
    /// </summary>
    class Program
    {
        static int Main(string[] args)
        {
            Console.WriteLine("========================================");
            Console.WriteLine("FFT Core Test Suite");
            Console.WriteLine("========================================");

            TestRunner runner = new TestRunner();

            // Run all test suites
            ComplexTests complexTests = new ComplexTests(runner);
            complexTests.RunAll();

            DspUtilsTests dspTests = new DspUtilsTests(runner);
            dspTests.RunAll();

            FftTests fftTests = new FftTests(runner);
            fftTests.RunAll();

            WindowTests windowTests = new WindowTests(runner);
            windowTests.RunAll();

            PeakPickerTests peakTests = new PeakPickerTests(runner);
            peakTests.RunAll();

            CsvReaderTests csvTests = new CsvReaderTests(runner);
            csvTests.RunAll();

            // Print summary
            runner.PrintSummary();

            return runner.GetExitCode();
        }
    }
}
