using System;
using System.Collections.Generic;

namespace HarmonicsCli
{
    /// <summary>
    /// Parsed command-line arguments
    /// </summary>
    public class CommandLineArgs
    {
        public string CsvPath { get; set; }
        public double SamplingRate { get; set; }
        public int ColumnIndex { get; set; }
        public int SkipRows { get; set; }
        public bool NoWindow { get; set; }
        public bool ShowHelp { get; set; }

        public CommandLineArgs()
        {
            CsvPath = null;
            SamplingRate = 0.0;
            ColumnIndex = -1;
            SkipRows = 0;
            NoWindow = false;
            ShowHelp = false;
        }
    }

    /// <summary>
    /// Command-line argument parser
    /// </summary>
    public static class ArgumentParser
    {
        public static CommandLineArgs Parse(string[] args)
        {
            CommandLineArgs result = new CommandLineArgs();

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];

                if (arg == "--help" || arg == "-h" || arg == "/?")
                {
                    result.ShowHelp = true;
                    return result;
                }
                else if (arg == "--csv")
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("--csv requires a path argument");
                    }
                    result.CsvPath = args[++i];
                }
                else if (arg == "--fs")
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("--fs requires a numeric argument");
                    }
                    double fs;
                    if (!double.TryParse(args[++i], out fs))
                    {
                        throw new ArgumentException("--fs must be a valid number");
                    }
                    if (fs <= 0)
                    {
                        throw new ArgumentException("--fs must be positive");
                    }
                    result.SamplingRate = fs;
                }
                else if (arg == "--col")
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("--col requires a numeric argument");
                    }
                    int col;
                    if (!int.TryParse(args[++i], out col))
                    {
                        throw new ArgumentException("--col must be a valid integer");
                    }
                    if (col < 0)
                    {
                        throw new ArgumentException("--col must be non-negative");
                    }
                    result.ColumnIndex = col;
                }
                else if (arg == "--skip")
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("--skip requires a numeric argument");
                    }
                    int skip;
                    if (!int.TryParse(args[++i], out skip))
                    {
                        throw new ArgumentException("--skip must be a valid integer");
                    }
                    if (skip < 0)
                    {
                        throw new ArgumentException("--skip must be non-negative");
                    }
                    result.SkipRows = skip;
                }
                else if (arg == "--no-window")
                {
                    result.NoWindow = true;
                }
                else
                {
                    throw new ArgumentException(string.Format("Unknown argument: {0}", arg));
                }
            }

            return result;
        }

        public static string GetUsage()
        {
            return @"FFT Harmonics Analyzer v1.0

Usage:
  HarmonicsCli.exe --csv <path> --fs <Hz> [options]

Required:
  --csv <path>      Path to CSV file

Optional:
  --fs <Hz>         Sampling frequency in Hz (required for single-column CSV)
  --col <index>     Column index for signal values (default: auto-detect)
  --skip <n>        Number of header rows to skip (default: 0)
  --no-window       Disable Hann windowing
  --help, -h, /?    Show this help message

CSV Formats:
  Single column:    One value per line (requires --fs)
  Two columns:      time,value per line (auto-detects fs from time)

Output:
  гармоника 1: <freq> Гц — <power>%
  гармоника 2: <freq> Гц — <power>%
  гармоника 3: <freq> Гц — <power>%
  гармоника 4: <freq> Гц — <power>%

Examples:
  HarmonicsCli.exe --csv signal.csv --fs 1000
  HarmonicsCli.exe --csv data.csv --fs 48000 --skip 1
  HarmonicsCli.exe --csv timeseries.csv --no-window
";
        }
    }
}
