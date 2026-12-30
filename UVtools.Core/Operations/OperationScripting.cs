/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using Microsoft.CodeAnalysis.CSharp.Scripting;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.CodeAnalysis.Scripting;
using System;
using System.IO;
using System.Xml.Serialization;
using UVtools.Core.FileFormats;
using UVtools.Core.Scripting;

namespace UVtools.Core.Operations;


#pragma warning disable CS0659 // Type overrides Object.Equals(object o) but does not override Object.GetHashCode()
public sealed partial class OperationScripting : Operation
#pragma warning restore CS0659 // Type overrides Object.Equals(object o) but does not override Object.GetHashCode()
{
    #region Members
    private EventHandler? _onScriptReloaded;
    public event EventHandler? OnScriptReload
    {
        add
        {
            _onScriptReloaded = null!;
            //_onScriptReloaded -= value;
            _onScriptReloaded += value;
        }
        remove => _onScriptReloaded -= value;
    }

    private string? _filePath;
    private ScriptState? _scriptState;

    #endregion

    #region Overrides

    public override bool CanRunInPartialMode => true;

    //public override bool CanHaveProfiles => false;
    public override string IconClass => "CodeTags";
    public override string Title => "Scripting";

    public override string Description =>
        $"Run external scripts to manipulate the loaded file.\n" +
        $"The scripts have wide access to your system and able to do modifications, read/write files, etc. " +
        $"Make sure to run only the scripts you trust! Or run UVtools in a sandbox while executing this.";

    public override string ConfirmationText =>
        $"run the {ScriptGlobals?.Script.Name} script from layers {LayerIndexStart} through {LayerIndexEnd}?";

    public override string ProgressTitle =>
        $"Scripting from layers {LayerIndexStart} through {LayerIndexEnd}";

    public override string ProgressAction => "Scripted layers";

    public override string? ValidateInternally()
    {
        if (!CanExecute)
        {
            if (ScriptGlobals is not null && About.Version.CompareTo(ScriptGlobals.Script.MinimumVersionToRun) >= 0)
            {
                return $"Unable to run due {About.Software} version {About.VersionString} is lower than required {ScriptGlobals.Script.MinimumVersionToRun}\n" +
                       $"Please update {About.Software} in order to run this script.";
            }

            return "Script is not loaded.";
        }

            var scriptValidation = _scriptState!.ContinueWithAsync<string?>("return ScriptValidate();").GetAwaiter().GetResult();
        return scriptValidation.ReturnValue;
    }

    public override string ToString()
    {
        var result = $"[{Path.GetFileName(_filePath)}]" + LayerRangeString;
        if (!string.IsNullOrEmpty(ProfileName)) result = $"{ProfileName}: {result}";
        return result;
    }

    #endregion

    #region Properties

    [XmlIgnore]
    public ScriptGlobals? ScriptGlobals { get; private set; }

    /// <summary>
    /// Gets or sets the script file path, only .cs and .csx files are accepted.
    /// </summary>
    /// <remarks>This is set while deserializing untrusted settings files, so it must never access the path:
    /// Probing a network path is enough to connect and authenticate to a remote host.
    /// The file existence is checked when the script is loaded.</remarks>
    public string? FilePath
    {
        get => _filePath;
        set
        {
            if (value is null)
            {
                SetProperty(ref _filePath, null);
            }
            else
            {
                if (!value.EndsWith(".csx") && !value.EndsWith(".cs")) return;
                if (!SetProperty(ref _filePath, value)) return;
            }

            OnPropertyChanged(nameof(HaveFile));
        }
    }

    [XmlIgnore]
    [ObservableProperty]
    public partial string? ScriptText { get; set; }

    public bool CanExecute => !string.IsNullOrWhiteSpace(_filePath) && _scriptState is not null && ScriptGlobals is not null && About.Version.CompareTo(ScriptGlobals.Script.MinimumVersionToRun) >= 0;

    public bool HaveFile => !string.IsNullOrWhiteSpace(_filePath);

    /*public override string ToString()
    {
        var result = $"[{_infillType}] [Wall: {_wallThickness}px] [B: {_infillBrightness}px] [T: {_infillThickness}px] [S: {_infillSpacing}px]" + LayerRangeString;
        if (!string.IsNullOrEmpty(ProfileName)) result = $"{ProfileName}: {result}";
        return result;
    }*/



    #endregion

    #region Constructor

    public OperationScripting() { }

    public OperationScripting(FileFormat slicerFile) : base(slicerFile)
    { }

    #endregion

    #region Equality

    private bool Equals(OperationScripting other)
    {
        return _filePath == other._filePath;
    }

    public override bool Equals(object? obj)
    {
        return ReferenceEquals(this, obj) || obj is OperationScripting other && Equals(other);
    }

    #endregion

    #region Methods

    public void ReloadScriptFromFile(string? filePath = null)
    {
        if (!string.IsNullOrWhiteSpace(filePath)) FilePath = filePath;
        if (string.IsNullOrWhiteSpace(_filePath) || !File.Exists(_filePath)) return;
        ReloadScriptFromText(File.ReadAllText(_filePath));
    }

    public void ReloadScriptFromText(string? text = null)
    {
        if (!string.IsNullOrWhiteSpace(text)) ScriptText = text;
        if (string.IsNullOrWhiteSpace(ScriptText)) return;

        ScriptText = ScriptParser.ParseScriptFromText(ScriptText);

        ScriptGlobals = new ScriptGlobals { SlicerFile = SlicerFile, Operation = this };

       _scriptState = CSharpScript.RunAsync(ScriptText,
            ScriptOptions.Default
                .AddReferences(typeof(About).Assembly)
                .WithAllowUnsafe(true),
            ScriptGlobals).GetAwaiter().GetResult();
        _scriptState.ContinueWithAsync("ScriptInit();").GetAwaiter().GetResult();

        OnPropertyChanged(nameof(CanExecute));
        _onScriptReloaded?.Invoke(this, EventArgs.Empty);
    }

    protected override bool ExecuteInternally(OperationProgress progress)
    {
        if (ScriptGlobals is null || _scriptState is null) return false;
        ScriptGlobals.Progress = progress;
        var scriptExecute = _scriptState.ContinueWithAsync<bool>("return ScriptExecute();").GetAwaiter().GetResult();
        return !progress.Token.IsCancellationRequested && scriptExecute.ReturnValue;
    }

    #endregion
}
