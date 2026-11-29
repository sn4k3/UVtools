/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

#region

using System;
using UVtools.Core.Exceptions;
using UVtools.Core.FileFormats;
using UVtools.Core.Printer;
using ZLinq;

#endregion

namespace UVtools.UI.Windows;

/// <summary>
/// Asks for a machine preset to supply the resolution and display size of a file that does not store them
/// </summary>
public partial class MachinePresetSelectorWindow : GenericWindow
{
    public string DescriptionText { get; } = string.Empty;

    public Machine[] Machines { get; } = Machine.Machines;

    /// <summary>
    /// Gets the <see cref="Machines"/> that match <see cref="SearchText"/>
    /// </summary>
    public Machine[] FilteredMachines
    {
        get;
        private set => RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>
    /// Gets or sets the search text, every space separated word must be found in the machine name or resolution
    /// </summary>
    public string? SearchText
    {
        get;
        set
        {
            if (!RaiseAndSetIfChanged(ref field, value))
            {
                return;
            }

            var selectedMachine = SelectedMachine;
            FilteredMachines = FilterMachines(value);
            // The list clears the selection when the selected machine is filtered out, restore it when it shows again
            if (
                selectedMachine is not null
                && FilteredMachines.AsValueEnumerable().Contains(selectedMachine)
            )
            {
                SelectedMachine = selectedMachine;
            }
        }
    }

    public Machine? SelectedMachine
    {
        get;
        set
        {
            if (!RaiseAndSetIfChanged(ref field, value) || value is null)
            {
                return;
            }

            MachineName = value.Name;
        }
    }

    /// <summary>
    /// Gets or sets the machine name to set on the file, follows the <see cref="SelectedMachine"/>.
    /// Only used when the file machine name is empty or unknown, see <see cref="IsMachineNameVisible"/>
    /// </summary>
    public string? MachineName
    {
        get;
        set => RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>
    /// Gets if the file machine name is empty or unknown and then <see cref="MachineName"/> is set on the file
    /// </summary>
    public bool IsMachineNameVisible { get; }

    public MachinePresetSelectorWindow()
    {
        InitializeComponent();
        DialogResult = DialogResults.Cancel;
        FilteredMachines = Machines;
    }

    /// <param name="exception">The exception thrown while decoding the file</param>
    /// <param name="fileName">The file name to show</param>
    /// <param name="fileExtension">The file extension, used to prefer the presets made for that format</param>
    public MachinePresetSelectorWindow(
        MissingMachineInformationException exception,
        string fileName,
        string? fileExtension
    )
        : this()
    {
        var fileMachineName = exception.MachineName?.Trim();
        if (fileMachineName == FileFormat.DefaultMachineName)
        {
            fileMachineName = null;
        }

        IsMachineNameVisible = string.IsNullOrEmpty(fileMachineName);

        DescriptionText =
            $"The file \"{fileName}\" does not contain the resolution and/or display size needed to generate the layer images.\n"
            + (
                string.IsNullOrEmpty(fileMachineName)
                    ? string.Empty
                    : $"Machine name on the file: {fileMachineName}\n"
            )
            + "Select the printer this file was sliced for. A wrong printer will produce wrongly sized layers.";

        SelectedMachine = FindMachine(fileMachineName, fileExtension);
        DataContext = this;
    }

    private Machine[] FilterMachines(string? searchText)
    {
        var terms = searchText?.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        ) ?? [];
        if (terms.Length == 0)
        {
            return Machines;
        }

        return Machines
            .AsValueEnumerable()
            .Where(machine =>
            {
                var text = $"{machine.Name} {machine.ResolutionX}x{machine.ResolutionY}";
                return terms
                    .AsValueEnumerable()
                    .All(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
            })
            .ToArray();
    }

    /// <summary>
    /// Finds the preset that best matches the machine name stored in the file
    /// </summary>
    private Machine? FindMachine(string? machineName, string? fileExtension)
    {
        if (string.IsNullOrEmpty(machineName))
        {
            return null;
        }

        return Machines
            .AsValueEnumerable()
            .Where(machine =>
                machine.Name.Contains(machineName, StringComparison.OrdinalIgnoreCase)
                || machineName.Contains(machine.Model, StringComparison.OrdinalIgnoreCase)
            )
            // Prefer the preset made for this file format, e.g. "Proxima 6 SVGX", then the exact name, then the longest model
            .OrderByDescending(machine =>
                !string.IsNullOrEmpty(fileExtension)
                && machine.Model.Contains(fileExtension, StringComparison.OrdinalIgnoreCase)
            )
            .ThenByDescending(machine =>
                machine.Name.Equals(machineName, StringComparison.OrdinalIgnoreCase)
                || machine.Model.Equals(machineName, StringComparison.OrdinalIgnoreCase)
            )
            .ThenByDescending(machine => machine.Model.Length)
            .FirstOrDefault();
    }

    public void Select()
    {
        if (SelectedMachine is null)
        {
            return;
        }

        DialogResult = DialogResults.OK;
        Close();
    }
}
