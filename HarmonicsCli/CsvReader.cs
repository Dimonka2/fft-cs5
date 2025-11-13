using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace HarmonicsCli
{
    /// <summary>
    /// Container for signal data loaded from CSV
    /// </summary>
    public class SignalData
    {
        /// <summary>
        /// Signal samples
        /// </summary>
        public double[] Samples { get; set; }

        /// <summary>
        /// Sampling frequency in Hz
        /// </summary>
        public double SamplingRate { get; set; }

        /// <summary>
        /// Original number of samples (before any processing)
        /// </summary>
        public int OriginalLength { get; set; }

        /// <summary>
        /// Whether sampling rate was derived from time column
        /// </summary>
        public bool SamplingRateDerived { get; set; }

        public SignalData(double[] samples, double samplingRate)
        {
            Samples = samples;
            SamplingRate = samplingRate;
            OriginalLength = samples.Length;
            SamplingRateDerived = false;
        }
    }

    /// <summary>
    /// CSV file reader for signal data
    /// </summary>
    public static class CsvReader
    {
        /// <summary>
        /// Reads signal data from CSV file
        /// </summary>
        /// <param name="filePath">Path to CSV file</param>
        /// <param name="samplingRate">Sampling rate in Hz (required for single-column format)</param>
        /// <param name="columnIndex">Column index to read (default -1 for auto-detect)</param>
        /// <param name="skipRows">Number of header rows to skip</param>
        /// <returns>SignalData object</returns>
        public static SignalData ReadCsv(
            string filePath,
            double samplingRate = 0.0,
            int columnIndex = -1,
            int skipRows = 0)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentException("File path cannot be null or empty", "filePath");
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("CSV file not found", filePath);
            }

            if (skipRows < 0)
            {
                throw new ArgumentException("Skip rows cannot be negative", "skipRows");
            }

            // Read all lines
            string[] lines = File.ReadAllLines(filePath);

            if (lines.Length <= skipRows)
            {
                throw new InvalidDataException(
                    string.Format("File has only {0} lines, cannot skip {1} rows",
                        lines.Length, skipRows));
            }

            // Skip header rows
            List<string> dataLines = new List<string>();
            for (int i = skipRows; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (!string.IsNullOrWhiteSpace(line))
                {
                    dataLines.Add(line);
                }
            }

            if (dataLines.Count == 0)
            {
                throw new InvalidDataException("No data rows found in CSV file");
            }

            // Detect format from first data line
            string firstLine = dataLines[0];
            int numColumns = CountColumns(firstLine);

            if (numColumns == 0)
            {
                throw new InvalidDataException("Could not parse CSV format");
            }

            // Parse based on number of columns
            if (numColumns == 1)
            {
                return ParseSingleColumn(dataLines, samplingRate, skipRows);
            }
            else if (numColumns >= 2)
            {
                return ParseTwoColumn(dataLines, samplingRate, columnIndex, skipRows);
            }
            else
            {
                throw new InvalidDataException(
                    string.Format("Unsupported CSV format: {0} columns", numColumns));
            }
        }

        /// <summary>
        /// Counts number of columns in a CSV line
        /// </summary>
        private static int CountColumns(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return 0;
            }

            // Try comma separator
            string[] parts = line.Split(',');
            if (parts.Length > 1)
            {
                return parts.Length;
            }

            // Try space/tab separator
            parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length;
        }

        /// <summary>
        /// Parses single-column CSV (values only)
        /// </summary>
        private static SignalData ParseSingleColumn(
            List<string> lines,
            double samplingRate,
            int skipRows)
        {
            if (samplingRate <= 0)
            {
                throw new ArgumentException(
                    "Sampling rate must be specified for single-column CSV format",
                    "samplingRate");
            }

            List<double> samples = new List<double>();

            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i].Trim();
                double value;

                if (!TryParseDouble(line, out value))
                {
                    throw new InvalidDataException(
                        string.Format("Invalid numeric value at line {0}: '{1}'",
                            skipRows + i + 1, line));
                }

                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    throw new InvalidDataException(
                        string.Format("NaN or Infinity at line {0}",
                            skipRows + i + 1));
                }

                samples.Add(value);
            }

            if (samples.Count == 0)
            {
                throw new InvalidDataException("No valid samples found");
            }

            return new SignalData(samples.ToArray(), samplingRate)
            {
                SamplingRateDerived = false
            };
        }

        /// <summary>
        /// Parses two-column CSV (time, value)
        /// </summary>
        private static SignalData ParseTwoColumn(
            List<string> lines,
            double samplingRate,
            int columnIndex,
            int skipRows)
        {
            List<double> times = new List<double>();
            List<double> samples = new List<double>();

            // Auto-detect column indices if not specified
            int timeCol = 0;
            int valueCol = 1;

            if (columnIndex >= 0)
            {
                valueCol = columnIndex;
                timeCol = (columnIndex == 0) ? 1 : 0;
            }

            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i].Trim();
                string[] parts = SplitCsvLine(line);

                if (parts.Length < 2)
                {
                    throw new InvalidDataException(
                        string.Format("Expected 2 columns at line {0}, got {1}",
                            skipRows + i + 1, parts.Length));
                }

                double time, value;

                if (!TryParseDouble(parts[timeCol], out time))
                {
                    throw new InvalidDataException(
                        string.Format("Invalid time value at line {0}: '{1}'",
                            skipRows + i + 1, parts[timeCol]));
                }

                if (!TryParseDouble(parts[valueCol], out value))
                {
                    throw new InvalidDataException(
                        string.Format("Invalid signal value at line {0}: '{1}'",
                            skipRows + i + 1, parts[valueCol]));
                }

                if (double.IsNaN(time) || double.IsInfinity(time) ||
                    double.IsNaN(value) || double.IsInfinity(value))
                {
                    throw new InvalidDataException(
                        string.Format("NaN or Infinity at line {0}",
                            skipRows + i + 1));
                }

                times.Add(time);
                samples.Add(value);
            }

            if (samples.Count == 0)
            {
                throw new InvalidDataException("No valid samples found");
            }

            // Derive sampling rate from time column if not provided
            bool derived = false;
            if (samplingRate <= 0)
            {
                samplingRate = DeriveSamplingRate(times, out derived);
            }

            SignalData data = new SignalData(samples.ToArray(), samplingRate)
            {
                SamplingRateDerived = derived
            };

            return data;
        }

        /// <summary>
        /// Splits CSV line handling commas and spaces
        /// </summary>
        private static string[] SplitCsvLine(string line)
        {
            // Try comma first
            if (line.Contains(","))
            {
                string[] parts = line.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    parts[i] = parts[i].Trim();
                }
                return parts;
            }

            // Fall back to space/tab
            return line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// Derives sampling rate from time column
        /// </summary>
        private static double DeriveSamplingRate(List<double> times, out bool derived)
        {
            derived = false;

            if (times.Count < 2)
            {
                throw new InvalidDataException(
                    "Need at least 2 time samples to derive sampling rate");
            }

            // Compute time differences
            List<double> diffs = new List<double>();
            for (int i = 1; i < times.Count; i++)
            {
                double dt = times[i] - times[i - 1];
                if (dt <= 0)
                {
                    throw new InvalidDataException(
                        string.Format("Non-increasing time values at sample {0}: {1} -> {2}",
                            i, times[i - 1], times[i]));
                }
                diffs.Add(dt);
            }

            // Check uniformity
            double meanDt = Mean(diffs);
            double maxDeviation = 0.0;

            for (int i = 0; i < diffs.Count; i++)
            {
                double deviation = Math.Abs(diffs[i] - meanDt) / meanDt;
                if (deviation > maxDeviation)
                {
                    maxDeviation = deviation;
                }
            }

            // Require < 0.1% deviation for uniform sampling
            if (maxDeviation > 0.001)
            {
                throw new InvalidDataException(
                    string.Format("Non-uniform sampling detected: max deviation {0:F4}% (limit 0.1%)",
                        maxDeviation * 100.0));
            }

            derived = true;
            return 1.0 / meanDt;
        }

        /// <summary>
        /// Tries to parse a double value (handles various formats)
        /// </summary>
        private static bool TryParseDouble(string str, out double value)
        {
            return double.TryParse(str,
                NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out value);
        }

        /// <summary>
        /// Computes mean of a list
        /// </summary>
        private static double Mean(List<double> values)
        {
            if (values.Count == 0)
            {
                return 0.0;
            }

            double sum = 0.0;
            for (int i = 0; i < values.Count; i++)
            {
                sum += values[i];
            }

            return sum / values.Count;
        }
    }
}
