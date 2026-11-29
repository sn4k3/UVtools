/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Web;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.Reactive;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using MarkView.Avalonia;
using Material.Icons;
using Material.Icons.Avalonia;
using StageKit;
using StageKit.Primitives.System;
using StageKit.Runtime;
using StageKit.Updatum;
using SukiUI.Controls;
using SukiUI.MessageBox;
using UVtools.AvaloniaControls;
using UVtools.Core;
using UVtools.Core.Exceptions;
using UVtools.Core.Extensions;
using UVtools.Core.FileFormats;
using UVtools.Core.Managers;
using UVtools.Core.Network;
using UVtools.Core.Objects;
using UVtools.Core.Operations;
using UVtools.Core.Scripting;
using UVtools.UI.Controls;
using UVtools.UI.Controls.Calibrators;
using UVtools.UI.Controls.Tools;
using UVtools.UI.Extensions;
using UVtools.UI.Managers;
using UVtools.UI.Structures;
using UVtools.UI.Windows;
using ZLinq;
using Path = System.IO.Path;
using Point = Avalonia.Point;
using Size = Avalonia.Size;

namespace UVtools.UI;

public partial class MainWindow : GenericWindow
{
    public uint SavesCount
    {
        get => _savesCount;
        set => RaiseAndSetIfChanged(ref _savesCount, value);
    }

    public bool CanSave
    {
        get => IsFileLoaded && _canSave;
        set
        {
            RaiseAndSetIfChanged(ref _canSave, value);
            if (value) InvalidateLayer3DPreviewStatus();
        }
    }

    public IEnumerable<MenuItem> MenuFileOpenRecentItems
    {
        get => _menuFileOpenRecentItems;
        set => RaiseAndSetIfChanged(ref _menuFileOpenRecentItems, value);
    }

    public IEnumerable<MenuItem> MenuFileSendToItems
    {
        get => _menuFileSendToItems;
        set => RaiseAndSetIfChanged(ref _menuFileSendToItems, value);
    }

    public IEnumerable<MenuItem> MenuFileConvertItems
    {
        get => _menuFileConvertItems;
        set => RaiseAndSetIfChanged(ref _menuFileConvertItems, value);
    }

    #region Redirects

    //public AppVersionChecker VersionChecker => App.VersionChecker;
    public UpdatumManager AppUpdater => App.AppUpdater;
    public static ClipboardManager ClipboardManager => ClipboardManager.Instance;

    #endregion

    #region Controls

    //public ProgressWindow ProgressWindow = new ();

    public static MenuItem[] MenuTools { get; } =
    [
        new() { Tag = new OperationEditParameters() },
        new() { Tag = new OperationRepairLayers() },
        new() { Tag = new OperationMove() },
        new() { Tag = new OperationResize() },
        new() { Tag = new OperationFlip() },
        new() { Tag = new OperationRotate() },
        new() { Tag = new OperationSolidify() },
        new() { Tag = new OperationMorph() },
        new() { Tag = new OperationRaftRelief() },
        new() { Tag = new OperationRedrawModel() },
        //new() { Tag = new OperationThreshold()},
        new() { Tag = new OperationLayerArithmetic() },
        new() { Tag = new OperationPixelArithmetic() },
        new() { Tag = new OperationMask() },
        //new() { Tag = new OperationPixelDimming()},
        new() { Tag = new OperationLightBleedCompensation() },
        new() { Tag = new OperationInfill() },
        new() { Tag = new OperationBlur() },
        new() { Tag = new OperationPattern() },
        new() { Tag = new OperationFadeExposureTime() },
        //new() { Tag = new OperationDoubleExposure()},
        new() { Tag = new OperationPhasedExposure() },
        new() { Tag = new OperationDynamicLifts() },
        new() { Tag = new OperationDynamicLayerHeight() },
        new() { Tag = new OperationLayerReHeight() },
        new() { Tag = new OperationRaiseOnPrintFinish() },
        new() { Tag = new OperationChangeResolution() },
        new() { Tag = new OperationTimelapse() },
        new() { Tag = new OperationLithophane() },
        new() { Tag = new OperationPCBExposure() },
        new() { Tag = new OperationStirResin() },
        new() { Tag = new OperationScripting() },
        new() { Tag = new OperationCalculator() }
    ];

    public static MenuItem[] MenuCalibration { get; } =
    [
        new() { Tag = new OperationCalibrateExposureFinder() },
        new() { Tag = new OperationCalibrateElephantFoot() },
        new() { Tag = new OperationCalibrateXYZAccuracy() },
        new() { Tag = new OperationCalibrateLiftHeight() },
        new() { Tag = new OperationCalibrateBloomingEffect() },
        new() { Tag = new OperationCalibrateTolerance() },
        new() { Tag = new OperationCalibrateGrayscale() },
        new() { Tag = new OperationCalibrateStressTower() },
        new() { Tag = new OperationCalibrateExternalTests() }
    ];

    public static MenuItem[] LayerActionsMenu { get; } =
    [
        new() { Tag = new OperationLayerImport() },
        new() { Tag = new OperationLayerClone() },
        new() { Tag = new OperationLayerRemove() },
        new() { Tag = new OperationLayerExportImage() },
        new() { Tag = new OperationLayerExportGif() },
        new() { Tag = new OperationLayerExportHtml() },
        new() { Tag = new OperationLayerExportSkeleton() },
        new() { Tag = new OperationLayerExportHeatMap() },
        new() { Tag = new OperationLayerExportMesh() }
    ];

    #endregion

    #region Members

    public Stopwatch LastStopWatch = new();
    private readonly System.Timers.Timer _ramUsageTimer = new(1000) { AutoReset = true };

    /// <summary>
    /// The low memory message last shown in the progress log, to remove it when the pressure goes down.
    /// </summary>
    private string? _ramLowMemoryLog;

    /// <summary>
    /// For how long the adaptive memory management can try to relieve a critical pressure before the
    /// <see cref="UserSettings.GeneralUserSettings.AvailableRamOnHitLimitAction"/> runs.
    /// </summary>
    private static readonly TimeSpan RamAdaptiveGracePeriod = TimeSpan.FromSeconds(15);

    private bool _isGUIEnabled = true;
    private uint _savesCount;
    private bool _canSave;
    private IEnumerable<MenuItem> _menuFileOpenRecentItems = [];
    private IEnumerable<MenuItem> _menuFileSendToItems = [];
    private IEnumerable<MenuItem> _menuFileConvertItems = [];

    private PointerEventArgs? _globalPointerEventArgs;
    private PointerPoint _globalPointerPoint;
    private KeyModifiers _globalModifiers = KeyModifiers.None;
    private TabItem _selectedTabItem = null!;
    private TabItem _lastSelectedTabItem = null!;

    private long _loadedFileSize;
    private string _loadedFileSizeRepresentation = string.Empty;

    private readonly StringBuilder _titleStringBuilder = new();

    #endregion

    #region GUI Models

    public bool IsGUIEnabled
    {
        get => _isGUIEnabled;
        set
        {
            if (!RaiseAndSetIfChanged(ref _isGUIEnabled, value)) return;
            if (!_isGUIEnabled)
            {
                DragDrop.SetAllowDrop(this, false);
                //ProgressWindow = new ProgressWindow();
                return;
            }

            DragDrop.SetAllowDrop(this, true);

            LastStopWatch = Progress.StopWatch;
            ProgressFinish();
            //ProgressWindow.Close(DialogResults.OK);
            //ProgressWindow.Dispose();
            /*if (Dispatcher.UIThread.CheckAccess())
            {
                ProgressWindow.Close();
                ProgressWindow.Dispose();
            }
            else
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ProgressWindow.Close();
                    ProgressWindow.Dispose();
                });
            }*/
        }
    }

    public bool IsFileLoaded
    {
        get => SlicerFile is not null;
        set => RaisePropertyChanged();
    }

    public TabItem SelectedTabItem
    {
        get => _selectedTabItem;
        set
        {
            var lastTab = _selectedTabItem;
            if (!RaiseAndSetIfChanged(ref _selectedTabItem, value)) return;
            LastSelectedTabItem = lastTab;
            if (_firstTimeOnIssues)
            {
                _firstTimeOnIssues = false;
                if (ReferenceEquals(_selectedTabItem, TabIssues) && Settings.Issues.ComputeIssuesOnClickTab)
                {
                    Dispatcher.UIThread.InvokeAsync(async () => await OnClickDetectIssues());
                }
            }
        }
    }

    public TabItem LastSelectedTabItem
    {
        get => _lastSelectedTabItem;
        set => RaiseAndSetIfChanged(ref _lastSelectedTabItem, value);
    }

    #endregion


    #region Constructors

    public MainWindow()
    {
        if (Settings.General.RestoreWindowLastPosition)
        {
            Position = new PixelPoint(Settings.General.LastWindowBounds.Location.X,
                Settings.General.LastWindowBounds.Location.Y);
        }

        if (Settings.General.RestoreWindowLastSize)
        {
            Width = Settings.General.LastWindowBounds.Width;
            Height = Settings.General.LastWindowBounds.Height;
        }

        if (Settings.General.StartMaximized)
        {
            WindowState = WindowState.Maximized;
        }
        else
        {
            var screenSize = this.GetScreenWorkingArea();
            // Use a 20px margin
            if (Width + 20 >= screenSize.Width || Height + 20 >= screenSize.Height)
            {
                WindowState = WindowState.Maximized;
            }
        }

        InitializeComponent();

        //App.ThemeSelector?.EnableThemes(this);
        InitProgress();
        InitInformation();
        InitIssues();
        InitPixelEditor();
        InitClipboardLayers();
        InitLayerPreview();
        InitLayer3DPreview();
        InitSuggestions();

        RefreshRecentFiles(true);

        foreach (var menuItem in new[] { MenuTools, MenuCalibration, LayerActionsMenu })
        {
            foreach (var menuTool in menuItem)
            {
                if (menuTool.Tag is not Operation operation) continue;
                if (!string.IsNullOrWhiteSpace(operation.IconClass))
                {
                    if (Enum.TryParse(typeof(MaterialIconKind), operation.IconClass, true, out var kind))
                    {
                        menuTool.Icon = new MaterialIcon
                        {
                            Kind = (MaterialIconKind)kind
                        };
                    }
                }

                menuTool.Header = $"_{operation.Title}";
                menuTool.Click += async (sender, args) => await ShowRunOperation(operation.GetType());
            }
        }

        /*LayerSlider.PropertyChanged += (sender, args) =>
        {
            Debug.WriteLine(args.Property.Name);
            if (args.Property.Name == nameof(LayerSlider.Value))
            {
                LayerNavigationTooltipPanel.Margin = LayerNavigationTooltipMargin;
                return;
            }
        };*/
        //PropertyChanged += OnPropertyChanged;

        UpdateTitle();

        DataContext = this;

        MainMenuFile.SubmenuOpened += (sender, e) =>
        {
            if (!IsFileLoaded) return;

            var menuItems = new List<MenuItem>();

            var drives = DriveInfo.GetDrives();

            if (drives.Length > 0)
            {
                foreach (var drive in drives)
                {
                    if (drive.DriveType != DriveType.Removable || !drive.IsReady) continue; // Not our target, skip
                    if (SlicerFile!.FileFullPath!.StartsWith(drive.Name))
                        continue; // File already on this device, skip

                    var header = drive.Name;
                    if (!string.IsNullOrWhiteSpace(drive.VolumeLabel))
                    {
                        header += $"  {drive.VolumeLabel}";
                    }

                    header += $"  ({SizeExtensions.SizeSuffix(drive.AvailableFreeSpace)}) [{drive.DriveFormat}]";

                    var menuItem = new MenuItem
                    {
                        Header = header.ReplaceFirst("_", "__"),
                        Tag = drive,
                        Icon = new MaterialIcon { Kind = MaterialIconKind.Usb }
                    };
                    menuItem.Click += FileSendToItemClick;

                    menuItems.Add(menuItem);
                }
            }

            if (Settings.General.SendToCustomLocations.Count > 0)
            {
                foreach (var location in Settings.General.SendToCustomLocations)
                {
                    if (!location.IsEnabled) continue;

                    if (!string.IsNullOrWhiteSpace(location.CompatibleExtensions))
                    {
                        var extensions = location.CompatibleExtensions.Split(';',
                            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                        var found = false;
                        foreach (var ext in extensions)
                        {
                            found = SlicerFile!.FileEndsWith($".{ext}");
                            if (found) break;
                        }

                        if (!found) continue;
                    }

                    var menuItem = new MenuItem
                    {
                        Header = location.ToString().ReplaceFirst("_", "__"),
                        Tag = location,
                        Icon = new MaterialIcon { Kind = MaterialIconKind.Folder }
                    };
                    menuItem.Click += FileSendToItemClick;

                    menuItems.Add(menuItem);
                }
            }

            if (Settings.Network.RemotePrinters.Count > 0)
            {
                foreach (var remotePrinter in Settings.Network.RemotePrinters)
                {
                    if (!remotePrinter.IsEnabled || !remotePrinter.IsValid ||
                        (!remotePrinter.RequestUploadFile.IsValid && !remotePrinter.RequestPrintFile.IsValid)) continue;

                    if (!string.IsNullOrWhiteSpace(remotePrinter.CompatibleExtensions))
                    {
                        var extensions = remotePrinter.CompatibleExtensions.Split(';',
                            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                        var found = false;
                        foreach (var ext in extensions)
                        {
                            found = SlicerFile!.FileEndsWith($".{ext}");
                            if (found) break;
                        }

                        if (!found) continue;
                    }

                    var menuItem = new MenuItem
                    {
                        Header = remotePrinter.ToString().ReplaceFirst("_", "__"),
                        Tag = remotePrinter,
                        Icon = new MaterialIcon { Kind = MaterialIconKind.Network }
                    };
                    menuItem.Click += FileSendToItemClick;

                    menuItems.Add(menuItem);
                }
            }

            if (Settings.General.SendToProcess.Count > 0)
            {
                foreach (var application in Settings.General.SendToProcess)
                {
                    if (!application.IsEnabled) continue;

                    if (!string.IsNullOrWhiteSpace(application.CompatibleExtensions))
                    {
                        var extensions = application.CompatibleExtensions.Split(';',
                            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                        var found = false;
                        foreach (var ext in extensions)
                        {
                            found = SlicerFile!.FileEndsWith($".{ext}");
                            if (found) break;
                        }

                        if (!found) continue;
                    }

                    var menuItem = new MenuItem
                    {
                        Header = application.Name.ReplaceFirst("_", "__"),
                        Tag = application,
                        Icon = new MaterialIcon { Kind = MaterialIconKind.Cog }
                    };
                    menuItem.Click += FileSendToItemClick;

                    menuItems.Add(menuItem);
                }
            }


            MenuFileSendToItems = menuItems;
            MainMenuFileSendTo.IsVisible = MainMenuFileSendTo.IsEnabled = menuItems.Count > 0;
        };

        _ramUsageTimer.Elapsed += RamUsageTimerOnElapsed;
        MemoryGovernor.Start();

        AppUpdater.PropertyChanged += AppUpdaterOnPropertyChanged;
        AppUpdater.InstallUpdateCompleted += (sender, asset) =>
        {
            if (!Settings.General.StartMaximized &&
                (Settings.General.RestoreWindowLastPosition ||
                 Settings.General.RestoreWindowLastSize))
            {
                UserSettings.Save();
            }
        };
    }

    private void AppUpdaterOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppUpdater.DownloadSizeMegabytes))
        {
            Progress.ItemCount = (uint)AppUpdater.DownloadSizeMegabytes;
        }
        else if (e.PropertyName == nameof(AppUpdater.DownloadedMegabytes))
        {
            Progress.ProcessedItems = (uint)AppUpdater.DownloadedMegabytes;
        }
    }

