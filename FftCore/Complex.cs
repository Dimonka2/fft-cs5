using System;

namespace FftCore
{
    /// <summary>
    /// Represents a complex number with real and imaginary components.
    /// Provides basic arithmetic operations without external dependencies.
    /// </summary>
    public struct Complex
    {
        /// <summary>
        /// Real component
        /// </summary>
        public double Re;

        /// <summary>
        /// Imaginary component
        /// </summary>
        public double Im;

        /// <summary>
        /// Constructs a complex number with specified real and imaginary parts.
        /// </summary>
        public Complex(double re, double im)
        {
            Re = re;
            Im = im;
        }

        /// <summary>
        /// Gets the magnitude (absolute value) of the complex number.
        /// </summary>
        public double Magnitude
        {
            get { return Math.Sqrt(Re * Re + Im * Im); }
        }

        /// <summary>
        /// Gets the squared magnitude of the complex number.
        /// More efficient than Magnitude when only comparing magnitudes.
        /// </summary>
        public double MagnitudeSquared
        {
            get { return Re * Re + Im * Im; }
        }

        /// <summary>
        /// Gets the phase angle (argument) of the complex number in radians.
        /// </summary>
        public double Phase
        {
            get { return Math.Atan2(Im, Re); }
        }

        /// <summary>
        /// Returns the complex conjugate (negates imaginary part).
        /// </summary>
        public Complex Conjugate()
        {
            return new Complex(Re, -Im);
        }

        /// <summary>
        /// Creates a complex number from polar coordinates.
        /// </summary>
        /// <param name="magnitude">The magnitude (radius)</param>
        /// <param name="phase">The phase angle in radians</param>
        public static Complex FromPolar(double magnitude, double phase)
        {
            return new Complex(
                magnitude * Math.Cos(phase),
                magnitude * Math.Sin(phase)
            );
        }

        /// <summary>
        /// Addition operator
        /// </summary>
        public static Complex operator +(Complex a, Complex b)
        {
            return new Complex(a.Re + b.Re, a.Im + b.Im);
        }

        /// <summary>
        /// Subtraction operator
        /// </summary>
        public static Complex operator -(Complex a, Complex b)
        {
            return new Complex(a.Re - b.Re, a.Im - b.Im);
        }

        /// <summary>
        /// Multiplication operator
        /// </summary>
        public static Complex operator *(Complex a, Complex b)
        {
            return new Complex(
                a.Re * b.Re - a.Im * b.Im,
                a.Re * b.Im + a.Im * b.Re
            );
        }

        /// <summary>
        /// Scalar multiplication operator
        /// </summary>
        public static Complex operator *(Complex a, double scalar)
        {
            return new Complex(a.Re * scalar, a.Im * scalar);
        }

        /// <summary>
        /// Scalar multiplication operator (commutative)
        /// </summary>
        public static Complex operator *(double scalar, Complex a)
        {
            return new Complex(a.Re * scalar, a.Im * scalar);
        }

        /// <summary>
        /// Division operator
        /// </summary>
        public static Complex operator /(Complex a, Complex b)
        {
            double denominator = b.Re * b.Re + b.Im * b.Im;
            if (denominator == 0.0)
            {
                throw new DivideByZeroException("Cannot divide by zero complex number");
            }
            return new Complex(
                (a.Re * b.Re + a.Im * b.Im) / denominator,
                (a.Im * b.Re - a.Re * b.Im) / denominator
            );
        }

        /// <summary>
        /// Scalar division operator
        /// </summary>
        public static Complex operator /(Complex a, double scalar)
        {
            if (scalar == 0.0)
            {
                throw new DivideByZeroException("Cannot divide by zero");
            }
            return new Complex(a.Re / scalar, a.Im / scalar);
        }

        /// <summary>
        /// Unary negation operator
        /// </summary>
        public static Complex operator -(Complex a)
        {
            return new Complex(-a.Re, -a.Im);
        }

        /// <summary>
        /// Returns a string representation for debugging.
        /// </summary>
        public override string ToString()
        {
            if (Im >= 0)
            {
                return string.Format("{0} + {1}i", Re, Im);
            }
            else
            {
                return string.Format("{0} - {1}i", Re, -Im);
            }
        }

        /// <summary>
        /// Equality comparison
        /// </summary>
        public override bool Equals(object obj)
        {
            if (!(obj is Complex))
            {
                return false;
            }
            Complex other = (Complex)obj;
            return Re == other.Re && Im == other.Im;
        }

        /// <summary>
        /// Hash code for dictionary/set usage
        /// </summary>
        public override int GetHashCode()
        {
            return Re.GetHashCode() ^ Im.GetHashCode();
        }

        /// <summary>
        /// Zero constant
        /// </summary>
        public static readonly Complex Zero = new Complex(0, 0);

        /// <summary>
        /// One constant
        /// </summary>
        public static readonly Complex One = new Complex(1, 0);

        /// <summary>
        /// Imaginary unit constant (i)
        /// </summary>
        public static readonly Complex I = new Complex(0, 1);
    }
}
