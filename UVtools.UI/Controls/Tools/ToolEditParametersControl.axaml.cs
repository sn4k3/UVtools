#region

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Material.Icons;
using Material.Icons.Avalonia;
using SukiUI.Theme;
using UVtools.Core.Extensions;
using UVtools.Core.FileFormats;
using UVtools.Core.Operations;
using UVtools.UI.Windows;
using ZLinq;

#endregion

namespace UVtools.UI.Controls.Tools;

public partial class ToolEditParametersControl : ToolControl
{
    public OperationEditParameters Operation => (BaseOperation as OperationEditParameters)!;

    public RowControl[] RowControls = [];

    public sealed class RowControl
    {
        private readonly FileFormat _slicerFile;
        private readonly FileFormat.PrintParameterModifier _limitsModifier;
        private readonly decimal _initialDisplayedValue;
        private bool _isCoercing;

        public FileFormat.PrintParameterModifier Modifier { get; }

        public Control FirstColumn;

        public TextBlock Name { get; }
        public NumericUpDown NumericUpDown { get; }

        /// <summary>
        /// Creates a row to edit a modifier
        /// </summary>
        /// <param name="slicerFile">File that stores the value, it defines the limits of the values that can be stored</param>
        /// <param name="modifier">Modifier to edit</param>
        /// <param name="limitsModifier">Modifier that defines the limits, when <paramref name="modifier"/> is a copy</param>
        public RowControl(
            FileFormat slicerFile,
            FileFormat.PrintParameterModifier modifier,
            FileFormat.PrintParameterModifier? limitsModifier = null
        )
        {
            _slicerFile = slicerFile;
            _limitsModifier = limitsModifier ?? modifier;
            Modifier = modifier;

            var constraints = slicerFile.GetPrintParameterModifierConstraints(_limitsModifier);
            // Rounding or clamping the displayed value must not mark the stored value as edited.
            _initialDisplayedValue = slicerFile.CoercePrintParameterModifierValue(
                _limitsModifier,
                modifier.OldValue
            );
            modifier.NewValue = modifier.OldValue;
            var label = ReferenceEquals(
                modifier,
                FileFormat.PrintParameterModifier.BottomLayerCount
            )
                ? modifier.Name
                : modifier
                    .Name.Replace(
                        "Bottom ",
                        string.Empty,
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    .FirstCharToUpper();

            var stackPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };

            if (ReferenceEquals(modifier, FileFormat.PrintParameterModifier.PositionZ))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Stairs });
            }
            else if (ReferenceEquals(modifier, FileFormat.PrintParameterModifier.BottomLayerCount))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Fire });
            }
            else if (
                ReferenceEquals(modifier, FileFormat.PrintParameterModifier.TransitionLayerCount)
            )
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Layers });
            }
            else if (
                label.Contains("delay", StringComparison.InvariantCultureIgnoreCase)
                || label.Contains("wait", StringComparison.InvariantCultureIgnoreCase)
            )
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Stopwatch });
            }
            else if (label.Contains("exposure", StringComparison.InvariantCultureIgnoreCase))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Eye });
            }
            else if (label.Contains("lift", StringComparison.InvariantCultureIgnoreCase))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.TrayArrowUp });
            }
            else if (label.Contains("retract", StringComparison.InvariantCultureIgnoreCase))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.TrayArrowDown });
            }
            else if (label.Contains("pwm", StringComparison.InvariantCultureIgnoreCase))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Brightness7 });
            }
            else if (label.Contains("pause", StringComparison.InvariantCultureIgnoreCase))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Pause });
            }
            else if (label.Contains("change resin", StringComparison.InvariantCultureIgnoreCase))
            {
                stackPanel.Children.Add(new MaterialIcon { Kind = MaterialIconKind.Flask });
            }

            Name = new TextBlock
            {
                Text = $"{label}:",
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0, 0, 10, 0),
                Tag = this,
            };

            stackPanel.Children.Add(Name);

            FirstColumn = stackPanel;

            if (!string.IsNullOrWhiteSpace(modifier.Description))
            {
                ToolTip.SetTip(Name, modifier.Description);
            }

            NumericUpDown = new NumericUpDown
            {
                //DecimalPlaces = modifier.DecimalPlates,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 2, 0, 0),
                Minimum = constraints.Minimum,
                Maximum = constraints.Maximum,
                Increment = constraints.Increment,
                FormatString =
                    constraints.DecimalPlates > 0 ? $"F{constraints.DecimalPlates}" : string.Empty,
                Value = _initialDisplayedValue,
                Tag = this,
                //Width = 100,
                MinWidth = 320,
                ClipValueToMinMax = true,
            };

            NumericUpDownExtensions.SetPrefix(NumericUpDown, $"({_initialDisplayedValue})  ");
            NumericUpDownExtensions.SetUnit(NumericUpDown, $" {modifier.ValueUnit}");
            NumericUpDownExtensions.SetResetText(
                NumericUpDown,
                constraints.DecimalPlates > 0
                    ? _initialDisplayedValue.ToString(
                        $"F{constraints.DecimalPlates}",
                        CultureInfo.InvariantCulture
                    )
                    : _initialDisplayedValue
            );

            NumericUpDown.ValueChanged += NewValueOnValueChanged;
            NumericUpDown.LostFocus += NumericUpDownOnLostFocus;
        }

        private void NewValueOnValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
        {
            if (_isCoercing)
            {
                return;
            }

            var storedValue = _slicerFile.CoercePrintParameterModifierValue(
                _limitsModifier,
                e.NewValue ?? 0
            );
            Modifier.NewValue =
                storedValue == _initialDisplayedValue ? Modifier.OldValue : storedValue;

            // The value is synced while typing, replacing it now would break the typing (5 of 55 would become 0),
            // so the stored value is only shown once the field loses the focus
            if (!NumericUpDown.IsKeyboardFocusWithin)
            {
                ShowStoredValue();
            }
        }

        private void NumericUpDownOnLostFocus(object? sender, RoutedEventArgs e) =>
            ShowStoredValue();

        /// <summary>
        /// Shows the value that will be stored, for example 55 mm/min is stored as 60 mm/min
        /// </summary>
        private void ShowStoredValue()
        {
            var displayedValue = Modifier.HasChanged ? Modifier.NewValue : _initialDisplayedValue;
            if (NumericUpDown.Value == displayedValue)
            {
                return;
            }

            _isCoercing = true;
            try
            {
                NumericUpDown.Value = displayedValue;
            }
            finally
            {
                _isCoercing = false;
            }
        }
    }

    private static (
        FileFormat.PrintParameterModifier modifierLeft,
        FileFormat.PrintParameterModifier modifierRight
    )[] TSMCModifierPairs =
    [
        new(
            FileFormat.PrintParameterModifier.BottomLiftHeight,
            FileFormat.PrintParameterModifier.BottomLiftHeight2
        ),
        new(
            FileFormat.PrintParameterModifier.BottomLiftSpeed,
            FileFormat.PrintParameterModifier.BottomLiftSpeed2
        ),
        new(
            FileFormat.PrintParameterModifier.BottomLiftAcceleration,
            FileFormat.PrintParameterModifier.BottomLiftAcceleration2
        ),
        //new (FileFormat.PrintParameterModifier.BottomRetractHeight, FileFormat.PrintParameterModifier.BottomRetractHeight2),
        new(
            FileFormat.PrintParameterModifier.BottomRetractSpeed,
            FileFormat.PrintParameterModifier.BottomRetractSpeed2
        ),
        new(
            FileFormat.PrintParameterModifier.BottomRetractAcceleration,
            FileFormat.PrintParameterModifier.BottomRetractAcceleration2
        ),
        new(
            FileFormat.PrintParameterModifier.LiftHeight,
            FileFormat.PrintParameterModifier.LiftHeight2
        ),
        new(
            FileFormat.PrintParameterModifier.LiftSpeed,
            FileFormat.PrintParameterModifier.LiftSpeed2
        ),
        new(
            FileFormat.PrintParameterModifier.LiftAcceleration,
            FileFormat.PrintParameterModifier.LiftAcceleration2
        ),
        //new (FileFormat.PrintParameterModifier.RetractHeight, FileFormat.PrintParameterModifier.RetractHeight2),
        new(
            FileFormat.PrintParameterModifier.RetractSpeed,
            FileFormat.PrintParameterModifier.RetractSpeed2
        ),
        new(
            FileFormat.PrintParameterModifier.RetractAcceleration,
            FileFormat.PrintParameterModifier.RetractAcceleration2
        ),
    ];

    public ToolEditParametersControl()
    {
        BaseOperation = new OperationEditParameters(SlicerFile!);
        if (!ValidateSpawn())
        {
            return;
        }

        InitializeComponent();
    }

    public void PopulateGrid()
    {
        var grid = Operation.PerLayerOverride ? PerLayerGrid : GlobalGrid;

        var gridCols = 2 - Convert.ToInt32(Operation.PerLayerOverride);
        if (grid.Children.Count > gridCols)
        {
            grid.Children.RemoveRange(gridCols, grid.Children.Count - gridCols);
        }
        if (grid.RowDefinitions.Count > 1)
        {
            grid.RowDefinitions.RemoveRange(1, grid.RowDefinitions.Count - 1);
        }

        RowControls = new RowControl[Operation.Modifiers.Length];
        var addedModifiers = new List<FileFormat.PrintParameterModifier>();

        var controlIndex = 0;
        var rowDict = new Dictionary<bool, int> { { true, 1 }, { false, 1 } };

        Control CreateTSMCfields(RowControl left, RowControl right)
        {
            var grid = new Grid
            {
                ColumnDefinitions = Operation.PerLayerOverride
                    ? new ColumnDefinitions("*,Auto,*")
                    : new ColumnDefinitions("Auto,Auto,*"),
            };

            var textBox = new TextBlock
            {
                Text = ">",
                Margin = new Thickness(5, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };

            left.NumericUpDown.MinWidth /= 2;
            left.NumericUpDown.ShowButtonSpinner = false;
            right.NumericUpDown.MinWidth /= 2;
            right.NumericUpDown.ShowButtonSpinner = false;

            if (!Operation.PerLayerOverride)
            {
                left.NumericUpDown.Width = 110;
                NumericUpDownExtensions.SetUnit(left.NumericUpDown, null);
                NumericUpDownExtensions.SetPrefix(left.NumericUpDown, null);

                right.NumericUpDown.Width = 180;
                NumericUpDownExtensions.SetPrefix(right.NumericUpDown, null);
            }

            grid.Children.Add(left.NumericUpDown);
            grid.Children.Add(textBox);
            grid.Children.Add(right.NumericUpDown);

            Grid.SetColumn(left.NumericUpDown, 0);
            Grid.SetColumn(textBox, 1);
            Grid.SetColumn(right.NumericUpDown, 2);

            return grid;
        }

        foreach (var modifier in Operation.Modifiers)
        {
            if (addedModifiers.Contains(modifier))
            {
                continue;
            }

            grid.RowDefinitions.Add(new RowDefinition());

            var isBottomLayer = !Operation.PerLayerOverride && modifier.Name.Contains("Bottom");
            var column = isBottomLayer || Operation.PerLayerOverride ? 0 : 3;

            var rowControl1 = new RowControl(SlicerFile!, modifier);
            RowControl? rowControl2 = null;
            grid.Children.Add(rowControl1.FirstColumn);

            Control valueContainer = rowControl1.NumericUpDown;

            Grid.SetRow(rowControl1.FirstColumn, rowDict[isBottomLayer]);
            Grid.SetColumn(rowControl1.FirstColumn, column++);

            foreach (var modifierPair in TSMCModifierPairs)
            {
                if (!ReferenceEquals(modifierPair.modifierLeft, modifier))
                {
                    continue;
                }

                if (!Operation.Modifiers.AsValueEnumerable().Contains(modifierPair.modifierRight))
                {
                    break;
                }

                rowControl2 = new RowControl(SlicerFile!, modifierPair.modifierRight);
                valueContainer = CreateTSMCfields(rowControl1, rowControl2);

                break;
            }

            if (
                rowControl2 is null
                && ReferenceEquals(modifier, FileFormat.PrintParameterModifier.BottomRetractHeight2)
            )
            {
                rowControl1.Name.Text = rowControl1
                    .Name.Text?.Replace("2) ", string.Empty)
                    .FirstCharToUpper();
                var rowControlVirtual = new RowControl(
                    SlicerFile!,
                    FileFormat.PrintParameterModifier.BottomRetractHeight2.Clone(),
                    FileFormat.PrintParameterModifier.BottomRetractHeight2
                )
                {
                    NumericUpDown =
                    {
                        Value = (decimal)(
                            Operation.PerLayerOverride
                                ? SlicerFile![Operation.LayerIndexStart].RetractHeight
                                : SlicerFile!.BottomRetractHeight
                        ),
                        IsReadOnly = true,
                        IsEnabled = false,
                    },
                };

                if (Operation.PerLayerOverride)
                {
                    NumericUpDownExtensions.SetPrefix(rowControlVirtual.NumericUpDown, null);
                    //rowControlVirtual.NumericUpDown.IsInitialValueVisible = false;
                }

                NumericUpDownExtensions.SetResetText(
                    rowControlVirtual.NumericUpDown,
                    rowControlVirtual.NumericUpDown.IsEnabled
                        ? rowControlVirtual.NumericUpDown.Value
                        : null
                );

                valueContainer = CreateTSMCfields(rowControlVirtual, rowControl1);
            }
            else if (
                rowControl2 is null
                && ReferenceEquals(modifier, FileFormat.PrintParameterModifier.RetractHeight2)
            )
            {
                rowControl1.Name.Text = rowControl1
                    .Name.Text?.Replace("2) ", string.Empty)
                    .FirstCharToUpper();
                var rowControlVirtual = new RowControl(
                    SlicerFile!,
                    FileFormat.PrintParameterModifier.RetractHeight2.Clone(),
                    FileFormat.PrintParameterModifier.RetractHeight2
                )
                {
                    NumericUpDown =
                    {
                        Value = (decimal)(
                            Operation.PerLayerOverride
                                ? SlicerFile![Operation.LayerIndexStart].RetractHeight
                                : SlicerFile!.RetractHeight
                        ),
                        IsReadOnly = true,
                        IsEnabled = false,
                    },
                };
                if (Operation.PerLayerOverride)
                {
                    NumericUpDownExtensions.SetPrefix(rowControlVirtual.NumericUpDown, null);
                    //rowControlVirtual.NumericUpDown.IsInitialValueVisible = false;
                }
                NumericUpDownExtensions.SetResetText(
                    rowControlVirtual.NumericUpDown,
                    rowControlVirtual.NumericUpDown.IsEnabled
                        ? rowControlVirtual.NumericUpDown.Value
                        : null
                );
                valueContainer = CreateTSMCfields(rowControlVirtual, rowControl1);
            }

            grid.Children.Add(valueContainer);
            Grid.SetRow(valueContainer, rowDict[isBottomLayer]);
            Grid.SetColumn(valueContainer, column);

            RowControls[controlIndex++] = rowControl1;
            addedModifiers.Add(modifier);
            if (rowControl2 is not null)
            {
                RowControls[controlIndex++] = rowControl2;
                addedModifiers.Add(rowControl2.Modifier);
            }
            rowDict[isBottomLayer]++;
        }
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        ParentWindow!.CloseWindowAfterProcess = false;
    }

    public void RefreshModifiers()
    {
        if (Operation.PerLayerOverride)
        {
            Operation.Modifiers = SlicerFile!.PrintParameterPerLayerModifiers;
            SlicerFile.RefreshPrintParametersPerLayerModifiersValues(Operation.LayerIndexStart);
        }
        else
        {
            Operation.Modifiers = SlicerFile!.PrintParameterModifiers;
            SlicerFile.RefreshPrintParametersModifiersValues();
        }
    }

    public override void Callback(ToolWindow.Callbacks callback)
    {
        switch (callback)
        {
            case ToolWindow.Callbacks.Init:
            case ToolWindow.Callbacks.AfterLoadProfile:
                if (callback is ToolWindow.Callbacks.Init)
                {
                    ParentWindow!.SelectCurrentLayer();
                    ParentWindow.LayerRangeSync = true;
                }

                PopulateGrid();
                Operation.PropertyChanged += OperationOnPropertyChanged;
                break;
        }
    }

    private void OperationOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Operation.LayerIndexStart) && Operation.PerLayerOverride)
        {
            SlicerFile!.RefreshPrintParametersPerLayerModifiersValues(Operation.LayerIndexStart);
            PopulateGrid();
            return;
        }
        if (e.PropertyName == nameof(Operation.PerLayerOverride))
        {
            RefreshModifiers();
            ParentWindow!.LayerRangeVisible = Operation.PerLayerOverride;
            PopulateGrid();
            return;
        }
    }

    public override Task<bool> OnAfterProcess()
    {
        Operation.Execute();
        RefreshModifiers();
        PopulateGrid();
        return Task.FromResult(true);
    }
}