    private void RamUsageTimerOnElapsed(object? sender, ElapsedEventArgs e)
    {
        if (!IsProgressVisible)
        {
            _ramUsageTimer.Stop();
            return;
        }

        UpdateLowMemoryLog();

        var action = Settings.General.AvailableRamOnHitLimitAction;
        if (action == RamLimitAction.Adaptive && MemoryGovernor.IsAdaptive) return; // Never stops the work
        if (Settings.General.AvailableRamLimit <= 0) return;

        if (!HostSystem.TryGetMemoryStatus(out var memoryStatus)) return;

        var availableMemory = (decimal)Math.Round(memoryStatus.AvailablePhysicalBytes / Math.Pow(1024, 3), 2,
            MidpointRounding.AwayFromZero);
        var effectiveLimit = MemoryGovernor.IsAdaptive
            ? MemoryGovernor.ReserveBytes / (1024m * 1024 * 1024)
            : Settings.General.AvailableRamLimit;
        if (availableMemory > effectiveLimit) return;

        // Give the adaptive management the chance to relieve the pressure before stopping the work
        if (MemoryGovernor.IsAdaptive && MemoryGovernor.CriticalDuration < RamAdaptiveGracePeriod) return;

        var totalMemory = Math.Round(memoryStatus.TotalPhysicalBytes / Math.Pow(1024, 3), 2,
            MidpointRounding.AwayFromZero);
        var usedMemory = Math.Round(memoryStatus.UsedPhysicalBytes / Math.Pow(1024, 3), 2,
            MidpointRounding.AwayFromZero);

        var processMemory = Math.Round(Environment.WorkingSet / Math.Pow(1024, 3), 2, MidpointRounding.AwayFromZero);
        var percentProcessMemory = Math.Round(processMemory * 100 / totalMemory, 2, MidpointRounding.AwayFromZero);

        _ramUsageTimer.Stop();
        Dispatcher.UIThread.InvokeAsync(async () =>
        {
            if (Progress.CanCancel)
            {
                switch (Settings.General.AvailableRamOnHitLimitAction)
                {
                    case RamLimitAction.Pause:
                        Progress.IsPaused = true;
                        break;
                    case RamLimitAction.Cancel:
                    // Adaptive management is disabled, so cancel as it is the safest
                    case RamLimitAction.Adaptive:
                        await Progress.TokenSource.CancelAsync();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(Settings.General.AvailableRamOnHitLimitAction),
                            Settings.General.AvailableRamOnHitLimitAction, null);
                }

                await this.MessageBoxWaring(
                    $"Your system memory RAM hit the limit of {usedMemory}GB from a total of {totalMemory}GB.  Available: {availableMemory}GB.  {About.Software}: {processMemory}GB ({percentProcessMemory}%).\n" +
                    $"The running operation will {Settings.General.AvailableRamOnHitLimitAction.ToString().ToLowerInvariant()} as soon as possible to relief pressure and maintain the system stability.\n" +
                    $"If you continue the operation this check will not be performed again for the self operation.\n\n" +
                    $"Monitor your memory RAM under the system tools and re-run the operation to check the usages and find the cause.\n" +
                    $"You may need to stop other processes or increase your memory RAM in order to deal with huge files and/or heavy operations.\n\n" +
                    $"Currently you have configured a lower limit of {Settings.General.AvailableRamLimit}GB of available memory RAM for the operations.",
                    $"Insufficient memory RAM! ({usedMemory}GB / {totalMemory}GB)");
            }
            else
            {
                if (Settings.General.AvailableRamOnHitLimitKillIfUnableToAction)
                {
                    // Kills
                    // ReSharper disable once UnthrowableException
                    throw new InsufficientMemoryException(
                        $"""
                         Your system memory RAM hit the limit of {usedMemory}GB from a total of {totalMemory}GB.  Available: {availableMemory}GB.  {About.Software}: {processMemory}GB ({percentProcessMemory}%)
                         The program crashed on purpose due the impossibility to pause or cancel the running operation, this was to relief pressure and ensure the system stability.

                         Monitor your memory RAM under the system tools and re-run the operation to check the usages and find the cause.
                         You may need to stop other processes or increase your memory RAM in order to deal with huge files and/or heavy operations.

                         Currently you have configured a lower limit of {Settings.General.AvailableRamLimit}GB of available memory RAM for the operations.
                         """);
                }
            }
        });
    }

    /// <summary>
    /// Shows in the progress log when the work is running with reduced memory, so it does not look frozen.
    /// </summary>
    private void UpdateLowMemoryLog()
    {
        var level = MemoryGovernor.Level;
        string? message = null;
        if (MemoryGovernor.IsAdaptive && level >= MemoryPressureLevel.High)
        {
            message = level == MemoryPressureLevel.Critical
                ? $"Low memory: running slower to keep the system stable. ({MemoryGovernor.GetStatusString()})"
                : $"Low memory: moving idle data to the disk cache. ({MemoryGovernor.GetStatusString()})";
        }

        if (message == _ramLowMemoryLog) return;
        var previous = _ramLowMemoryLog;
        _ramLowMemoryLog = message;

        Dispatcher.UIThread.Post(() =>
        {
            // Never overwrite a log written by the operation
            if (!string.IsNullOrEmpty(Progress.Log) && Progress.Log != previous) return;
            Progress.Log = message ?? string.Empty;
        });
    }

    private async void FileSendToItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem) return;


        string path;
        if (menuItem.Tag is DriveInfo drive)
        {
            if (!drive.IsReady)
            {
                await this.MessageBoxError($"The device {drive.Name} is not ready/available at this time.",
                    "Unable to copy the file");
                return;
            }

            path = drive.Name;
        }
        else if (menuItem.Tag is MappedDevice device)
        {
            path = device.Path;
        }
        else if (menuItem.Tag is RemotePrinter preRemotePrinter)
        {
            path = preRemotePrinter.HostUrl;
        }
        else if (menuItem.Tag is MappedProcess process)
        {
            path = process.Name;
        }
        else
        {
            return;
        }

        if (CanSave)
        {
            switch (await this.MessageBoxQuestion(
                        "There are unsaved changes. Do you want to save the current file before copy it over?\n\n" +
                        "Yes: Save the current file and copy it over.\n" +
                        "No: Copy the file without current modifications.\n" +
                        "Cancel: Abort the operation.",
                        "Send to - Unsaved changes", SukiMessageBoxButtons.YesNoCancel))
            {
                case SukiMessageBoxResult.Yes:
                    await SaveFile(true);
                    break;
                case SukiMessageBoxResult.No:
                    break;
                default:
                    return;
            }
        }

        if (menuItem.Tag is RemotePrinter remotePrinter)
        {
            var startPrint = (_globalModifiers & KeyModifiers.Shift) != 0 && remotePrinter.RequestPrintFile.IsValid;
            if (!startPrint && !remotePrinter.RequestUploadFile.IsValid) return;
            if (startPrint)
            {
                if (!remotePrinter.RequestUploadFile.IsValid)
                {
                    if (await this.MessageBoxQuestion(
                            $"If supported, you are about to start the print with the filename: {SlicerFile!.Filename}\n" +
                            "This file will not upload, so, it will print the file already present in printer disk.\n" +
                            "Keep in mind there is no guarantee that the file will start to print.\n" +
                            "Are you sure you want to continue?\n\n" +
                            "Yes: Print this file name.\n" +
                            "No: Cancel file print.",
                            "Print the filename?") != SukiMessageBoxResult.Yes) return;
                }
                else
                {
                    if (await this.MessageBoxQuestion(
                            "If supported, you are about to send the file and start the print with it.\n" +
                            "Keep in mind there is no guarantee that the file will start to print.\n" +
                            "Are you sure you want to continue?\n\n" +
                            "Yes: Send file and print it.\n" +
                            "No: Cancel file sending and print.",
                            "Send and print the file?") != SukiMessageBoxResult.Yes) return;
                }
            }

            IsGUIEnabled = false;
            try
            {
                ShowProgressWindow($"Sending: {SlicerFile!.Filename} to {path}");
                Progress.ItemName = "Sending";

                HttpResponseMessage? response = null;
                if (remotePrinter.RequestUploadFile.IsValid)
                {
                    try
                    {
                        response = await remotePrinter.RequestUploadFile.SendRequest(remotePrinter, Progress,
                            SlicerFile.Filename, SlicerFile.FileFullPath);
                        if (!response.IsSuccessStatusCode)
                        {
                            await this.MessageBoxError(response.ToString(), "Send to printer");
                        }
                    }
                    catch (OperationCanceledException)
                    {
                    }
                    catch (Exception ex)
                    {
                        await this.MessageBoxError(ex.Message, "Send to printer");
                    }
                }


                if (startPrint && (!remotePrinter.RequestUploadFile.IsValid ||
                                   (response is not null && response.IsSuccessStatusCode)))
                {
                    response?.Dispose();
                    Progress.Title = "Waiting 2 seconds...";
                    await Task.Delay(2000);
                    try
                    {
                        response = await remotePrinter.RequestPrintFile.SendRequest(remotePrinter, Progress,
                            SlicerFile.Filename);
                        if (!response.IsSuccessStatusCode)
                        {
                            await this.MessageBoxError(response.ToString(), "Unable to send the print command");
                        }

                        response.Dispose();
                        /*else
                        {
                            await this.MessageBoxInfo(response.ToString(), "Print send command report");
                        }*/
                    }
                    catch (OperationCanceledException)
                    {
                    }
                    catch (Exception ex)
                    {
                        await this.MessageBoxError(ex.Message, "Unable to send the print command");
                    }
                }
            }
            finally
            {
                IsGUIEnabled = true;
            }
        }
        else if (menuItem.Tag is MappedProcess process)
        {
            IsGUIEnabled = false;
            try
            {
                ShowProgressWindow($"Sending: {SlicerFile!.Filename} to {path}");
                Progress.ItemName = "Waiting for completion";
                try
                {
                    await process.StartProcess(SlicerFile, Progress.Token);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    await this.MessageBoxError(ex.Message, $"Unable to start the process {process.Name}");
                }
            }
            finally
            {
                IsGUIEnabled = true;
            }
        }
        else
        {
            IsGUIEnabled = false;
            try
            {
                ShowProgressWindow($"Sending: {SlicerFile!.Filename} to {path}");
                Progress.ItemName = "Sending";

                var copyResult = false;
                var fileDest = Path.Combine(path, SlicerFile!.Filename!);
                try
                {
                    await using var source = File.OpenRead(SlicerFile!.FileFullPath!);
                    await using var dest = new FileStream(fileDest, FileMode.Create, FileAccess.Write);

                    Progress.Reset("Megabyte(s)", (uint)(source.Length / 1048576));
                    var copyProgress =
                        new Progress<long>(copiedBytes => Progress.ProcessedItems = (uint)(copiedBytes / 1048576));
                    await source.CopyToAsync(dest, copyProgress, Progress.Token);

                    copyResult = true;
                }
                catch (OperationCanceledException)
                {
                    try
                    {
                        if (File.Exists(fileDest)) File.Delete(fileDest);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex);
                    }
                }
                catch (Exception exception)
                {
                    await this.MessageBoxError(exception.Message, "Unable to copy the file");
                }

                if (copyResult && menuItem.Tag is DriveInfo removableDrive && OperatingSystem.IsWindows() &&
                    Settings.General.SendToPromptForRemovableDeviceEject)
                {
                    if (await this.MessageBoxQuestion(
                            $"File '{SlicerFile.Filename}' has copied successfully into {removableDrive.Name}\n" +
                            $"Do you want to eject the {removableDrive.Name} drive now?", "Copied ok, eject the drive?") ==
                        SukiMessageBoxResult.Yes)
                    {
                        Progress.ResetAll($"Ejecting {removableDrive.Name}");
                        var ejectResult = await Task.Run(() =>
                        {
                            try
                            {
                                return Core.SystemOS.Windows.USB.USBEject(removableDrive.Name);
                            }
                            catch (Exception ex)
                            {
                                HandleException(ex, $"Unable to eject the drive {removableDrive.Name}");
                            }

                            return false;
                        }, Progress.Token);

                        if (!ejectResult)
                        {
                            await this.MessageBoxError($"Unable to eject the drive {removableDrive.Name}\n\n" +
                                                       "Possible causes:\n" +
                                                       "- Drive may be busy or locked\n" +
                                                       "- Drive was already ejected\n" +
                                                       "- No permission to eject the drive\n" +
                                                       "- Another error while trying to eject the drive\n\n" +
                                                       "Please try to eject the drive manually.",
                                $"Unable to eject the drive {removableDrive.Name}");
                        }
                    }
                }
            }
            finally
            {
                IsGUIEnabled = true;
            }
        }
    }

    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        var clientSizeObs = this.GetObservable(ClientSizeProperty);
        clientSizeObs.Subscribe(new AnonymousObserver<Size>(size =>
        {
            Settings.General.LastWindowBounds = new Rectangle((int)size.Width, (int)size.Height,
                Settings.General.LastWindowBounds.X, Settings.General.LastWindowBounds.Y);
        }));

        // The window size and state change before the layout is updated, so the tracker canvas would still have the
        // old height (e.g. maximize/restore). Redraw the issues once the canvas itself was arranged with the new height.
        var lastIssuesCanvasHeight = LayerNavigationIssuesCanvas.Bounds.Height;
        LayerNavigationIssuesCanvas.GetObservable(BoundsProperty).Subscribe(new AnonymousObserver<Rect>(bounds =>
        {
            if (bounds.Height == lastIssuesCanvasHeight) return;
            lastIssuesCanvasHeight = bounds.Height;
            // Do not change the canvas children while the layout pass is running
            Dispatcher.UIThread.Post(UpdateLayerTrackerHighlightIssues, DispatcherPriority.Loaded);
        }));
        PositionChanged += (sender, args) =>
        {
            Settings.General.LastWindowBounds = new Rectangle(Settings.General.LastWindowBounds.Width,
                Settings.General.LastWindowBounds.Height, Math.Max(0, Position.X), Math.Max(0, Position.Y));
        };

        AddHandler(DragDrop.DropEvent, async (sender, args) =>
        {
            if (!_isGUIEnabled) return;
            var files = args.DataTransfer.TryGetFiles();
            if (files is null) return;
            await ProcessFiles(files.AsValueEnumerable().Select(file => file.TryGetLocalPath()).ToArray()!);
        });

        AddLog($"{About.Software} start", EntryApplication.ProcessUptime.TotalSeconds);

        if (Settings.General.CheckForUpdatesOnStartup)
        {
            //_ = Task.Run(() => VersionChecker.Check());
            try
            {
                _ = await AppUpdater.CheckForUpdatesAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
        }

        try
        {
            await ProcessFiles(ApplicationKit.ApplicationArgs ?? []);

            if (!IsFileLoaded && Settings.General.LoadLastRecentFileOnStartup)
            {
                RecentFiles.Load();
                if (RecentFiles.Instance.Count > 0)
                {
                    await ProcessFile(Path.Combine(App.ApplicationPath, RecentFiles.Instance[0]));
                }
            }

            if (!IsFileLoaded && Settings.General.LoadDemoFileOnStartup)
            {
                await ProcessFile(Path.Combine(App.ApplicationPath, About.DemoFile));
            }

            DispatcherTimer.Run(() =>
            {
                UpdateTitle();
                return true;
            }, TimeSpan.FromSeconds(1));

            if (About.IsBirthdayWithin7Days && About.YearsOld != UserSettings.Instance.LastBirthdayYearsOld)
            {
                await ShowBirthdayMessage();
            }

            if (Settings.General.CheckAnnouncementsOnStartup)
            {
                await AnnouncementManager.CheckAndShowAnnouncementsAsync(this);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _ramUsageTimer.Stop();
        _ramUsageTimer.Dispose();
        _progressTimer.Stop();
        _progressTimer.Dispose();
        _layerNavigationSliderDebounceTimer.Stop();
        _layerNavigationSliderDebounceTimer.Dispose();
        _layerNavigationTooltipTimer.Stop();
        _layerNavigationTooltipTimer.Dispose();
        _visibleThumbnailImage.DisposeDeferred();
        LayerCache.Dispose();
        DisposeLayer3DPreview();
        UserSettings.Save();

        base.OnClosed(e);
    }

    private void OnPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        Debug.WriteLine(e.PropertyName);
        /*if (e.PropertyName == nameof(ActualLayer))
        {
            LayerSlider.Value = ActualLayer;
            ShowLayer();
            return;
        }*/
    }

    #endregion

    #region Overrides

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        _globalPointerEventArgs = e;
        _globalModifiers = e.KeyModifiers;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _globalPointerPoint = e.GetCurrentPoint(this);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _globalPointerPoint = e.GetCurrentPoint(this);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        _globalModifiers = e.KeyModifiers;

        if (e.Handled
            || !IsFileLoaded
            || LayerImageBox.IsPanning
            || LayerImageBox.TrackerImage is not null
            //|| LayerImageBox.Cursor != Cursor.Default
            || LayerImageBox.Cursor == StaticControls.CrossCursor
            || LayerImageBox.Cursor == StaticControls.HandCursor
            || LayerImageBox.SelectionMode == AdvancedImageBox.SelectionModes.Rectangle
           ) return;

        var imageBoxMousePosition = _globalPointerEventArgs?.GetPosition(LayerImageBox) ?? new Point(-1, -1);
        if (imageBoxMousePosition.X < 0 || imageBoxMousePosition.Y < 0) return;

        // Pixel Edit is active, Shift is down, and the cursor is over the image region.
        if (e.KeyModifiers == KeyModifiers.Shift || e.Key is Key.LeftShift or Key.RightShift)
        {
            if (IsPixelEditorActive)
            {
                LayerImageBox.AutoPan = false;
                LayerImageBox.Cursor = StaticControls.CrossCursor;
                TooltipOverlayText = "Pixel editing is on (SHIFT):\n" +
                                     "» Click over a pixel to draw\n" +
                                     "» Hold CTRL to clear pixels";
                UpdatePixelEditorCursor();
            }
            else
            {
                LayerImageBox.Cursor = StaticControls.CrossCursor;
                LayerImageBox.SelectionMode = AdvancedImageBox.SelectionModes.Rectangle;
                TooltipOverlayText = "ROI & Mask selection mode (SHIFT):\n" +
                                     "» Left-click drag to select a fixed ROI region\n" +
                                     "» Left-click + ALT drag to select specific objects ROI\n" +
                                     "» Right-click on a specific object to select it ROI\n" +
                                     "» Right-click + ALT on a specific object to select it as a Mask\n" +
                                     "» Right-click + ALT + CTRL on a specific object to select all it enclosing areas as a Mask\n" +
                                     "Press Esc to clear the ROI & Masks";
            }

            IsTooltipOverlayVisible = Settings.LayerPreview.TooltipOverlay;
            e.Handled = true;
            return;
        }

        if (e.KeyModifiers == KeyModifiers.Control || e.Key is Key.LeftCtrl or Key.RightCtrl)
        {
            LayerImageBox.Cursor = StaticControls.HandCursor;
            LayerImageBox.AutoPan = false;
            TooltipOverlayText = "Issue selection mode:\n" +
                                 "» Click over an issue to select it";

            IsTooltipOverlayVisible = Settings.LayerPreview.TooltipOverlay;
            e.Handled = true;
            return;
        }
    }

    protected override async void OnKeyUp(KeyEventArgs e)
    {
        _globalModifiers = e.KeyModifiers;
        if ((e.Key is Key.LeftShift or Key.RightShift || (e.KeyModifiers & KeyModifiers.Shift) != 0) &&
            (e.KeyModifiers & KeyModifiers.Control) != 0 &&
            e.Key == Key.Z)
        {
            e.Handled = true;
            await ClipboardUndoAndRerun(true);
            return;
        }

        if (e.Key is Key.LeftShift or Key.RightShift or Key.LeftCtrl or Key.RightCtrl)
        {
            SetLayerImageBoxTrackerImage(null);
            LayerImageBox.Cursor = _isMeasureMode2D ? StaticControls.CrossCursor : StaticControls.ArrowCursor;
            LayerImageBox.AutoPan = !_isMeasureMode2D;
            LayerImageBox.SelectionMode = AdvancedImageBox.SelectionModes.None;
            IsTooltipOverlayVisible = false;
            e.Handled = true;
            return;
        }

        base.OnKeyUp(e);
    }

    #endregion

    #region Events

    [RelayCommand]
    public async Task ShowBirthdayMessage()
    {
        await this.MessageBoxGeneric(About.BirthdayMessage, About.BirthdayTitle, About.BirthdayTitle,
            SukiMessageBoxButtons.OK, MaterialIconKind.PartyPopper);
        Settings.LastBirthdayYearsOld = About.YearsOld;
        UserSettings.Save();
    }

    [RelayCommand]
    public void GoToLayerPreviewTab()
    {
        LayerPreviewTabIndex = 0;
    }

    [RelayCommand]
    public void GoTo3DLayerPreviewTab()
    {
        LayerPreviewTabIndex = 1;
    }

    [RelayCommand]
    public void GoToDualPreviewTab()
    {
        LayerPreviewTabIndex = 2;
    }

    [RelayCommand]
    public async Task MenuFileOpenClicked()
    {
        await OpenFile();
    }

    [RelayCommand]
    public async Task MenuFileOpenNewWindowClicked()
    {
        await OpenFile(true);
    }

    [RelayCommand]
    public async Task MenuFileOpenInPartialModeClicked()
    {
        await OpenFile(false, FileFormat.FileDecodeType.Partial);
    }

    [RelayCommand]
    public void MenuFileOpenContainingFolderClicked()
    {
        if (!IsFileLoaded) return;
        HostSystem.ShowFileInFileManager(SlicerFile!.FileFullPath!);
    }

    [RelayCommand]
    public async Task MenuFileRenameClicked()
    {
        await RenameCurrentFile();
    }

    public async Task<bool> RenameCurrentFile()
    {
        if (!IsFileLoaded) return false;
        var control = new RenameFileControl();
        var window = new ToolWindow(control, "Rename the current file with a new name", false, false)
        {
            Title = $"Rename \"{SlicerFile!.FilenameNoExt}\" file",
            ButtonOkText = "Rename"
        };

        var result = await window.ShowDialog<DialogResults>(this);

        if (result != DialogResults.OK) return false;

        RemoveRecentFile(control.OldFilePath);
        AddRecentFile(control.NewFilePath);

        return true;
    }

    [RelayCommand]
    public async Task MenuFileSaveClicked()
    {
        if (!CanSave) return;
        await SaveFile();
    }

    [RelayCommand]
    public async Task MenuFileSaveAsClicked()
    {
        //await this.MessageBoxInfo(Path.Combine(App.ApplicationPath, "Assets", "Themes"));
        if (!IsFileLoaded) return;
        var filename = FileFormat.GetFileNameStripExtensions(SlicerFile!.FileFullPath!, out var ext);
        //var ext = Path.GetExtension(SlicerFile.FileFullPath);
        //var extNoDot = ext.Remove(0, 1);
        //var extension = FileExtension.Find(ext);
        var extension = SlicerFile.FileExtensions.AsValueEnumerable()
            .FirstOrDefault(fileExtension => fileExtension.Extension == ext);
        if (extension is null)
        {
            await this.MessageBoxError("Unable to find the target extension.", "Invalid extension");
            return;
        }

        var defaultDirectory = string.IsNullOrWhiteSpace(Settings.General.DefaultDirectorySaveFile)
            ? Path.GetDirectoryName(SlicerFile.FileFullPath)
            : Settings.General.DefaultDirectorySaveFile;
        var defaultFilename = $"{filename}_copy";

        try
        {
            if (!string.IsNullOrWhiteSpace(Settings.General.FileSaveAsDefaultName))
            {
                defaultFilename = Settings.General.FileSaveAsDefaultName;
                var matches = Regex.Matches(defaultFilename, @"{([a-zA-z]+)}");
                if (matches.Count > 0)
                {
                    foreach (Match match in matches)
                    {
                        if (!match.Success) continue;
                        var property = SlicerFile.GetType().GetProperty(match.Groups[1].Value,
                            BindingFlags.Public | BindingFlags.Instance);
                        if (property is null || !property.CanRead || property.GetMethod is null)
                        {
                            defaultFilename = defaultFilename.Replace(match.Value, null);
                            continue;
                        }

                        defaultFilename =
                            defaultFilename.Replace(match.Value, property.GetValue(SlicerFile)?.ToString());
                    }
                }

                if (!string.IsNullOrWhiteSpace(Settings.General.FileSaveAsDefaultNameCleanUpRegex))
                {
                    filename = Regex.Replace(filename, Settings.General.FileSaveAsDefaultNameCleanUpRegex,
                        string.Empty);
                }

                defaultFilename = string.Format(defaultFilename, filename);
            }
        }
        catch
        {
            defaultFilename = $"{filename}_copy";
        }

        var i = 0;
        var searchFile = Path.Combine(defaultDirectory!, $"{defaultFilename}.{ext}");
        while (File.Exists(searchFile))
        {
            i++;
            searchFile = Path.Combine(defaultDirectory!, $"{defaultFilename}{i}.{ext}");
        }

        if (i > 0)
        {
            defaultFilename = $"{defaultFilename}{i}";
        }

        using var file = await SaveFilePickerAsync(defaultDirectory, defaultFilename,
            AvaloniaStatic.CreateFilePickerFileTypes(extension.Description, ext));

        if (file?.TryGetLocalPath() is not { } filePath) return;

        if (!filePath.EndsWith($".{ext}")) filePath += $".{ext}";

        await SaveFile(filePath);
    }

    public async Task OpenFile(bool newWindow = false,
        FileFormat.FileDecodeType fileDecodeType = FileFormat.FileDecodeType.Full)
    {
        var filters = AvaloniaStatic.ToAvaloniaFileFilter(FileFormat.AllFileFiltersAvalonia);
        var orderedFilters = new List<FilePickerFileType> { filters[Settings.General.DefaultOpenFileExtensionIndex] };
        for (var i = 0; i < filters.Count; i++)
        {
            if (i == Settings.General.DefaultOpenFileExtensionIndex) continue;
            orderedFilters.Add(filters[i]);
        }

        var files = await OpenFilePickerAsync(Settings.General.DefaultDirectoryOpenFile,
            orderedFilters, allowMultiple: true);

        if (files.Count == 0) return;

        await ProcessFiles(files.AsValueEnumerable().Select(file => file.TryGetLocalPath()!).ToArray(), newWindow,
            fileDecodeType);
    }

    [RelayCommand]
    public async Task MenuFileCloseFileClicked()
    {
        if (CanSave && await this.MessageBoxQuestion("""
                                                     You have unsaved changes. Closing the file will discard them.
                                                     Do you want to close without saving?
                                                     """,
                "Close file - Unsaved changes") != SukiMessageBoxResult.Yes)
        {
            return;
        }

        CloseFile();
    }

    public void CloseFile()
    {
        if (!IsFileLoaded) return;

        DisposeLayer3DPreview();

        MenuFileConvertItems = [];

        ClipboardManager.Instance.Reset();

        //TabGCode.IsVisible = false;

        IssuesClear(true);
        SlicerFile?.Dispose();
        SlicerFile = null;
        UpdateLayerImagePixelAspectRatio();

        SlicerProperties.Clear();
        Drawings.Clear();

        SelectedTabItem = TabInformation;
        _firstTimeOnIssues = true;
        IsPixelEditorActive = false;
        CanSave = false;

        _actualLayer = 0;
        LayerCache.Clear();
        _resinTrapDetectionStartLayer = 0;

        VisibleThumbnailIndex = -1;

        LayerImageBox.Image = null;
        LayerImageBox.GrayscaleImage = null;
        ClearLayerOverlays();
        ClearOnionSkinLayers();
        ClearLayerCompare();
        LayerPixelPicker.Reset();

        ClearROIAndMask();
        IsMeasureMode2D = false;
        ClearMeasure2D();

        if (!Settings.Tools.LastUsedSettingsKeepOnCloseFile) OperationSessionManager.Instance.Clear();
        if (_menuFileOpenRecentItems.AsValueEnumerable().Any())
        {
            _menuFileOpenRecentItems.AsValueEnumerable().First().IsEnabled = true; // Re-enable last file
        }

        UpdateLoadedFileSize();

        ResetDataContext();
    }

    [RelayCommand]
    public void MenuFileFullscreenClicked()
    {
        WindowState = WindowState == WindowState.FullScreen ? WindowState.Maximized : WindowState.FullScreen;
    }

    [RelayCommand]
    public async Task MenuFileSettingsClicked()
    {
        var oldTheme = Settings.General.Theme;
        var oldLayerCompressionCodec = Settings.General.LayerCompressionCodec;
        var oldLayerCompressionLevel = Settings.General.LayerCompressionLevel;
        var settingsWindow = new SettingsWindow();
        await settingsWindow.ShowDialog(this);
        if (settingsWindow.DialogResult == DialogResults.OK)
        {
            if (oldTheme != Settings.General.Theme)
            {
                App.ChangeBaseTheme(Settings.General.Theme);
            }

            //App._fluentTheme.DensityStyle = Settings.General.ThemeDensity;
            CoreSettings.DefaultLayerCompressionLevel = Settings.General.LayerCompressionLevel;
            if (IsFileLoaded &&
                (oldLayerCompressionCodec != Settings.General.LayerCompressionCodec
                 || oldLayerCompressionLevel != Settings.General.LayerCompressionLevel))
            {
                SlicerFile!.ChangeLayersCompressionMethod(Settings.General.LayerCompressionCodec,
                    Settings.General.LayerCompressionLevel);
            }

            _layerNavigationSliderDebounceTimer.Interval = Settings.LayerPreview.LayerSliderDebounce == 0
                ? 1
                : Settings.LayerPreview.LayerSliderDebounce;
            LayerImageBox.ZoomLevels = new AdvancedImageBox.ZoomLevelCollection(AppSettings.ZoomLevels);
            LayerImageBox.ZoomWithMouseWheelBehaviour = Settings.LayerPreview.ZoomPreferNative
                ? AdvancedImageBox.MouseWheelZoomBehaviours.ZoomNativeAltLevels
                : AdvancedImageBox.MouseWheelZoomBehaviours.ZoomLevelsAltNative;
            LayerImageBox.ZoomWithMouseWheelDebounceMilliseconds = Settings.LayerPreview.ZoomDebounceMilliseconds;
            RaisePropertyChanged(nameof(IssuesGridItems));
        }

        ResetDataContext();
        ActualLayerSlider = _actualLayer + LayerNumberOffset;
        RaisePropertyChanged(nameof(ActualLayerSlider));
        RaisePropertyChanged(nameof(ActualLayerDisplay));
        RaisePropertyChanged(nameof(SliderMinimumValue));
        RaisePropertyChanged(nameof(SliderMaximumValue));
        RaisePropertyChanged(nameof(MinimumLayerString));
        RaisePropertyChanged(nameof(MaximumLayerString));
        InvalidateLayerNavigation();
        UpdateLayerTrackerHighlightIssues();
        RefreshLayer3DPreviewSettings();
    }

    [RelayCommand]
    public async Task MenuHelpAboutClicked()
    {
        await new AboutWindow().ShowDialog(this);
    }

    [RelayCommand]
    public async Task MenuHelpShowLastAnnouncementClicked()
    {
        await AnnouncementManager.ShowLastAnnouncementAsync(this);
    }

    [RelayCommand]
    public async Task MenuHelpFreeUnusedRAMClicked()
    {
        IsGUIEnabled = false;
        try
        {
            ShowProgressWindow("Garbage collector (GC)", "Collecting garbage from LOH", false);
            await Task.Run(() =>
            {
                // The undo history images no longer used by the file can live on the disk
                ClipboardManager.Instance.MoveHistoryToDisk();
                GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect();
                GC.WaitForPendingFinalizers();
            });
        }
        finally
        {
            IsGUIEnabled = true;
        }
    }

    [RelayCommand]
    public async Task MenuHelpBenchmarkClicked()
    {
        await new BenchmarkWindow().ShowDialog(this);
    }

    [RelayCommand]
    public void MenuHelpOpenSettingsFolderClicked()
    {
        HostSystem.OpenDirectory(UserSettings.SettingsFolder);
    }

    [RelayCommand]
    public void MenuHelpReportIssueClicked()
    {
        var system = string.Empty;

        try
        {
            system = AboutWindow.GetEssentialInformationStatic();
        }
        catch
        {
            // ignored
        }

        HostSystem.OpenUrl(
            $"https://github.com/sn4k3/UVtools/issues/new?template=bug_report_form.yml&title=%5BBug%5D+&system={HttpUtility.UrlEncode(system)}");
    }

    [RelayCommand]
    public async Task MenuHelpMaterialManagerClicked()
    {
        await new MaterialManagerWindow().ShowDialog(this);
    }

    [RelayCommand]
    public async Task MenuHelpInstallProfilesClicked()
    {
        var PSFolder = App.GetPrusaSlicerDirectory();
        if (string.IsNullOrEmpty(PSFolder) || !Directory.Exists(PSFolder))
        {
            var SSFolder = App.GetPrusaSlicerDirectory(true);
            if (string.IsNullOrEmpty(SSFolder) || !Directory.Exists(SSFolder))
            {
                if (await this.MessageBoxQuestion(
                        "Unable to detect PrusaSlicer nor SuperSlicer on your system, please ensure you have latest version installed.\n" +
                        $"Was looking on: {PSFolder} and {SSFolder}\n\n" +
                        "Click 'Yes' to open the PrusaSlicer webpage for download\n" +
                        "Click 'No' to dismiss",
                        "Unable to detect PrusaSlicer") == SukiMessageBoxResult.Yes)
                    await HostSystem.OpenUrlAsync("https://www.prusa3d.com/prusaslicer/");
                return;
            }
        }

        await new PrusaSlicerManagerWindow().ShowDialog(this);
    }

    [RelayCommand]
    public void MenuHelpDebugOpenExecutableDirectoryClicked()
    {
        HostSystem.OpenDirectory(App.ApplicationPath);
    }

    [RelayCommand]
    public void MenuHelpDebugThrowExceptionClicked()
    {
        var i = 1 / new Random().Next(0);
        Debug.WriteLine(i);
    }

    [RelayCommand]
    public async Task MenuHelpDebugLongMessageBoxClicked()
    {
        await this.MessageBoxError(string.Concat(Enumerable.Repeat(
            "Informative message:\n\nLorem Ipsum is simply dummy text of the printing and typesetting industry. Lorem Ipsum has been the industry's standard dummy text ever since the 1500s, when an unknown printer took a galley of type and scrambled it to make a type specimen book. It has survived not only five centuries, but also the leap into electronic typesetting, remaining essentially unchanged. It was popularised in the 1960s with the release of Letraset sheets containing Lorem Ipsum passages, and more recently with desktop publishing software like Aldus PageMaker including versions of Lorem Ipsum.\n",
            100)));
    }

    [RelayCommand]
    public async Task MenuHelpDebugTriggerNewUpdateClicked()
    {
        //VersionChecker.Check(true);
        if (AppUpdater.IsUpdateAvailable) return;
        if (AppUpdater.CheckForUpdateCount == 0)
        {
            try
            {
                await AppUpdater.CheckForUpdatesAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
        }

        if (AppUpdater.Releases.Count > 0)
        {
            AppUpdater.ForceTriggerUpdateFromRelease(AppUpdater.Releases[0]);
        }
    }

    [RelayCommand]
    public async Task MenuNewVersionClicked()
    {
        var release = AppUpdater.LatestRelease;
        if (release is null) return;
        var asset = AppUpdater.GetCompatibleReleaseAsset(release);
        if (asset is null) return;

        var host = new SukiMessageBoxHost
        {
            Header =
                $"Do you like to update {About.Software} from v{About.VersionString} to v{AppUpdater.LatestReleaseTagVersionStr}?",
            Content = new MarkdownViewer
            {
                Markdown = $"""
                            ## Changelog:

                            {AppUpdater.GetChangelog()}
                            """,
                VerticalAlignment = VerticalAlignment.Stretch,
                HorizontalAlignment = HorizontalAlignment.Stretch
            }
        };

        var autoUpdateButton = SukiMessageBoxButtonsFactory.CreateButton(new MaterialIconText
            {
                Kind = MessageWindow.IconButtonDownload,
                Text = "Auto update"
            }
        );

        var manualUpdateButton = SukiMessageBoxButtonsFactory.CreateButton(new MaterialIconText
            {
                Kind = MessageWindow.IconButtonOpenBrowser,
                Text = "Manual update"
            }
        );

        var closeBtn = SukiMessageBoxButtonsFactory.CreateButton(SukiMessageBoxResult.Cancel);

        var buttons = string.IsNullOrWhiteSpace(release.HtmlUrl)
            ? new AvaloniaList<Button>(manualUpdateButton, closeBtn)
            : new AvaloniaList<Button>(autoUpdateButton, manualUpdateButton, closeBtn);

        host.ActionButtonsSource = buttons;

        var options = SukiMessageBoxUtilities.GetDefaultOptions();
        options = options with
        {
            Title = $"Update UVtools to v{AppUpdater.LatestReleaseTagVersionStr}?"
        };
        var result = await SukiMessageBox.ShowDialog(host, options);

        if (ReferenceEquals(result, autoUpdateButton))
        {
            IsGUIEnabled = false;
            try
            {
                ShowProgressWindow($"Downloading: {asset.Name}");
                Progress.Reset("Megabytes", (uint)(asset.Size / 1_000_000));
                try
                {
                    await AppUpdater.DownloadAndInstallUpdateAsync(release, Progress.Token);
                }
                catch
                {
                    // ignored
                }
            }
            finally
            {
                IsGUIEnabled = true;
            }
        }
        else if (ReferenceEquals(result, manualUpdateButton))
        {
            await HostSystem.OpenUrlAsync(release.HtmlUrl);
        }
    }

    #endregion

    #region Methods

    private void UpdateLoadedFileSize()
    {
        if (IsFileLoaded)
        {
            _loadedFileSize = SlicerFile!.FileInfo?.Length ?? 0;
            _loadedFileSizeRepresentation = SizeExtensions.SizeSuffix(_loadedFileSize);
        }
        else
        {
            _loadedFileSize = 0;
            _loadedFileSizeRepresentation = "N/A";
        }
    }

    private void UpdateTitle()
    {
        _titleStringBuilder.Clear();
        _titleStringBuilder.Append($"{About.Software} {About.VersionArch}   ");

        if (IsFileLoaded)
        {
            _titleStringBuilder.Append($"File: {SlicerFile!.Filename} ({_loadedFileSizeRepresentation})");
        }

        _titleStringBuilder.Append($"   RAM: {SizeExtensions.SizeSuffix(Environment.WorkingSet)}");

        var threads = IsProgressVisible ? ThreadPool.ThreadCount : 1;
        _titleStringBuilder.Append($"   Threads: {threads}");

        if (IsFileLoaded)
        {
            switch (LastStopWatch.ElapsedMilliseconds)
            {
                case < 1000:
                    _titleStringBuilder.Append($"   LO: {LastStopWatch.ElapsedMilliseconds}ms");
                    break;
                case < 60_000:
                    _titleStringBuilder.Append($"   LO: {LastStopWatch.Elapsed.Seconds}s");
                    break;
                default:
                    _titleStringBuilder.Append(
                        $"   LO: {LastStopWatch.Elapsed.Minutes}m {LastStopWatch.Elapsed.Seconds}s");
                    break;
            }

            if (CanSave)
            {
                _titleStringBuilder.Append("   [UNSAVED]");
            }

            if (SlicerFile!.DecodeType == FileFormat.FileDecodeType.Partial)
            {
                _titleStringBuilder.Append("   [PARTIAL MODE]");
            }
        }

        //_titleStringBuilder.Append($"   [{RuntimeInformation.RuntimeIdentifier}]");
#if DEBUG
        _titleStringBuilder.Append($"   [{RuntimeInformation.RuntimeIdentifier}] [DEBUG]");
#endif

        Title = _titleStringBuilder.ToString();
    }

    public async Task ProcessFiles(string[] files, bool openNewWindow = false,
        FileFormat.FileDecodeType fileDecodeType = FileFormat.FileDecodeType.Full)
    {
        if (files.Length == 0) return;

        if (IsFileLoaded && files.AsValueEnumerable().All(s =>
                OperationPCBExposure.ValidExtensions.AsValueEnumerable().Any(extension =>
                    s.EndsWith($".{extension}", StringComparison.OrdinalIgnoreCase))))
        {
            var operation = new OperationPCBExposure(SlicerFile!);
            operation.AddFiles(files);
            if (operation.Count == 0) return;
            if ((_globalModifiers & KeyModifiers.Shift) != 0) await RunOperation(operation);
            else await ShowRunOperation(operation);
            return;
        }

        for (var i = 0; i < files.Length; i++)
        {
            if (!File.Exists(files[i])) continue;

            if (files[i].EndsWith(".uvtop", StringComparison.OrdinalIgnoreCase))
            {
                if (!IsFileLoaded) continue;
                try
                {
                    var operation = Operation.Deserialize(files[i], SlicerFile);
                    if (operation is null) continue;
                    if ((_globalModifiers & KeyModifiers.Shift) != 0) await RunOperation(operation);
                    else await ShowRunOperation(operation);
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e);
                }

                continue;
            }

            if (files[i].EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                files[i].EndsWith(".csx", StringComparison.OrdinalIgnoreCase))
            {
                if (!IsFileLoaded) continue;
                try
                {
                    var operation = new OperationScripting(SlicerFile!);
                    //operation.FilePath = files[i];
                    await Task.Run(() => operation.ReloadScriptFromFile(files[i]));

                    if (operation.CanExecute)
                    {
                        if ((_globalModifiers & KeyModifiers.Shift) != 0) await RunOperation(operation);
                        else await ShowRunOperation(operation);
                    }
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e);
                }

                continue;
            }

            if (FileFormat.FindByExtensionOrFilePath(files[i]) is null) continue;

            if (i == 0 && !openNewWindow && (_globalModifiers & KeyModifiers.Shift) == 0)
            {
                await ProcessFile(files[i], fileDecodeType);
                continue;
            }

            EntryApplication.LaunchNewInstance(files[i]);
        }
    }

    [RelayCommand]
    public async Task ReloadFile()
    {
        if (!IsFileLoaded) return;
        if (CanSave
            && await this.MessageBoxQuestion("""
                                             You have unsaved changes. Reloading will discard them.
                                             Do you want to reload without saving?
                                             """,
                "Reload file - Unsaved changes") != SukiMessageBoxResult.Yes)
        {
            return;
        }

        await ProcessFile(SlicerFile!.FileFullPath!, SlicerFile.DecodeType, _actualLayer, SlicerFile.FallbackMachine);
    }

    private Task ProcessFile(string fileName, uint actualLayer = 0)
    {
        return ProcessFile(fileName, FileFormat.FileDecodeType.Full, actualLayer);
    }

    private async Task ProcessFile(string fileName, FileFormat.FileDecodeType fileDecodeType, uint actualLayer = 0,
        Core.Printer.Machine? fallbackMachine = null)
    {
        if (!File.Exists(fileName)) return;
        CloseFile();
        LayerModel3DView.ClearMeasure();
        var fileNameOnly = Path.GetFileName(fileName);
        SlicerFile = FileFormat.FindByExtensionOrFilePath(fileName, true);
        if (SlicerFile is null) return;
        SlicerFile.FallbackMachine = fallbackMachine;

        IsGUIEnabled = false;
        ShowProgressWindow($"Opening: {fileNameOnly}");

        /*var success = false;
        try
        {
            await SlicerFile.DecodeAsync(fileName, fileDecodeType, Progress);
            success = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception exception)
        {
            await this.MessageBoxError(exception.ToString(), "Error opening the file");
        }*/

        bool task;
        MissingMachineInformationException? missingMachineException = null;
        try
        {
            task = await Task.Run(() =>
            {
                try
                {
                    SlicerFile.Decode(fileName, fileDecodeType, Progress);
                    return true;
                }
                catch (MissingMachineInformationException ex) when (fallbackMachine is null)
                {
                    missingMachineException = ex;
                }
                catch (Exception ex)
                {
                    HandleException(ex, "Error opening the file");
                }


                return false;
            }, Progress.Token);
        }
        finally
        {
            IsGUIEnabled = true;
        }

        if (!task)
        {
            SlicerFile.Dispose();
            SlicerFile = null;

            if (missingMachineException is not null)
            {
                var machineSelector = new MachinePresetSelectorWindow(missingMachineException, fileNameOnly,
                    Path.GetExtension(fileName).TrimStart('.'));
                await machineSelector.ShowDialog(this);
                var machine = machineSelector.SelectedMachine;
                if (machineSelector.DialogResult == DialogResults.OK && machine is not null)
                {
                    await ProcessFile(fileName, fileDecodeType, actualLayer, machine);

                    // The file had no machine name and the decode set the preset name, replace it with the chosen one
                    var machineName = machineSelector.MachineName?.Trim();
                    if (machineSelector.IsMachineNameVisible && !string.IsNullOrEmpty(machineName)
                        && ReferenceEquals(SlicerFile?.FallbackMachine, machine))
                    {
                        SlicerFile.MachineName = machineName;
                    }
                }
            }

            return;
        }

        AddRecentFile(fileName);

        if (!SlicerFile.HaveLayers)
        {
            await this.MessageBoxError("It seems this file has no layers.  Possible causes could be:\n" +
                                       "- File is empty\n" +
                                       "- File is corrupted\n" +
                                       "- File has not been sliced\n" +
                                       "- An internal programing error\n\n" +
                                       "Please check your file and retry", "Error reading file");
            SlicerFile.Dispose();
            SlicerFile = null;
            return;
        }

        UpdateLoadedFileSize();

        var fileNameNoExt = SlicerFile.FilenameNoExt!;
        if (!FileFormat.IsFileNameValid(fileNameNoExt, out var message,
                Settings.Automations.FileNameOnlyAsciiCharacters))
        {
            var currentSetting = Settings.Automations.FileNameOnlyAsciiCharacters
                ? "restrict the file name to valid ASCII characters"
                : "allow all valid characters on the file name";
            if (await this.MessageBoxWaring($"{message}\n\n" +
                                            "Some printers can only show and print files with valid ASCII characters.\n" +
                                            "Ensure a proper file name is important, and then is recommended to rename the file with sane characters.\n" +
                                            $"Your current setting is to {currentSetting}. This option can be changed on \"Settings - Automations\".\n\n" +
                                            "Do you want to rename the file now?",
                    $"File \"{fileNameNoExt}\" have invalid characters",
                    SukiMessageBoxButtons.YesNo) ==
                SukiMessageBoxResult.Yes)
            {
                await RenameCurrentFile();
            }
        }

        if (Settings.Automations.AutoConvertFiles && SlicerFile.DecodeType == FileFormat.FileDecodeType.Full)
        {
            string? convertFileClass = null;
            string? convertFileExtension = null;
            switch (SlicerFile)
            {
                case SL1File sl1File:
                    convertFileClass = sl1File.LookupCustomValue<string>(SL1File.Keyword_FileClass, null);
                    convertFileExtension = sl1File.LookupCustomValue<string>(SL1File.Keyword_FileFormat, null);
                    break;
                case VDTFile vdtFile:
                    if (string.IsNullOrWhiteSpace(vdtFile.ManifestFile.Machine.UVToolsConvertTo) ||
                        vdtFile.ManifestFile.Machine.UVToolsConvertTo == "None")
                    {
                        convertFileClass = vdtFile.LookupCustomValue<string>(SL1File.Keyword_FileClass, null);
                        convertFileExtension = vdtFile.LookupCustomValue<string>(SL1File.Keyword_FileFormat, null);
                    }
                    else
                    {
                        convertFileExtension = vdtFile.ManifestFile.Machine.UVToolsConvertTo;
                    }

                    break;
            }

            if (!string.IsNullOrWhiteSpace(convertFileClass) || !string.IsNullOrWhiteSpace(convertFileExtension))
            {
                if (!string.IsNullOrWhiteSpace(convertFileExtension))
                    convertFileExtension = convertFileExtension.ToLower(CultureInfo.InvariantCulture);

                FileFormat? convertToFormat = null;
                FileExtension? fileExtension = null;
                if (!string.IsNullOrWhiteSpace(convertFileClass))
                {
                    convertToFormat = FileFormat.FindByType(convertFileClass);
                    if (convertToFormat is not null)
                    {
                        if (string.IsNullOrWhiteSpace(convertFileExtension))
                        {
                            fileExtension = convertToFormat.FileExtensions[0];
                        }
                        else
                        {
                            foreach (var extension in convertToFormat.FileExtensions)
                            {
                                if (extension.Extension.Equals(convertFileExtension))
                                {
                                    fileExtension = extension;
                                    break;
                                }
                            }
                        }
                    }
                    else if (!string.IsNullOrWhiteSpace(convertFileExtension))
                    {
                        fileExtension = FileFormat.FindExtension(convertFileExtension);
                        convertToFormat = fileExtension?.GetFileFormat();
                    }
                }
                else if (!string.IsNullOrWhiteSpace(convertFileExtension))
                {
                    fileExtension = FileFormat.FindExtension(convertFileExtension);
                    convertToFormat = fileExtension?.GetFileFormat();
                }


                if (fileExtension is not null && convertToFormat is not null)
                {
                    var directory = SlicerFile.DirectoryPath!;
                    var oldFile = SlicerFile.FileFullPath;
                    var oldFileName = SlicerFile.Filename;
                    var filenameNoExt = SlicerFile.FilenameNoExt;
                    var targetFilename = $"{filenameNoExt}.{convertFileExtension}";
                    var outputFile = Path.Combine(directory, targetFilename);
                    FileFormat? convertedFile = null;

                    var canConvert = true;
                    if (File.Exists(outputFile))
                    {
                        var result = await this.MessageBoxQuestion(
                            $"The file '{SlicerFile.Filename}' is about to get auto-converted to '{targetFilename}'.\n" +
                            $"But a file with same name already exists on the output directory '{directory}'.\n" +
                            "Do you want to overwrite the existing file?\n\n" +
                            "Yes: Overwrite the file.\n" +
                            "No: Choose a location for the file.\n" +
                            "Cancel: Do not auto-convert the file.",
                            $"File '{SlicerFile.Filename}' already exists",
                            SukiMessageBoxButtons.YesNoCancel);

                        if (result is SukiMessageBoxResult.Cancel or SukiMessageBoxResult.Abort)
                        {
                            canConvert = false;
                        }
                        else if (result == SukiMessageBoxResult.No)
                        {
                            using var file = await SaveFilePickerAsync(directory, filenameNoExt,
                                AvaloniaStatic.CreateFilePickerFileTypes(fileExtension.Description,
                                    convertFileExtension!));

                            if (file?.TryGetLocalPath() is { } filePath)
                            {
                                if (!filePath.EndsWith($".{convertFileExtension}"))
                                    filePath += $".{convertFileExtension}";
                                outputFile = filePath;
                            }
                            else
                            {
                                canConvert = false;
                            }
                        }
                    }

                    if (canConvert)
                    {
                        IsGUIEnabled = false;
                        ShowProgressWindow(
                            $"Converting {Path.GetFileName(SlicerFile.FileFullPath)} to {convertFileExtension}");

                        try
                        {
                            task = await Task.Run(() =>
                            {
                                try
                                {
                                    convertedFile = SlicerFile.Convert(convertToFormat, outputFile, 0, Progress);
                                    return true;
                                }
                                catch (Exception ex)
                                {
                                    HandleException(ex, "Error while converting the file");
                                }

                                return false;
                            }, Progress.Token);
                        }
                        finally
                        {
                            IsGUIEnabled = true;
                        }

                        if (task && convertedFile is not null)
                        {
                            SlicerFile = convertedFile;
                            AddRecentFile(SlicerFile!.FileFullPath!);

                            var removeSourceFile = false;
                            switch (Settings.Automations.RemoveSourceFileAfterAutoConversion)
                            {
                                case RemoveSourceFileAction.Yes:
                                    removeSourceFile = true;
                                    break;
                                case RemoveSourceFileAction.Prompt:
                                    if (await this.MessageBoxQuestion(
                                            $"File was successfully converted to: {targetFilename}\n" +
                                            $"Do you want to remove the source file: {oldFileName}",
                                            $"Remove source file: {oldFileName}") ==
                                        SukiMessageBoxResult.Yes) removeSourceFile = true;
                                    break;
                            }

                            if (removeSourceFile)
                            {
                                try
                                {
                                    File.Delete(oldFile!);
                                    RemoveRecentFile(oldFile!);
                                }
                                catch (Exception e)
                                {
                                    Debug.WriteLine(e);
                                }
                            }
                        }
                    }
                }
            }
        }

        /*bool modified = false;
        if (modified)
        {
            CanSave = true;
            if (Settings.Automations.SaveFileAfterModifications)
            {
                var saveCount = _savesCount;
                await SaveFile(null, true);
                _savesCount = saveCount;
            }
        }*/

        ClipboardManager.Init(SlicerFile);

        if (SlicerFile is not ImageFile && SlicerFile.DecodeType == FileFormat.FileDecodeType.Full)
        {
            List<MenuItem> menuItems = [];

            var convertMenu = new Dictionary<string, List<MenuItem>>();

            foreach (var fileFormat in FileFormat.AvailableFormats)
            {
                if (fileFormat is ImageFile) continue;

                List<MenuItem>? parentMenu;
                if (string.IsNullOrWhiteSpace(fileFormat.ConvertMenuGroup))
                {
                    parentMenu = menuItems;
                }
                else
                {
                    if (!convertMenu.TryGetValue(fileFormat.ConvertMenuGroup, out parentMenu))
                    {
                        parentMenu = [];

                        var subMenuItem = new MenuItem
                        {
                            Header = fileFormat.ConvertMenuGroup,
                            Tag = fileFormat.ConvertMenuGroup
                        };
                        menuItems.Add(subMenuItem);

                        convertMenu.TryAdd(fileFormat.ConvertMenuGroup, parentMenu);
                    }
                }


                foreach (var fileExtension in fileFormat.FileExtensions)
                {
                    if (!fileExtension.IsVisibleOnConvertMenu) continue;

                    var menuItem = new MenuItem
                    {
                        Header = fileExtension.Description,
                        Tag = fileExtension
                    };

                    menuItem.Click += ConvertToOnClick;

                    parentMenu.Add(menuItem);
                }
            }

            foreach (var menuItem in menuItems)
            {
                if (menuItem.Tag is not string group) continue;
                menuItem.ItemsSource = convertMenu[group];
            }

            MenuFileConvertItems = menuItems;
        }

        foreach (var menuItem in new[] { MenuTools, MenuCalibration, LayerActionsMenu })
        {
            foreach (var menuTool in menuItem)
            {
                if (menuTool.Tag is not Operation operation) continue;
                operation.SlicerFile = SlicerFile;
                menuTool.IsEnabled = operation.CanSpawn && (SlicerFile.DecodeType == FileFormat.FileDecodeType.Full ||
                                                            (SlicerFile.DecodeType ==
                                                             FileFormat.FileDecodeType.Partial &&
                                                             operation.CanRunInPartialMode));
            }
        }

        using var mat = SlicerFile.FirstLayer?.LayerMat;

        VisibleThumbnailIndex = 0;

        UpdateTitle();

        if (mat is not null)
        {
            if (Settings.LayerPreview.AutoRotateLayerBestView)
            {
                _showLayerImageRotated = mat.Height > mat.Width;
            }

            if (Settings.LayerPreview.AutoFlipLayerIfMirrored)
            {
                if (SlicerFile.DisplayMirror == FlipDirection.None)
                {
                    _showLayerImageFlipped = false;
                }
                else
                {
                    _showLayerImageFlipped = true;
                    _showLayerImageFlippedHorizontally =
                        SlicerFile.DisplayMirror is FlipDirection.Horizontally or FlipDirection.Both;
                    _showLayerImageFlippedVertically =
                        SlicerFile.DisplayMirror is FlipDirection.Vertically or FlipDirection.Both;
                }
            }

            UpdateLayerImageOrientation();

            _showLayerImageRealAspectRatio = Settings.LayerPreview.LayerRealAspectRatioOnLoad;

            if (mat.Size != SlicerFile.Resolution)
            {
                var result = await this.MessageBoxWaring(
                    $"Layer image resolution of {mat.Size} mismatch with printer resolution of {SlicerFile.Resolution}.\n" +
                    "1) Printing this file can lead to problems or malformed model, please verify your slicer printer settings;\n" +
                    "2) Processing this file with some of the tools can lead to program crash or dysfunction;\n" +
                    "3) If you used PrusaSlicer to slice this file, you must use it with compatible UVtools printer profiles (Help - Install profiles into PrusaSlicer).\n\n" +
                    "Click 'Yes' to auto fix and set the file resolution with the layer resolution, but only use this option if you are sure it's ok to!\n" +
                    "Click 'No' to continue as it is and ignore this warning, you can still repair issues and use some of the tools.",
                    "File and layer resolution mismatch!", SukiMessageBoxButtons.YesNo);
                if (result == SukiMessageBoxResult.Yes)
                {
                    SlicerFile.Resolution = mat.Size;
                    RaisePropertyChanged(nameof(LayerResolutionStr));
                    CanSave = true;
                }
            }
        }

        if (SlicerFile.LayerHeight <= 0)
        {
            await new MissingInformationWindow().ShowDialog(this);
        }

        if (SlicerFile.LayerHeight <= 0)
        {
            await this.MessageBoxWaring(
                $"This file have a incorrect or not present layer height of {SlicerFile.LayerHeight}mm\n" +
                $"It may not be required for some printers to work properly, but this information is crucial to {About.Software}.\n",
                "Incorrect layer height detected");
        }

        if (SlicerFile.AvailableVersionsCount > 0)
        {
            var extensions = SlicerFile.GetAvailableVersionsForExtension();
            if (extensions.Length > 0)
            {
                if (!extensions.AsValueEnumerable().Contains(SlicerFile.Version))
                {
                    var lastVersion = extensions[^1];
                    var result = await this.MessageBoxQuestion(
                        $"Your printer and file format seems only to support the following versions: ({string.Join(", ", extensions)}). However, the file comes with the version {SlicerFile.Version} set, which is outside the supported range.\n" +
                        $"Keeping that version may or not print on your machine, but can mislead {About.Software} to set and use features that your printer firmware doesn't support or vice versa leading to unexpected behaviors.\n\n" +
                        $"Do you want to change the version {SlicerFile.Version} to the latest supported version {lastVersion}?\n" +
                        $"Yes: Change to version {lastVersion}. (Highly recommended!)\n" +
                        $"No: Keep the version {SlicerFile.Version} while editing, but a latter full encode of the file will force the version {lastVersion}.",
                        $"File version {SlicerFile.Version} is outside the supported range for your printer");
                    if (result == SukiMessageBoxResult.Yes)
                    {
                        SlicerFile.Version = lastVersion;
                        CanSave = true;
                    }
                }
            }
        }

        var display = SlicerFile.Display;
        if (!display.HaveZero() &&
            //SlicerFile is not LGSFile &&
            ((SlicerFile.ResolutionX > SlicerFile.ResolutionY &&
              SlicerFile.DisplayWidth < SlicerFile.DisplayHeight)
             || (SlicerFile.ResolutionX < SlicerFile.ResolutionY &&
                 SlicerFile.DisplayWidth > SlicerFile.DisplayHeight)))
        {
            var ppm = SlicerFile.Ppmm;
            var ppmMax = ppm.Max();
            var xRatio = Math.Round(ppmMax - ppm.Width + 1);
            var yRatio = Math.Round(ppmMax - ppm.Height + 1);
            await this.MessageBoxWaring(
                "It looks like this file was sliced with an incorrect image ratio.\n" +
                "Printing this file may produce a stretched model with wrong proportions or a failed print.\n" +
                "Please go back to Slicer configuration and validate the printer resolution and display size.\n\n" +
                $"Resolution: {SlicerFile.Resolution}\n" +
                $"Display: {display}\n" +
                $"Ratio: {xRatio}:{yRatio}\n",
                "Incorrect image ratio detected");
        }

        UpdateLayerImagePixelAspectRatio();

        RefreshProperties();
        ResetDataContext();

        ForceUpdateActualLayer(SlicerFile.SanitizeLayerIndex(actualLayer));

        if (Settings.LayerPreview.ZoomToFitPrintVolumeBounds)
        {
            ZoomToFit();
        }

        SlicerFile.IssueManager.CollectionChanged += (sender, e) =>
        {
            UpdateLayerTrackerHighlightIssues();
            Dispatcher.UIThread.Post(async () => await RebuildLayer3DIssueOverlay());
        };

        if (SlicerFile.DecodeType == FileFormat.FileDecodeType.Full)
        {
            if (Settings.Issues.ComputeIssuesOnFileLoad ==
                UserSettings.IssuesUserSettings.ComputeIssuesOnFileLoadType.EnabledIssues)
            {
                _firstTimeOnIssues = false;
                await OnClickDetectIssues();
                if (SlicerFile.IssueManager.Count > 0)
                {
                    if (Settings.Issues.AutoRepairIssuesOnLoad)
                        await RunOperation(ToolRepairLayersControl.GetOperationRepairLayers());

                    if (SlicerFile.IssueManager.Count > 0)
                    {
                        SelectedTabItem = TabIssues;
                    }
                }
            }
            else if (Settings.Issues.ComputeIssuesOnFileLoad ==
                     UserSettings.IssuesUserSettings.ComputeIssuesOnFileLoadType.TimeInexpensiveIssues)
            {
                var config = GetIssuesDetectionConfiguration(false);
                config.PrintHeightConfig.Enable();
                config.EmptyLayerConfig.Enable();
                await ComputeIssues(config);
                if (SlicerFile.IssueManager.Count > 0)
                {
                    var operation = ToolRepairLayersControl.GetOperationDisabledRepair();
                    operation.RemoveEmptyLayers = true;
                    if (Settings.Issues.AutoRepairIssuesOnLoad) await RunOperation(operation);

                    if (SlicerFile.IssueManager.Count > 0)
                    {
                        _firstTimeOnIssues = false;
                        SelectedTabItem = TabIssues;
                    }
                }
            }
        }

        SlicerFile.PropertyChanged += SlicerFileOnPropertyChanged;

        PopulateSuggestions();

        /*if (SlicerFile is CTBEncryptedFile)
        {
            if (Settings.General.LockedFilesOpenCounter == 0)
            {
                await this.MessageBoxInfo(CTBEncryptedFile.Preamble, "Information");
            }

            Settings.General.LockedFilesOpenCounter++;
            if (Settings.General.LockedFilesOpenCounter >= UserSettings.GeneralUserSettings.LockedFilesMaxOpenCounter)
            {
                Settings.General.LockedFilesOpenCounter = 0;
            }
            UserSettings.Save();
        }*/

        if (Settings.Layer3DPreview.Build3DAfterFileOpen)
        {
            await RebuildLayer3DPreview();
        }

        if (!string.IsNullOrWhiteSpace(Settings.Automations.EventAfterFileLoadScriptFile) &&
            File.Exists(Settings.Automations.EventAfterFileLoadScriptFile))
        {
            Progress.CanCancel = false;
            Progress.Reset("Running \"After Load File\" script");
            await Task.Run(() =>
            {
                try
                {
                    var scriptText = File.ReadAllText(Settings.Automations.EventAfterFileLoadScriptFile);

                    if (ScriptParser.IsValidScript(scriptText))
                    {
                        var operation = new OperationScripting(SlicerFile!);
                        operation.ReloadScriptFromFile(Settings.Automations.EventAfterFileLoadScriptFile);
                        if (operation.CanExecute)
                        {
                            operation.Execute();
                        }
                    }
                    else
                    {
                        var state = Scripter.RunScript(scriptText, this).Result;
                        if (state.Exception is not null)
                        {
                            HandleException(state.Exception, "Event: After Load File (script error)");
                            Debug.WriteLine(state.Exception);
                        }
                    }
                }
                catch (Exception e)
                {
                    HandleException(e, "Event: After Load File (script error)");
                    Debug.WriteLine(e);
                }
            });
        }
        //TabGCode.IsVisible = HaveGCode;
    }

    private void SlicerFileOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SlicerFile.Thumbnails))
        {
            RefreshThumbnail();
            return;
        }

        if (e.PropertyName is nameof(SlicerFile.Resolution) or nameof(SlicerFile.Display))
        {
            RaisePropertyChanged(nameof(LayerResolutionStr));
            return;
        }

        if (e.PropertyName == nameof(SlicerFile.Ppmm))
        {
            RaisePropertyChanged(nameof(LayerZoomStr));
            return;
        }

        if (e.PropertyName == nameof(SlicerFile.PixelSize))
        {
            UpdateLayerImagePixelAspectRatio();
            return;
        }

        if (e.PropertyName is nameof(SlicerFile.LiftHeight) or nameof(SlicerFile.LiftSpeed)
            or nameof(SlicerFile.LiftHeight2) or nameof(SlicerFile.LiftSpeed2)
            or nameof(SlicerFile.BottomLiftHeight) or nameof(SlicerFile.BottomLiftSpeed)
            or nameof(SlicerFile.BottomLiftHeight2) or nameof(SlicerFile.BottomLiftSpeed2))
        {
            RequestLayerLiftsRefresh();
        }
    }

    private bool _layerLiftsRefreshRequested;

    /// <summary>
    /// Refreshes the lift values of the peel curve once after the lift settings changed, they can change many at once
    /// and from the thread of an operation.
    /// </summary>
    private void RequestLayerLiftsRefresh()
    {
        if (_layerLiftsRefreshRequested) return;
        _layerLiftsRefreshRequested = true;
        Dispatcher.UIThread.Post(() =>
        {
            _layerLiftsRefreshRequested = false;
            RefreshLayerLifts();
        }, DispatcherPriority.Background);
    }

    private void ShowProgressWindow(string title, string subTitle, bool canCancel = true)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            ProgressShow(title, canCancel);
            Progress.ItemName = subTitle;

            //ProgressWindow.SetTitle(title);
            //await ProgressWindow.ShowDialog(this);
        }
        else
        {
            Dispatcher.UIThread.Post(() =>
            {
                ProgressShow(title, canCancel);
                Progress.ItemName = subTitle;
                /*try
                {

                    //ProgressWindow.SetTitle(title);
                    //await ProgressWindow.ShowDialog(this);
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e);
                }*/
            });
        }
    }

    private void ShowProgressWindow(string title, bool canCancel = true)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            ProgressShow(title, canCancel);

            //ProgressWindow.SetTitle(title);
            //await ProgressWindow.ShowDialog(this);
        }
        else
        {
            Dispatcher.UIThread.Post(() =>
            {
                ProgressShow(title, canCancel);
                /*try
                {

                    //ProgressWindow.SetTitle(title);
                    //await ProgressWindow.ShowDialog(this);
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e);
                }*/
            });
        }
    }

    private async void ConvertToOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: FileExtension fileExtension }) return;

        var fileFormat = fileExtension.GetFileFormat();
        if (fileFormat is null) return;
        var version = fileFormat.DefaultVersion;
        var availableVersions = fileFormat.GetAvailableVersionsForExtension(fileExtension.Extension);

        if (availableVersions.Length > 1)
        {
            var versionSelectorWindow = new VersionSelectorWindow(fileFormat, fileExtension, availableVersions);
            await versionSelectorWindow.ShowDialog(this);
            switch (versionSelectorWindow.DialogResult)
            {
                case DialogResults.OK:
                    version = versionSelectorWindow.Version;
                    break;
                case DialogResults.Cancel:
                    return;
            }
        }

        using var file = await SaveFilePickerAsync(string.IsNullOrEmpty(Settings.General.DefaultDirectoryConvertFile)
                ? SlicerFile!.DirectoryPath
                : Settings.General.DefaultDirectoryConvertFile,
            SlicerFile!.FilenameNoExt,
            new List<FilePickerFileType>
                { AvaloniaStatic.CreateFilePickerFileType(fileExtension.Description, fileExtension.Extension) });

        if (file?.TryGetLocalPath() is not { } filePath) return;
        if (!filePath.EndsWith($".{fileExtension.Extension}")) filePath += $".{fileExtension.Extension}";

        IsGUIEnabled = false;
        var oldFileName = SlicerFile.Filename!;
        var oldFile = SlicerFile.FileFullPath!;
        ShowProgressWindow($"Converting {oldFileName} to {Path.GetExtension(filePath)}");

        bool task;
        try
        {
            task = await Task.Run(() =>
        {
            try
            {
                return SlicerFile.Convert(fileFormat, filePath, version, Progress) is not null;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                var extraMessage = string.Empty;
                if (SlicerFile is SL1File)
                {
                    extraMessage =
                        "Note: When converting from SL1 make sure you have the correct printer selected, you MUST use a UVtools base printer.\n" +
                        "Go to \"Help\" -> \"Install profiles into PrusaSlicer\" to install printers.\n";
                }

                Dispatcher.UIThread.InvokeAsync(async () =>
                    await this.MessageBoxError($"{extraMessage}{ex}", "Conversion unsuccessful"));
            }

            return false;
        }, Progress.Token);
        }
        finally
        {
            IsGUIEnabled = true;
        }

        if (task)
        {
            var question = await this.MessageBoxQuestion(
                $"Conversion completed in {LastStopWatch.ElapsedMilliseconds / 1000}s\n\n" +
                $"Do you want to open '{Path.GetFileName(filePath)}' in a new window?\n" +
                "Yes: Open in a new window.\n" +
                "No: Open in this window.\n" +
                "Cancel: Do not perform any action.\n",
                "Conversion complete", SukiMessageBoxButtons.YesNoCancel);

            switch (question)
            {
                case SukiMessageBoxResult.No:
                    await ProcessFile(filePath, _actualLayer);
                    break;
                case SukiMessageBoxResult.Yes:
                    EntryApplication.LaunchNewInstance(filePath);
                    break;
            }

            var removeSourceFile = false;
            switch (Settings.Automations.RemoveSourceFileAfterAutoConversion)
            {
                case RemoveSourceFileAction.Yes:
                    removeSourceFile = true;
                    break;
                case RemoveSourceFileAction.Prompt:
                    if (await this.MessageBoxQuestion(
                            $"File was successfully converted to: {Path.GetFileName(filePath)}\n" +
                            $"Do you want to remove the source file: {oldFileName}",
                            $"Remove source file: {oldFileName}") == SukiMessageBoxResult.Yes) removeSourceFile = true;
                    break;
            }

            if (removeSourceFile)
            {
                try
                {
                    File.Delete(oldFile!);
                    RemoveRecentFile(oldFile);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            }
        }
    }


    public async Task<bool> SaveFile(bool ignoreOverwriteWarning)
    {
        return await SaveFile(null, ignoreOverwriteWarning);
    }

    public async Task<bool> SaveFile(string? filepath = null, bool ignoreOverwriteWarning = false)
    {
        if (filepath is null) // Not save as
        {
            if (!ignoreOverwriteWarning && SavesCount == 0 && Settings.General.FileSavePromptOverwrite)
            {
                var result = await this.MessageBoxQuestion(
                    "Original input file will be overwritten.  Do you wish to proceed?", "Overwrite file?");

                if (result != SukiMessageBoxResult.Yes) return false;
            }
        }

        IsGUIEnabled = false;
        ShowProgressWindow($"Saving {Path.GetFileName(filepath)}");

        var oldFile = SlicerFile!.FileFullPath;
        var task = false;

        try
        {

        if (!string.IsNullOrWhiteSpace(Settings.Automations.EventBeforeFileSaveScriptFile) &&
            File.Exists(Settings.Automations.EventBeforeFileSaveScriptFile))
        {
            Progress.CanCancel = false;
            Progress.Reset("Running \"Before Save File\" script");
            await Task.Run(() =>
            {
                try
                {
                    var scriptText = File.ReadAllText(Settings.Automations.EventBeforeFileSaveScriptFile);

                    if (ScriptParser.IsValidScript(scriptText))
                    {
                        var operation = new OperationScripting(SlicerFile!);
                        operation.ReloadScriptFromFile(Settings.Automations.EventBeforeFileSaveScriptFile);
                        if (operation.CanExecute)
                        {
                            operation.Execute();
                        }
                    }
                    else
                    {
                        var state = Scripter.RunScript(scriptText, this).Result;
                        if (state.Exception is not null)
                        {
                            HandleException(state.Exception, "Event: Before Save File (script error)");
                            Debug.WriteLine(state.Exception);
                        }
                    }
                }
                catch (Exception e)
                {
                    HandleException(e, "Event: Before Save File (script error)");
                    Debug.WriteLine(e);
                }
            });

            Progress.CanCancel = true;
        }

        task = await Task.Run(() =>
        {
            try
            {
                SlicerFile.SaveAs(filepath, Progress);
                return true;
            }
            catch (Exception ex)
            {
                HandleException(ex, "Error while saving the file");
            }

            return false;
        }, Progress.Token);

        if (task)
        {
            SavesCount++;
            CanSave = false;
            UpdateLoadedFileSize();
            UpdateTitle();
            RefreshProperties(); // Some fields can change after encoding

            if (Settings.General.FileSaveUpdateNameWithNewInformation && oldFile == SlicerFile.FileFullPath)
            {
                try
                {
                    var newFilename = SlicerFile.FilenameStripExtensions!;
                    newFilename = Regex.Replace(newFilename, @"[0-9]+h[0-9]+m([0-9]+s)?", SlicerFile.PrintTimeString);
                    newFilename = Regex.Replace(newFilename, @"(([0-9]*[.])?[0-9]+)ml",
                        $"{SlicerFile.MaterialMillilitersInteger}ml");
                    if (SlicerFile.RenameFile(newFilename)) RemoveRecentFile(oldFile!);
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e);
                }
            }

            if (oldFile != SlicerFile.FileFullPath) AddRecentFile(SlicerFile!.FileFullPath!);

            if (!string.IsNullOrWhiteSpace(Settings.Automations.EventAfterFileSaveScriptFile) &&
                File.Exists(Settings.Automations.EventAfterFileSaveScriptFile))
            {
                Progress.CanCancel = false;
                Progress.Reset("Running \"After Save File\" script");
                await Task.Run(() =>
                {
                    try
                    {
                        var scriptText = File.ReadAllText(Settings.Automations.EventAfterFileSaveScriptFile);

                        if (ScriptParser.IsValidScript(scriptText))
                        {
                            var operation = new OperationScripting(SlicerFile!);
                            operation.ReloadScriptFromFile(Settings.Automations.EventAfterFileSaveScriptFile);
                            if (operation.CanExecute)
                            {
                                operation.Execute();
                            }
                        }
                        else
                        {
                            var state = Scripter.RunScript(scriptText, this).Result;
                            if (state.Exception is not null)
                            {
                                HandleException(state.Exception, "Event: After Save File (script error)");
                                Debug.WriteLine(state.Exception);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        HandleException(e, "Event: After Save File (script error)");
                        Debug.WriteLine(e);
                    }
                });
            }
        }
        }
        finally
        {
            IsGUIEnabled = true;
        }

        return task;
    }

    [RelayCommand]
    public async Task ResetLayersProperties()
    {
        if (!IsFileLoaded || !SlicerFile!.SupportPerLayerSettings) return;
        var currentModifiers = _globalModifiers;
        if (await this.MessageBoxQuestion(
                "Are you sure you want to reset layers properties with the global properties of the file?\n" +
                "1. The bottom layers will set with the global bottom properties.\n" +
                "2. The normal layers will set with the global normal properties.\n" +
                ((currentModifiers & KeyModifiers.Shift) != 0
                    ? $"3. Rebuild layers position with the file layer height of {SlicerFile.LayerHeight}mm\n\n"
                    : "\n") +
                $"This action will undo any modification you or {About.Software} made to layers (properties), reverting its information to the original state.",
                "Reset layers properties with the global properties of the file?") != SukiMessageBoxResult.Yes) return;

        SlicerFile.RebuildLayersProperties((currentModifiers & KeyModifiers.Shift) != 0);
        RefreshCurrentLayerData();
        CanSave = true;
    }

    [RelayCommand]
    public async Task IPrintedThisFile()
    {
        if (!IsFileLoaded) return;
        await ShowRunOperation(typeof(OperationIPrintedThisFile));
    }

    [RelayCommand]
    public async Task CopyParametersToFiles()
    {
        if (!IsFileLoaded) return;
        var filters = AvaloniaStatic.ToAvaloniaFileFilter(FileFormat.AllFileFiltersAvalonia);
        var orderedFilters = new List<FilePickerFileType> { filters[Settings.General.DefaultOpenFileExtensionIndex] };
        for (var i = 0; i < filters.Count; i++)
        {
            if (i == Settings.General.DefaultOpenFileExtensionIndex) continue;
            orderedFilters.Add(filters[i]);
        }

        var files = await OpenFilePickerAsync(Settings.General.DefaultDirectoryOpenFile,
            orderedFilters, allowMultiple: true);

        if (files.Count == 0) return;
        uint count = 0;
        IsGUIEnabled = false;
        ShowProgressWindow($"Copying parameters to {files.Count} files");

        Progress.Reset("Copying", (uint)files.Count);
        try
        {
        await Task.Run(async () =>
        {
            try
            {
                for (var i = 0; i < files.Count; i++)
                {
                    if (Progress.Token.IsCancellationRequested) return;
                    var path = files[i].TryGetLocalPath();
                    if (string.IsNullOrWhiteSpace(path) || SlicerFile!.FileFullPath == path) continue;
                    var slicerFile = FileFormat.Open(path, FileFormat.FileDecodeType.Partial, Progress);
                    if (slicerFile is null) continue;
                    var countTmp = FileFormat.CopyParameters(SlicerFile, slicerFile);
                    if (countTmp > 0)
                    {
                        slicerFile.Save(Progress);
                        count += countTmp;
                    }
                }
            }
            catch (Exception e)
            {
                await HandleException(e, "Copying parameters error");
                Debug.WriteLine(e);
            }
        });
        }
        finally
        {
            IsGUIEnabled = true;
        }

        if (count > 0)
        {
            await this.MessageBoxInfo($"{count} parameters were copied over {files.Count} files.",
                "Copy parameters to files");
        }
        else
        {
            await this.MessageBoxInfo("No parameters were copied to file(s).\n" +
                                      "- File(s) are invalid.\n" +
                                      "- Files(s) lack of properties to set.\n" +
                                      "- Files(s) properties are already equal.", "Copy parameters to files");
        }
    }

    [RelayCommand]
    public async Task ExtractFile()
    {
        if (!IsFileLoaded) return;

        var fileNameNoExt = SlicerFile!.FilenameNoExt!;

        var folders = await OpenFolderPickerAsync(string.IsNullOrEmpty(Settings.General.DefaultDirectoryExtractFile)
                ? SlicerFile.DirectoryPath
                : Settings.General.DefaultDirectoryExtractFile,
            $"A \"{fileNameNoExt}\" folder will be created within your selected folder to dump the contents.");
        if (folders.Count == 0) return;
        var finalPath = Path.Combine(folders[0].TryGetLocalPath()!, fileNameNoExt);

        IsGUIEnabled = false;
        ShowProgressWindow($"Extracting {Path.GetFileName(SlicerFile.FileFullPath)}");

        try
        {
            await Task.Run(() =>
            {
                try
                {
                    SlicerFile.Extract(finalPath, true, true, Progress);
                }
                catch (Exception ex)
                {
                    HandleException(ex, "Error while try extracting the file");
                }
            });
        }
        finally
        {
            IsGUIEnabled = true;
        }


        if (await this.MessageBoxQuestion(
                $"Extraction to {finalPath} completed in ({LastStopWatch.ElapsedMilliseconds / 1000}s)\n\n" +
                "'Yes' to open target folder, 'No' to continue.",
                "Extraction complete") == SukiMessageBoxResult.Yes)
        {
            await HostSystem.OpenDirectoryAsync(finalPath);
        }
    }

    [RelayCommand]
    public void OpenTerminal()
    {
        new TerminalWindow().Show(this);
    }

    #region Operations

    public async Task<Operation?> ShowRunOperation(Operation loadOperation)
    {
        return await ShowRunOperation(loadOperation.GetType(), loadOperation);
    }

    public async Task<Operation?> ShowRunOperation(Type type, Operation? loadOperation = null)
    {
        var operation = await ShowOperation(type, loadOperation);
        await RunOperation(operation);
        return operation;
    }

    public async Task<Operation?> ShowOperation(Type type, Operation? loadOperation = null)
    {
        var toolTypeBase = typeof(ToolControl);
        var calibrateTypeBase = typeof(CalibrateElephantFootControl);
        var classname = type.Name.StartsWith("OperationCalibrate")
            ? $"{calibrateTypeBase.Namespace}.{type.Name[Operation.ClassNameLength..]}Control"
            : $"{toolTypeBase.Namespace}.Tool{type.Name[Operation.ClassNameLength..]}Control";
        var controlType = Type.GetType(classname);
        ToolControl? control;

        var removeContent = false;
        if (controlType is null)
        {
            //controlType = toolTypeBase;
            removeContent = true;
            control = new ToolControl(type.CreateInstance<Operation>(SlicerFile!)!);
        }
        else
        {
            control = controlType.CreateInstance<ToolControl>();
            if (control is null) return null;
        }

        if (!control.CanRun)
        {
            return null;
        }

        if (SlicerFile!.DecodeType == FileFormat.FileDecodeType.Partial && !control.BaseOperation!.CanRunInPartialMode)
        {
            await this.MessageBoxError(
                $"The file was open in partial mode and the tool \"{control.BaseOperation.Title}\" is unable to run in this mode.\n" +
                "Please reload the file in full mode in order to use this tool.", "Unable to run in partial mode");
            return null;
        }

        if (removeContent)
        {
            control.IsVisible = false;
        }


        if (loadOperation is not null)
        {
            control.BaseOperation = loadOperation;
        }

        var window = new ToolWindow(control);
        await window.ShowDialog(this);
        if (window.DialogResult != DialogResults.OK) return null;
        var operation = control.BaseOperation;
        return operation;
    }

    public async Task<bool> RunOperation(Operation? baseOperation)
    {
        if (baseOperation is null) return false;
        // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
        baseOperation.SlicerFile ??= SlicerFile!;

        switch (baseOperation)
        {
            case OperationEditParameters operation:
                //operation.Execute(); Already applied inside control
                RefreshProperties();
                RefreshCurrentLayerData();
                ResetDataContext();

                PopulateSuggestions();

                CanSave = true;
                return true;
            case OperationIPrintedThisFile operation:
                await operation.ExecuteAsync();
                return true;
            case OperationRepairLayers operation:
                if (SlicerFile!.IssueManager.Count == 0)
                {
                    var config = GetIssuesDetectionConfiguration(false);
                    config.IslandConfig.Enabled =
                        operation.RepairIslands && operation.RemoveIslandsBelowEqualPixelCount > 0;
                    config.ResinTrapConfig.Enabled = operation.RepairResinTraps;

                    if (config.IslandConfig.Enabled || config.ResinTrapConfig.Enabled)
                    {
                        await ComputeIssues(config);
                    }
                }

                break;
        }

        IsGUIEnabled = false;
        ShowProgressWindow(baseOperation.ProgressTitle, baseOperation.CanCancel);
        if (baseOperation is not OperationEditVoxelObject)
            OperationSessionManager.Instance.Add(baseOperation);

        ClipboardManager.Snapshot();

        bool result;
        try
        {
            result = await Task.Run(() =>
            {
                try
                {
                    return baseOperation.Execute(Progress);
                }
                catch (OperationCanceledException) when (Progress.Token.IsCancellationRequested)
                {
                    return false;
                }
                catch (Exception ex)
                {
                    HandleException(ex, $"{baseOperation.Title} Error");
                }

                return false;
            }, Progress.Token);
        }
        catch (OperationCanceledException) when (Progress.Token.IsCancellationRequested)
        {
            result = false;
        }
        finally
        {
            IsGUIEnabled = true;
        }

        if (result)
        {
            var changedLayers = ClipboardManager.Clip(baseOperation) is not null;

            ShowLayer();
            RefreshProperties();
            ResetDataContext();

            PopulateSuggestions();

            CanSave = true;

            if (baseOperation is OperationRepairLayers)
            {
                await OnClickDetectIssues();
            }

            if (changedLayers && SlicerFile!.IssueManager.HaveIssues)
            {
                if (baseOperation.GetType().Name.StartsWith("OperationCalibrate"))
                {
                    IssuesClear();
                }
                else if (baseOperation
                         is OperationMove
                         or OperationEditVoxelObject
                         or OperationRotate
                         or OperationFlip
                         or OperationLithophane
                         or OperationLayerImport)
                {
                    // Recalculate issues due changed position
                    await OnClickDetectIssues();
                }
            }


            switch (baseOperation)
            {
                // Tools
                case OperationRepairLayers:
                    await OnClickDetectIssues();
                    break;
                case OperationMove moveOp:
                    if (SlicerFile!.IssueManager.HaveIssues &&
                        SlicerFile.BoundingRectangle != moveOp.OriginalBoundingRectangle)
                    {
                        // Recalculate issues due changed position
                        await OnClickDetectIssues();
                    }

                    break;
            }
        }
        else
        {
            ClipboardManager.RestoreSnapshot();
        }

        if (!string.IsNullOrWhiteSpace(baseOperation.AfterCompleteReport))
        {
            await this.MessageBoxInfo(baseOperation.AfterCompleteReport,
                $"{baseOperation.Title} report ({LastStopWatch.Elapsed.Hours}h{LastStopWatch.Elapsed.Minutes}m{LastStopWatch.Elapsed.Seconds}s)");
        }

        return result;
    }

    private void RefreshRecentFiles(bool reloadFiles = false)
    {
        if (reloadFiles) RecentFiles.Load();

        var items = new List<MenuItem>();

        foreach (var file in RecentFiles.Instance)
        {
            var item = new MenuItem
            {
                Header = Path.GetFileName(file).ReplaceFirst("_", "__"),
                Tag = file,
                IsEnabled = (!IsFileLoaded || SlicerFile!.FileFullPath != file) && File.Exists(file)
            };
            ToolTip.SetTip(item, file);
            ToolTip.SetPlacement(item, PlacementMode.Right);
            ToolTip.SetShowDelay(item, 100);
            items.Add(item);

            item.Click += MenuFileOpenRecentItemOnClick;
        }

        MenuFileOpenRecentItems = items;
    }

    private void RemoveRecentFile(string file)
    {
        if (string.IsNullOrWhiteSpace(file)) return;
        RecentFiles.Load();
        RecentFiles.Instance.Remove(file);
        RecentFiles.Save();
        RefreshRecentFiles();
    }

    private void RemoveRecentFile(IEnumerable<string> files)
    {
        RecentFiles.Load();
        foreach (var file in files)
        {
            RecentFiles.Instance.Remove(file);
        }

        RecentFiles.Save();
        RefreshRecentFiles();
    }

    private void AddRecentFile(string file)
    {
        if (string.IsNullOrWhiteSpace(file)) return;
        if (file == Path.Combine(App.ApplicationPath, About.DemoFile)) return;
        RecentFiles.Load();
        RecentFiles.Instance.Insert(0, file);
        RecentFiles.Save();
        RefreshRecentFiles();
    }

    private async void MenuFileOpenRecentItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string file }) return;
        if (IsFileLoaded && SlicerFile!.FileFullPath == file) return;

        if (_globalModifiers == KeyModifiers.Control)
        {
            if (await this.MessageBoxQuestion(
                    "Are you sure you want to purge the non-existing files from the recent list?",
                    "Purge the non-existing files?") == SukiMessageBoxResult.Yes)
            {
                /*if (_globalModifiers == KeyModifiers.Shift)
                {
                    RecentFiles.ClearFiles(true);
                    RefreshRecentFiles();
                    return;
                }*/
                if (RecentFiles.PurgenNonExistingFiles(true) > 0) RefreshRecentFiles();
            }

            return;
        }

        if ((_globalModifiers & KeyModifiers.Control) != 0 &&
            (_globalModifiers & KeyModifiers.Shift) != 0)
        {
            if (await this.MessageBoxQuestion(
                    $"Are you sure you want to remove the selected file from the recent list?\n{file}",
                    "Remove the file from recent list?") == SukiMessageBoxResult.Yes)
            {
                RemoveRecentFile(file);
            }

            return;
        }

        if (!File.Exists(file))
        {
            if (await this.MessageBoxQuestion($"The file: {file} does not exists anymore.\n" +
                                              "Do you want to remove this file from recent list?",
                    "The file does not exists") == SukiMessageBoxResult.Yes)
            {
                RecentFiles.Load();
                RecentFiles.Instance.Remove(file);
                RecentFiles.Save();

                RefreshRecentFiles();
            }

            return;
        }

        if (_globalModifiers == KeyModifiers.Shift) EntryApplication.LaunchNewInstance(file);
        else await ProcessFile(file);
    }

    #endregion

    #region Error Handling

    public Task<SukiMessageBoxResult> HandleException(Exception ex, string? title = null)
    {
        switch (ex)
        {
            case OperationCanceledException:
                return Task.FromResult(SukiMessageBoxResult.Cancel);
            case MessageException msgEx:
                return Dispatcher.UIThread.Invoke(() => this.MessageBoxError(msgEx.Message, title));
            case AggregateException aggEx:
            {
                var sb = new StringBuilder();

                if (aggEx.InnerExceptions.Count > 0)
                {
                    if (aggEx.InnerExceptions.Count == 1)
                    {
                        if (aggEx.InnerExceptions[0] is MessageException messageException)
                        {
                            if (messageException.Title is not null) title = messageException.Title;
                            sb.AppendLine(aggEx.InnerExceptions[0].Message);
                        }
                        else
                        {
                            sb.AppendLine(aggEx.InnerExceptions[0].ToString());
                        }
                    }
                    else
                    {
                        for (var i = 0; i < aggEx.InnerExceptions.Count; i++)
                        {
                            if (aggEx.InnerExceptions[i] is MessageException { Title: not null } messageException)
                            {
                                title = messageException.Title;
                            }

                            if (i > 0) sb.AppendLine("---------------");
                            sb.AppendLine(
                                $"({i + 1}) {(aggEx.InnerExceptions[i] is MessageException ? aggEx.InnerExceptions[i].Message : aggEx.InnerExceptions[i].ToString())}");
                        }
                    }
                }

                return Dispatcher.UIThread.Invoke(() => this.MessageBoxError(sb.ToString(), title));
            }
            default:
                return Dispatcher.UIThread.Invoke(() => this.MessageBoxError(ex.ToString(), title));
        }
    }

    #endregion

    #endregion
}
