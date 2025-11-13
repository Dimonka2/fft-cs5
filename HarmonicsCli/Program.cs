using System;
using System.IO;
using FftCore;

namespace HarmonicsCli
{
    class Program
    {
        static int Main(string[] args)
        {
            try
            {
                // Parse command-line arguments
                CommandLineArgs parsedArgs = ArgumentParser.Parse(args);

                // Show help if requested
                if (parsedArgs.ShowHelp || args.Length == 0)
                {
                    Console.WriteLine(ArgumentParser.GetUsage());
                    return 0;
                }

                // Validate required arguments
                if (string.IsNullOrEmpty(parsedArgs.CsvPath))
                {
                    Console.WriteLine("Error: --csv argument is required");
                    Console.WriteLine();
                    Console.WriteLine(ArgumentParser.GetUsage());
                    return 1;
                }

                // Run analysis
                return RunAnalysis(parsedArgs);
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                Console.WriteLine();
                Console.WriteLine(ArgumentParser.GetUsage());
                return 1;
            }
            catch (FileNotFoundException ex)
            {
                Console.WriteLine("Error: File not found - " + ex.FileName);
                return 2;
            }
            catch (InvalidDataException ex)
            {
                Console.WriteLine("Error: Invalid CSV data - " + ex.Message);
                return 3;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                return 4;
            }
        }

        static int RunAnalysis(CommandLineArgs args)
        {
            // Step 1: Read CSV file
            SignalData data = CsvReader.ReadCsv(
                args.CsvPath,
                args.SamplingRate,
                args.ColumnIndex,
                args.SkipRows);

            if (data.Samples.Length < 16)
            {
                Console.WriteLine("Предупреждение: сигнал слишком короткий (N < 16), низкое разрешение");
            }

            // Step 2: Zero-pad to next power of 2
            int nfft = DspUtils.NextPow2(data.Samples.Length);
            double[] signal = DspUtils.ZeroPad(data.Samples, nfft);

            // Step 3: Apply windowing (unless disabled)
            if (!args.NoWindow)
            {
                Windows.Hann(signal);
            }

            // Step 4: FFT
            Complex[] spectrum = Fft.TransformReal(signal);

            // Step 5: Compute power spectrum
            double[] power = DspUtils.PowerSpectrum(spectrum);

            // Step 6: Check for significant content
            if (!PeakPicker.HasSignificantContent(power))
            {
                Console.WriteLine("Сигнал не содержит значимого спектрального содержания");
                return 0;
            }

            // Step 7: Check DC dominance
            double dcPercent = PeakPicker.GetDCPercentage(power);
            if (dcPercent > 20.0)
            {
                Console.WriteLine(string.Format(
                    "Предупреждение: постоянная составляющая = {0:F1}% (исключена из рейтинга)",
                    dcPercent));
            }

            // Step 8: Find top 4 harmonics
            SpectralPeak[] peaks = PeakPicker.FindTopHarmonics(
                power,
                data.SamplingRate,
                nfft,
                count: 4,
                minSpacing: 2);

            if (peaks.Length == 0)
            {
                Console.WriteLine("Не найдено значимых гармоник");
                return 0;
            }

            // Step 9: Output results
            for (int i = 0; i < peaks.Length; i++)
            {
                Console.WriteLine(string.Format(
                    "гармоника {0}: {1:F1} Гц — {2:F0}%",
                    i + 1,
                    peaks[i].FrequencyHz,
                    peaks[i].PowerPercent));
            }

            return 0;
        }
    }
}

