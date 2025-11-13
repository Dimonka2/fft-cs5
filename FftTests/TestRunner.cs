using System;

namespace FftTests
{
    /// <summary>
    /// Simple test harness for FFT core algorithms.
    /// Provides a lightweight testing framework without external dependencies.
    /// </summary>
    public class TestRunner
    {
        private int passedTests = 0;
        private int failedTests = 0;

        public void RunTest(string testName, Action testMethod)
        {
            try
            {
                testMethod();
                passedTests++;
                Console.WriteLine("[PASS] " + testName);
            }
            catch (Exception ex)
            {
                failedTests++;
                Console.WriteLine("[FAIL] " + testName);
                Console.WriteLine("       " + ex.Message);
            }
        }

        public void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("Assertion failed: " + message);
            }
        }

        public void AssertEqual(double expected, double actual, double tolerance, string message)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                throw new Exception(string.Format(
                    "Assertion failed: {0}. Expected {1}, got {2} (tolerance {3})",
                    message, expected, actual, tolerance));
            }
        }

        public void PrintSummary()
        {
            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("Test Summary:");
            Console.WriteLine("  Passed: " + passedTests);
            Console.WriteLine("  Failed: " + failedTests);
            Console.WriteLine("  Total:  " + (passedTests + failedTests));
            Console.WriteLine("========================================");
        }

        public int GetExitCode()
        {
            return failedTests > 0 ? 1 : 0;
        }
    }
}
