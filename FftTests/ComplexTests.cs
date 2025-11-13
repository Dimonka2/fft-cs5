using System;
using FftCore;

namespace FftTests
{
    /// <summary>
    /// Tests for Complex number struct
    /// </summary>
    public class ComplexTests
    {
        private TestRunner runner;

        public ComplexTests(TestRunner runner)
        {
            this.runner = runner;
        }

        public void RunAll()
        {
            Console.WriteLine("\n=== Complex Number Tests ===");
            TestConstruction();
            TestAddition();
            TestSubtraction();
            TestMultiplication();
            TestDivision();
            TestConjugate();
            TestMagnitude();
            TestPolar();
            TestConstants();
            TestToString();
        }

        private void TestConstruction()
        {
            runner.RunTest("Complex: Construction", () =>
            {
                Complex c = new Complex(3.0, 4.0);
                runner.AssertEqual(3.0, c.Re, 1e-10, "Real part");
                runner.AssertEqual(4.0, c.Im, 1e-10, "Imaginary part");
            });
        }

        private void TestAddition()
        {
            runner.RunTest("Complex: Addition", () =>
            {
                Complex a = new Complex(1.0, 2.0);
                Complex b = new Complex(3.0, 4.0);
                Complex c = a + b;
                runner.AssertEqual(4.0, c.Re, 1e-10, "Real part");
                runner.AssertEqual(6.0, c.Im, 1e-10, "Imaginary part");
            });
        }

        private void TestSubtraction()
        {
            runner.RunTest("Complex: Subtraction", () =>
            {
                Complex a = new Complex(5.0, 7.0);
                Complex b = new Complex(2.0, 3.0);
                Complex c = a - b;
                runner.AssertEqual(3.0, c.Re, 1e-10, "Real part");
                runner.AssertEqual(4.0, c.Im, 1e-10, "Imaginary part");
            });
        }

        private void TestMultiplication()
        {
            runner.RunTest("Complex: Multiplication", () =>
            {
                Complex a = new Complex(2.0, 3.0);
                Complex b = new Complex(4.0, 5.0);
                Complex c = a * b;
                // (2+3i)(4+5i) = 8+10i+12i+15i² = 8+22i-15 = -7+22i
                runner.AssertEqual(-7.0, c.Re, 1e-10, "Real part");
                runner.AssertEqual(22.0, c.Im, 1e-10, "Imaginary part");
            });
        }

        private void TestDivision()
        {
            runner.RunTest("Complex: Division", () =>
            {
                Complex a = new Complex(3.0, 4.0);
                Complex b = new Complex(1.0, 2.0);
                Complex c = a / b;
                // (3+4i)/(1+2i) = (3+4i)(1-2i)/(1+4) = (3-6i+4i-8i²)/5 = (11-2i)/5
                runner.AssertEqual(11.0 / 5.0, c.Re, 1e-10, "Real part");
                runner.AssertEqual(-2.0 / 5.0, c.Im, 1e-10, "Imaginary part");
            });
        }

        private void TestConjugate()
        {
            runner.RunTest("Complex: Conjugate", () =>
            {
                Complex a = new Complex(3.0, 4.0);
                Complex b = a.Conjugate();
                runner.AssertEqual(3.0, b.Re, 1e-10, "Real part unchanged");
                runner.AssertEqual(-4.0, b.Im, 1e-10, "Imaginary part negated");
            });
        }

        private void TestMagnitude()
        {
            runner.RunTest("Complex: Magnitude", () =>
            {
                Complex a = new Complex(3.0, 4.0);
                runner.AssertEqual(5.0, a.Magnitude, 1e-10, "Magnitude (3-4-5 triangle)");
                runner.AssertEqual(25.0, a.MagnitudeSquared, 1e-10, "Magnitude squared");
            });
        }

        private void TestPolar()
        {
            runner.RunTest("Complex: Polar conversion", () =>
            {
                double mag = 5.0;
                double phase = Math.PI / 4.0; // 45 degrees
                Complex c = Complex.FromPolar(mag, phase);

                runner.AssertEqual(mag, c.Magnitude, 1e-9, "Magnitude preserved");
                runner.AssertEqual(phase, c.Phase, 1e-9, "Phase preserved");

                // Check rectangular coordinates
                double expectedRe = mag * Math.Cos(phase);
                double expectedIm = mag * Math.Sin(phase);
                runner.AssertEqual(expectedRe, c.Re, 1e-9, "Real part");
                runner.AssertEqual(expectedIm, c.Im, 1e-9, "Imaginary part");
            });
        }

        private void TestConstants()
        {
            runner.RunTest("Complex: Constants", () =>
            {
                runner.AssertEqual(0.0, Complex.Zero.Re, 1e-10, "Zero real");
                runner.AssertEqual(0.0, Complex.Zero.Im, 1e-10, "Zero imag");

                runner.AssertEqual(1.0, Complex.One.Re, 1e-10, "One real");
                runner.AssertEqual(0.0, Complex.One.Im, 1e-10, "One imag");

                runner.AssertEqual(0.0, Complex.I.Re, 1e-10, "I real");
                runner.AssertEqual(1.0, Complex.I.Im, 1e-10, "I imag");

                // Verify i² = -1
                Complex iSquared = Complex.I * Complex.I;
                runner.AssertEqual(-1.0, iSquared.Re, 1e-10, "i² = -1 (real)");
                runner.AssertEqual(0.0, iSquared.Im, 1e-10, "i² = -1 (imag)");
            });
        }

        private void TestToString()
        {
            runner.RunTest("Complex: ToString", () =>
            {
                Complex a = new Complex(3.0, 4.0);
                string s = a.ToString();
                runner.Assert(s.Contains("3") && s.Contains("4"), "String contains both parts");

                Complex b = new Complex(3.0, -4.0);
                string s2 = b.ToString();
                runner.Assert(s2.Contains("3") && s2.Contains("4"), "String handles negative imaginary");
            });
        }
    }
}
