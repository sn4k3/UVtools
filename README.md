# UVtools

[![License](https://img.shields.io/github/license/sn4k3/UVtools?style=for-the-badge)](https://github.com/sn4k3/UVtools/blob/master/LICENSE)
[![GitHub repo size](https://img.shields.io/github/repo-size/sn4k3/UVtools?style=for-the-badge)](#)
[![Code size](https://img.shields.io/github/languages/code-size/sn4k3/UVtools?style=for-the-badge)](#)
[![Total code](https://img.shields.io/tokei/lines/github/sn4k3/UVtools?style=for-the-badge)](#)
[![Nuget](https://img.shields.io/nuget/v/UVtools.Core?style=for-the-badge)](https://www.nuget.org/packages/UVtools.Core)
[![GitHub release (latest by date including pre-releases)](https://img.shields.io/github/v/release/sn4k3/UVtools?include_prereleases&style=for-the-badge)](https://github.com/sn4k3/UVtools/releases)
[![Downloads](https://img.shields.io/github/downloads/sn4k3/UVtools/total?style=for-the-badge)](https://github.com/sn4k3/UVtools/releases)
[![Chocolatey](https://img.shields.io/chocolatey/dt/uvtools?color=brown&label=Chocolatey&style=for-the-badge)](https://community.chocolatey.org/packages/uvtools)
[![GitHub Sponsors](https://img.shields.io/github/sponsors/sn4k3?color=red&style=for-the-badge)](https://github.com/sponsors/sn4k3)

## Download the latest version at:

### https://github.com/sn4k3/UVtools/releases/latest

## To auto-install on Windows (package manager):

- **Winget:** `winget install -e --id PTRTECH.UVtools`
- **Chocolatey:** `choco install -y uvtools`

**Note:** Winget is included on Windows 10 with recent updates and Windows 11 by default.

## To auto-install on Linux and macOS:

```bash
bash -c "$(curl -fsSL https://raw.githubusercontent.com/sn4k3/UVtools/master/Scripts/install-uvtools.sh)"
```

## To downgrade to a previous version:

```bash
# Replace x.x.x by the version you want to install
bash -c "$(curl -fsSL https://raw.githubusercontent.com/sn4k3/UVtools/master/Scripts/install-uvtools.sh)" -- x.x.x
```

# MSLA/DLP, file analysis, calibration, repair, conversion and manipulation

This simple tool can give you insight of supports and find key failures.  
Did you forget what resin or other settings you used on a project?
This can also save you, check every setting that was used with or change them!

- Facebook group: https://www.facebook.com/groups/uvtools
- Discussions: https://github.com/sn4k3/UVtools/discussions

![GUI Screenshot 1](https://raw.githubusercontent.com/sn4k3/UVtools/master/wiki/UVtools_2026-09-19_04-43-54.png)
![GUI Screenshot 2](https://raw.githubusercontent.com/sn4k3/UVtools/master/wiki/UVtools_2026-09-18_23-14-00.png)
![GUI Screenshot 3](https://raw.githubusercontent.com/sn4k3/UVtools/master/wiki/UVtools_2026-09-18_23-16-02.png)
![GUI Screenshot 4](https://raw.githubusercontent.com/sn4k3/UVtools/master/wiki/UVtools_2026-09-18_23-13-08.gif)

# Why this project?

I don't own a Prusa SL1 or any other resin printer, for now I’m only an FDM user with Prusa MK3 and an Ender3.
PrusaSlicer is my only choice, why? Because I think it's the best and features more, at least for me, simple but
powerful.

So why this project? Well, in fact, I’m looking for a resin printer. I like to study
and learn first before buying and get good and don't regret. While inspecting, I found that
resin printers firmwares are not as universal as FDM, too many file formats and there
before each printer can use their own property file, this of course limit the software selection. For example, only
PrusaSlicer can slice SL1 files. So with that in mind, I'm preparing when I get
a resin printer in the future, I can use PrusaSlicer instead of others.
I've explored the other slicers and again, no one gives me joy, and I feel them unstable,
many users slice model on PrusaSlicer just to get those supports and export STL to load in another,
that means again PrusaSlicer is on the win side, the problem is they can't slice directly on PrusaSlicer,
so, in the end, my project aims to do almost that, configure a printer on PrusaSlicer, e.g.: EPAX X1,
slice, export a file, convert SL1 to native printer file and print.

Please note I don't own any resin printer! All my work is virtual and calculated,
so, use experimental functions with care! Once things got confirmed, a list will show.
But also, I need victims for a test subject. Proceed at your own risk!

# Features

- View, modify and extract layer by layer
- View, modify and extract thumbnails
- Export file to a folder
- View and edit all used properties/settings
- Many tools to mutate and filter layers
- Check for issues and repair/remove them as possible:
    - Islands
    - Overhangs
    - Resin traps
    - Suction cups
    - Touching bounds
    - Print height
    - Empty layers
- Suggestions and auto corrections:
    - Layer height
    - Bottom layer count
    - Wait time before cure
    - Wait time after cure
    - Transition layer count
    - Model position
- [Convert format to another format](https://github.com/sn4k3/UVtools/wiki/Sliced-File-Conversion)
- Calibration tests
- Portable (No installation needed)

# Known File Formats

- SL1, SL1S (PrusaSlicer)
- Photon, Photons, CBDDLP, CTB, PHZ, FDG, ZIP (ThickBox)
- PWS, PW0, PWX, DLP, DL2P, PWMO, PWMA, PWMS, PWMX, PMX2, PWMB, PWSQ, PX6S, PM3, PM3N, PM3M, PM4M, PM4U, PM3R, PM5,
  PM5S, PWC, PM7, PM7M, PWSZ, PP1, PP1M (Photon Workshop)
- JXS (GKone Slicer)
- ZCode (UnitMaker)
- ZCodex (Z-Suite)
- CWS (NovaMaker), RGB.CWS (Nova Bene4 Mono / Elfin2 Mono SE)
- XML.CWS (Wanhao Workshop)
- MDLP (Makerbase MKS-DLP v1)
- GR1 (GR1 Workshop)
- CXDLP, CXDLPV4 (Creality Box)
- GOO (Elegoo)
- PRZ (Phrozen Sonic Mini 8K S)
- LGS (Longer Orange 10), LGS30 (Longer Orange 30), LGS120 (Longer Orange 120), LGS4K (Longer Orange 4K & mono)
- Flashforge SVGX
- Anet N4, Anet N7
- QDT (Emake3D Galaxy 1)
- OSLA (Open SLA universal binary file)
- OSF (Vlare Open File Format), VLR (Vlare / Peopoly)
- NanoDLP (Zip)
- UVJ (Vendor-neutral format for manual manipulation)
- VDT (Voxeldance Tango), VDA.ZIP (Voxeldance Additive)
- ZIP (Generic / Frozen Zip)
- ZIP (Klipper)
- Image files (png, jpg, jpeg, jp2, tif, bmp, pbm, pgm, ras, sr)

# PrusaSlicer

- **Installation:** https://github.com/sn4k3/UVtools/wiki/Setup-PrusaSlicer
- **Available printers:** https://github.com/sn4k3/UVtools/tree/master/PrusaSlicer/printer
- **Available profiles**:
    - From 0.01 mm to 0.20 mm
    - Light, Medium and Heavy Supports
- **Custom "Material Notes" and "Printer Notes" keywords:**
    - **TransitionLayerCount_xxx:** Sets the number of transition layers
    - **BottomLightOffDelay_xxx:** Sets the bottom light off delay time in seconds
    - **LightOffDelay_xxx:** Sets the light off delay time in seconds
    - **BottomWaitTimeBeforeCure_xxx:** Sets the bottom wait time before cure in seconds
    - **WaitTimeBeforeCure_xxx:** Sets the wait time before cure in seconds
    - **BottomWaitTimeAfterCure_xxx:** Sets the bottom wait time after cure in seconds
    - **WaitTimeAfterCure_xxx:** Sets the wait time after cure in seconds
    - **BottomLiftHeight_xxx:** Sets the bottom lift height in millimeters
    - **BottomLiftSpeed_xxx:** Sets the bottom lift speed in millimeters/minute
    - **BottomLiftHeight2_xxx:** Sets the second bottom lift height in millimeters
    - **BottomLiftSpeed2_xxx:** Sets the second bottom lift speed in millimeters/minute
    - **LiftHeight_xxx:** Sets the lift height in millimeters
    - **LiftSpeed_xxx:** Sets the lift speed in millimeters/minute
    - **LiftHeight2_xxx:** Sets the second lift height in millimeters
    - **LiftSpeed2_xxx:** Sets the second lift speed in millimeters/minute
    - **BottomWaitTimeAfterLift_xxx:** Sets the bottom wait time after lift in seconds
    - **WaitTimeAfterLift_xxx:** Sets the wait time after lift in seconds
    - **BottomRetractSpeed_xxx:** Sets the bottom retract speed in millimeters/minute
    - **BottomRetractHeight2_xxx:** Sets the second bottom retract height in millimeters
    - **BottomRetractSpeed2_xxx:** Sets the second bottom retract speed in millimeters/minute
    - **RetractSpeed_xxx:** Sets the retract speed in millimeters/minute
    - **RetractHeight2_xxx:** Sets the second retract height in millimeters
    - **RetractSpeed2_xxx:** Sets the second retract speed in millimeters/minute
    - **BottomLightPWM_xxx:** Sets the bottom LED light power (0–255)
    - **LightPWM_xxx:** Sets the LED light power (0–255)
    - **FILEVERSION_n:** Sets the output file format version/revision
    - **FILECLASS_xxx:** Sets the output file format class to be auto-converted once open on UVtools
    - **FILEFORMAT_xxx:** Sets the output file format extension to be auto-converted once open on UVtools
    - **LAYERIMAGEFORMAT_xxx:** Sets the layer image format required for the converted file if the format have multiple
      options (For Archives with PNG's)

Note that some variables will only work if the target format supports them, otherwise they will be ignored.  
Replace the "xxx" by your desired value in the correct units

# Command-line

## UVtoolsCmd (Console) executable

```bash
Usage:
  UVtoolsCmd [command] [options]

Options:
  -q, --quiet     Make output silent but exceptions error will still show
  --no-progress   Show no progress
  --dummy         Do not save alterations to file
  --core-version  Show core version information
  --version       Show version information
  -?, -h, --help  Show help and usage information

Commands:
  set-properties <input-file> <property=value>                                            Set properties in a file or to it layers with new values
  run <input-file> <classes/files>                                                        Run operations, suggestions and/or scripts
  convert <input-file> <target-type/ext> <output-file>                                    Convert input file into a output file format by a known type or extension []
  extract <input-file> <output-folder>                                                    Extract file contents to a folder []
  copy-parameters <input-file> <target-files>                                             Copy print parameters from one file to another
  set-preview, set-thumbnail <input-file> <file path|layer index|:random-layer|:heatmap>  Sets and replace thumbnail(s) in the file [default: :heatmap]
  compare <input-file-a> <input-file-b>                                                   Compare two files and output the differences
  print-issues <input-file>                                                               Detect and print issues
  print-properties <input-file>                                                           Prints available properties
  print-gcode <input-file>                                                                Prints the gcode of the file if available
  print-machines                                                                          Prints machine settings
  print-formats                                                                           Prints the available formats
```

Note: On each command you can use -? to see specific command help and extra options

## UVtools (UI) executable

- **Open file(s):**
    - **Syntax:** UVtools \<file1\> [file2] [file3] ...
    - **Example 1:** UVtools C:\model.osla
    - **Example 2:** UVtools C:\model.zip D:\other_model.osla
    - **Note:** When an invalid file is passed, the program will open as default.
- **Redirect a command to UVtoolsCmd:**
    - **Syntax:** UVtools --cmd \<commands ...\>
    - **Example 1:** UVtools --cmd convert C:\model.osla zip
    - **Note:** This can be used when UVtoolsCmd is not directly exposed, for example, if you are running via a
      .AppImage.  
      All commands will be redirected to `UVtoolsCmd` and the UI will not run. It still shows the terminal window.

### Legacy

The following commands are the old way and commands under the UI executable, they will be removed soon, try to
not use them, please prefer **UVtoolsCmd**.

- **Convert a file into another type(s)**
    - **Syntax:** UVtools -c/--convert \<input_file\> \<output_file1_or_ext\> [output_file2_or_ext] ...
    - **Example 1:** UVtools -c model.zip osla
    - **Example 2:** UVtools -c model.zip model_converted.osla
    - **Example 3:** UVtools --convert model.zip model_converted.osla model_converted.zcode
    - **Note:** Nothing happens when providing wrong files, will quit.
- **Extract a file to a folder**
    - **Syntax:** UVtools -e/--extract \<input_file\> [output_folder]
    - **Example 1:** UVtools -e model.zip
    - **Example 2:** UVtools -e model.zip mymodel
    - **Example 3:** UVtools --extract model.zip.
    - **Note:** Nothing happens when providing the wrong files / folder, will quit.
- **Export a file to a 3D mesh**
    - **Syntax:** UVtools --export-mesh \<input_file\> [output_mesh_file]
    - **Example 1:** UVtools --export-mesh model.zip
    - **Example 2:** UVtools --export-mesh model.zip model_exported.stl
    - **Note:** Nothing happens when providing wrong files, will quit.
- **Run an operation and save the file**
    - **Syntax:** UVtools --run-operation \<input_file\> \<operation_file.uvtop\>
    - **Example 1:** UVtools --run-operation model.zip MyMorph.uvtop
    - **Note:** Nothing happens when providing wrong files, will quit.
- **Run a script and save the file**
    - **Syntax:** UVtools --run-script \<input_file\> \<script_file.cs\>
    - **Example 1:** UVtools --run-script model.zip myScript.cs
    - **Note:** Nothing happens when providing wrong files, will quit.
- **Copy print parameters from one file to another**
    - **Syntax:** UVtools --copy-parameters \<from_file\> \<to_file\>
    - **Example 1:** UVtools --copy-parameters model.zip otherfile.zip
    - **Note:** Nothing happens when providing wrong files, will quit.

# Requirements

## Windows

1. Windows 10 or greater
    1. If on Windows 10/11 N or NK:
        - [Media Feature Pack](https://www.microsoft.com/download/details.aspx?id=48231) must be installed
        - Press Windows + R
        - Type: appwiz.cpl (and press Enter key)
        - Click on: Turn Windows features on or off
        - Check the "Media Extensions" and click Ok
2. 8GB RAM or higher + 512MB per CPU core
3. 64-bit System: x64 processor with SSE4.2 (x86-64-v2, about 2009 or newer) or ARM64
4. 1920 x 1080 @ 100% scale as minimum resolution

## Linux

1. 8GB RAM or higher + 512MB per CPU core
2. 64-bit System: x64 processor with SSE4.2 (x86-64-v2, about 2009 or newer) or ARM64
3. 1920 x 1080 @ 100% scale as minimum resolution

### Installing the dependencies

**Copy the following script, paste and run on a terminal:**  
(Required if you didn't use the [auto installer](https://github.com/sn4k3/UVtools#to-auto-install-on-linux) or if it
failed to detect and install dependencies)

```bash
[ "$(command -v apt-get)" -a -z "$(command -v curl)" ] && sudo apt-get install -y curl 
[ "$(command -v pacman)" -a -z "$(command -v curl)" ] && sudo pacman -S curl
[ "$(command -v dnf)" -a -z "$(command -v curl)" ] && sudo dnf install -y curl
[ "$(command -v zypper)" -a -z "$(command -v curl)" ] && sudo zypper install -y curl
sudo bash -c "$(curl -fsSL https://raw.githubusercontent.com/sn4k3/UVtools/master/Scripts/install-dependencies.sh)"
```

<!-- sudo bash -c "$(curl -fsSL https://raw.githubusercontent.com/sn4k3/UVtools/master/Scripts/libdl-solver.sh)" !-->

**To run UVtools, open it folder on a terminal and call one of:**

- Double-click `UVtools` file
- `./UVtools`
- `bash UVtools.sh`
- `dotnet UVtools.dll` [For universal package only, requires dotnet-runtime]
- As a practical alternative, you can create a shortcut on Desktop

If you download the **.AppImage** package variant, you must set run permissions to it before attempting to run it:  
![AppImage permissions](https://github.com/sn4k3/UVtools/raw/master/wiki/linux_AppImage_permissions.png)

## Mac

1. macOS 13 Monterey or higher
1. 8GB RAM or higher + 512MB per CPU core
3. Install UVtools via the [auto installer](https://github.com/sn4k3/UVtools#to-auto-install-on-macos)

To run UVtools, open its folder on a terminal and call one of:

- Double-click `UVtools` file
- `./UVtools.app/Contents/MacOS/UVtools`
- `bash UVtools.app/Contents/MacOS/UVtools.sh`
- As a practical alternative, you can create a shortcut on Desktop

# How to use

There are multiple ways to open your file in UVtools:

1. Open UVtools and load your file (CTRL + O) (File → Open)
2. Open UVtools and drag and drop your file inside the window
3. Drag and drop the file into UVtools.exe
4. Set UVtools the default program to open your files

# Library -> Developers

Are you a developer?
This project includes a .NET library (UVtools.Core) that can be referenced in your application to make use of my
work.
Easy-to-use calls that allow you to work with the formats. For more information, navigate the main code to see some
calls.

Nuget package: https://www.nuget.org/packages/UVtools.Core

[![Nuget](https://img.shields.io/nuget/v/UVtools.Core?style=for-the-badge)](https://www.nuget.org/packages/UVtools.Core)

```powershell
dotnet add package UVtools.Core
```

## Scripting:

- [PowerShell](https://github.com/sn4k3/UVtools/tree/master/Scripts/UVtools.Powershell)
- [Python](https://github.com/sn4k3/UVtools/tree/master/Scripts/UVtools.Python)

## Develop and build from Source

[Build directions](https://github.com/sn4k3/UVtools/tree/master/build)  
The fastest way to compile the project is by run the `build/compile.bat`, however, if you wish to develop with Visual
Studio follow the following steps:

1. Install Visual Studio and include .NET development support
2. Install the [.NET 6.0 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) if not included on the previous
   installation
3. Install
   the [Avalonia for Visual Studio](https://marketplace.visualstudio.com/items?itemName=AvaloniaTeam.AvaloniaVS):
4. Install the Wix Toolset: (Required only for MSI build, **optional**)
    - `dotnet tool install --global wix`
    - [Visual Studio HeatWave extension](https://www.firegiant.com/wix/heatwave)
5. Open UVtools.sln
6. Build

# TODO

- More file formats
- Cleanup and performance (always)
- See features request under GitHub

# Support my work / Donate

All my work here is given for free (OpenSource), it took some hours to build, test and polish the program.
If you're happy to contribute to a better program and for my work, I will appreciate the tip.  
Use one of the following methods:

[![GitHub Sponsors](https://img.shields.io/badge/Donate-Sponsor-red?style=for-the-badge)](https://github.com/sponsors/sn4k3)
[![Donate Ko-fi](https://img.shields.io/badge/Donate-Ko--fi-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white)](https://ko-fi.com/ptrtech)
[![Donate PayPal](https://img.shields.io/badge/Donate-PayPal-blue?style=for-the-badge)](https://www.paypal.com/donate/?hosted_button_id=3F9DKDNPWEYR6)

# Contributors

[![GitHub contributors](https://img.shields.io/github/contributors/sn4k3/UVtools?style=for-the-badge)](https://github.com/sn4k3/UVtools/graphs/contributors)  
[![Contributors](https://contrib.rocks/image?repo=sn4k3/UVtools)](https://github.com/sn4k3/UVtools/graphs/contributors)

# Citation

If you use **UVtools** in academic or scientific work, please cite the specific UVtools version used in your research.
The citation year should correspond to that version's release year.
Citation metadata is also available in [CITATION.cff](CITATION.cff) and through GitHub's **Cite this repository** button.

## APA 7

Conceição, T. M. F. (2026). *UVtools: MSLA/DLP file analysis, calibration, repair, conversion and manipulation* (Version
6.0.3) [Computer software]. GitHub. https://github.com/sn4k3/UVtools/releases/tag/v6.0.3

**In-text citation:** (Conceição, 2026)

## Harvard

Conceição, Tiago M. F. (2026) *UVtools: MSLA/DLP file analysis, calibration, repair, conversion and manipulation*,
version 6.0.3 [computer software]. Available at: https://github.com/sn4k3/UVtools/releases/tag/v6.0.3 (Accessed: 23 June
2026).

**In-text citation:**  (Conceição, 2026)

## IEEE

T. M. F. Conceição, “UVtools: MSLA/DLP file analysis, calibration, repair, conversion and manipulation,” version 6.0.3,
2026\. [Computer software]. Available: https://github.com/sn4k3/UVtools/releases/tag/v6.0.3

**In-text citation:** [1]

## Chicago

Conceição, Tiago M. F. *UVtools: MSLA/DLP File Analysis, Calibration, Repair, Conversion and Manipulation*. Version
6.0.3. Computer software. 2026\. https://github.com/sn4k3/UVtools/releases/tag/v6.0.3

## Vancouver

Conceição TMF. UVtools: MSLA/DLP file analysis, calibration, repair, conversion and manipulation [computer software].
Version 6.0.3. 2026\. Available from: https://github.com/sn4k3/UVtools/releases/tag/v6.0.3

## MLA 9

Conceição, Tiago M. F. *UVtools: MSLA/DLP File Analysis, Calibration, Repair, Conversion and Manipulation*. Version
6.0.3, GitHub, 2026, https://github.com/sn4k3/UVtools/releases/tag/v6.0.3

## Generic citation

File processing was performed using UVtools, an open-source application for MSLA/DLP file analysis, calibration, repair,
conversion and manipulation (Conceição, 2026).

## BibTeX

```bibtex
@software{conceicao_uvtools,
author  = {Conceição, Tiago M. F.},
title   = {{UVtools}: MSLA/DLP File Analysis, Calibration, Repair,
Conversion and Manipulation},
version = {VERSION_USED},
year    = {VERSION_RELEASE_YEAR},
url     = {https://github.com/sn4k3/UVtools/releases/tag/VERSION_TAG},
note    = {Open-source computer software}
}
```