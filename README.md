# FFT Harmonics Analyzer

A C# 5.0 (.NET Framework 4.5) implementation of FFT-based harmonic analysis for signal processing.

## Overview

This project provides:
- **FftCore**: Core FFT and DSP algorithms (in-place radix-2 Cooley-Tukey)
- **HarmonicsCli**: Command-line tool for analyzing CSV signal data
- **FftTests**: Comprehensive test suite for FFT correctness

## Features

- Fast in-place FFT/IFFT (O(N log N) complexity)
- Support for power-of-2 sizes (512, 1024, 2048) and arbitrary sizes via zero-padding (e.g., 3000)
- Hann windowing for spectral leakage reduction
- Peak detection with quadratic interpolation
- Flexible CSV input (single column or time,value pairs)
- No external dependencies - pure C# implementation

## Project Structure

```
FftHarmonics.sln
├── FftCore/              # Core FFT library
│   ├── Complex.cs        # Complex number struct (planned)
│   ├── Fft.cs            # FFT/IFFT implementation (planned)
│   ├── Windows.cs        # Windowing functions (planned)
│   └── DspUtils.cs       # DSP utilities (planned)
├── HarmonicsCli/         # CLI application
│   ├── Program.cs        # Entry point
│   ├── CsvReader.cs      # CSV parser (planned)
│   └── PeakPicker.cs     # Peak detection (planned)
└── FftTests/             # Test suite
    ├── TestRunner.cs     # Simple test harness
    ├── FftTests.cs       # FFT tests (planned)
    └── SpectralTests.cs  # Integration tests (planned)
```

## Building the Project

### Prerequisites
- .NET Framework 4.5 or higher
- Visual Studio 2013+ or MSBuild 12.0+

### Build Instructions

**Using MSBuild (command line):**
```bash
cd C:\Users\dgultyae\source\repos\fft-cs5
msbuild FftHarmonics.sln /p:Configuration=Release
```

**Using Visual Studio:**
1. Open `FftHarmonics.sln`
2. Build → Build Solution (Ctrl+Shift+B)

### Output Locations
- **FftCore.dll**: `FftCore\bin\Debug\FftCore.dll`
- **HarmonicsCli.exe**: `HarmonicsCli\bin\Debug\HarmonicsCli.exe`
- **FftTests.dll**: `FftTests\bin\Debug\FftTests.dll`

## Usage (Coming Soon)

```bash
HarmonicsCli.exe --csv signal.csv --fs 1000

# Output:
# гармоника 1: 71.3 Гц — 70%
# гармоника 2: 142.6 Гц — 24%
# гармоника 3: 285.2 Гц — 4%
# гармоника 4: 851.5 Гц — 1%
```

### Command-Line Options
- `--csv <path>`: Path to CSV file (required)
- `--fs <Hz>`: Sampling frequency (required for single-column CSV)
- `--col <index>`: Column index for signal values (default: auto-detect)
- `--skip <n>`: Number of header rows to skip (default: 0)
- `--no-window`: Disable Hann windowing

## Supported CSV Formats

**Single column (values only):**
```
1.234
5.678
-2.345
```

**Two columns (time, value):**
```
0.000,1.234
0.001,5.678
0.002,-2.345
```

**With header:**
```
Time,Signal
0.000,1.234
```
(Use `--skip 1` to skip header)

## Running Tests (Coming Soon)

Tests will be run using the custom TestRunner framework:
```bash
FftTests.exe
```

## Implementation Status

### Phase 1: Project Setup ✅ COMPLETE
- [x] Solution and project structure
- [x] .NET 4.5 targeting
- [x] Project references configured
- [x] Basic test harness

### Phase 2: Complex & DSP Utilities (Next)
- [ ] Complex number struct
- [ ] DSP utility functions
- [ ] Unit tests

### Phase 3: Core FFT (Critical)
- [ ] Bit-reversal permutation
- [ ] Butterfly algorithm
- [ ] Forward/inverse FFT
- [ ] Correctness tests

### Phases 4-9: (Planned)
See `docs/roadmap.md` for detailed implementation plan.

## Documentation

- **[Technical Specifications](docs/specifications.md)** - Detailed API and algorithm specs
- **[Implementation Roadmap](docs/roadmap.md)** - Development phases and progress tracking
- **[Original Plan](docs/plan.md)** - Initial project requirements

## Technical Details

**FFT Algorithm:**
- In-place radix-2 Cooley-Tukey
- Iterative (non-recursive) implementation
- Precomputed twiddle factors
- Double precision floating-point

**Performance Targets:**
- N=1024: < 2 ms
- N=4096: < 10 ms
- Memory: O(N) working set

**Numerical Accuracy:**
- Round-trip RMSE: < 1e-9
- Parseval's theorem: < 0.1% error

## License

Copyright © 2025. Implementation for educational and research purposes.

## Contributing

This is currently a solo implementation project following the roadmap in `docs/roadmap.md`.

## Contact

For issues or questions, please refer to the project documentation in the `docs/` directory.
