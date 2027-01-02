// This source is subject to the Microsoft Public License (Ms-PL).
// Please see http://go.microsoft.com/fwlink/?LinkID=131993 for details.
// All other rights reserved.

#nullable disable

using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Utils;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Controls.DataGridClipboard;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Avalonia.Controls
{
    /// <summary>
    /// Clipboard operations
    /// </summary>
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
    partial class DataGrid
    {
        /// <summary>
        /// Identifies the <see cref="CopyingRowClipboardContent"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridRowClipboardEventArgs> CopyingRowClipboardContentEvent =
            RoutedEvent.Register<DataGrid, DataGridRowClipboardEventArgs>(nameof(CopyingRowClipboardContent), RoutingStrategies.Bubble);

        /// <summary>
        /// This method raises the CopyingRowClipboardContent event.
        /// </summary>
        /// <param name="e">Contains the necessary information for generating the row clipboard content.</param>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void OnCopyingRowClipboardContent(DataGridRowClipboardEventArgs e)
        {
            e.RoutedEvent ??= CopyingRowClipboardContentEvent;
            e.Source ??= this;
            RaiseEvent(e);
        }


        /// <summary>
        /// Handles the case where a copy gesture has been invoked.
        /// </summary>
        /// <returns>Whether or not the DataGrid handled the key press.</returns>
        private bool ProcessCopyKey()
        {
            if (ClipboardCopyMode == DataGridClipboardCopyMode.None)
            {
                return false;
            }

            return CopySelectionToClipboard();
        }

        private bool ProcessPasteKey()
        {
            if (!CanUserPaste || IsReadOnly)
            {
                return false;
            }

            PasteFromClipboard();
            return true;
        }

        /// <summary>
        /// Copies the current selection to the clipboard using the configured export formats and exporter.
        /// </summary>
        /// <returns>True when the copy request was accepted; the clipboard data may be written asynchronously.</returns>
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
        bool CopySelectionToClipboard()
        {
            return CopySelectionToClipboard(ClipboardExportFormat, ClipboardExporter);
        }

        /// <summary>
        /// Copies the current selection to the clipboard using the provided formats and the configured exporter.
        /// </summary>
        /// <param name="formats">The formats that should be emitted by the default exporter.</param>
        /// <returns>True when the copy request was accepted; the clipboard data may be written asynchronously.</returns>
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
        bool CopySelectionToClipboard(DataGridClipboardExportFormat formats)
        {
            return CopySelectionToClipboard(formats, ClipboardExporter);
        }

        /// <summary>
        /// Copies the current selection to the clipboard using the provided formats and exporter.
        /// </summary>
        /// <param name="formats">The formats that should be emitted by the default exporter.</param>
        /// <param name="exporter">A custom exporter used to build the clipboard data.</param>
        /// <returns>True when the copy request was accepted; the clipboard data may be written asynchronously.</returns>
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
        bool CopySelectionToClipboard(DataGridClipboardExportFormat formats, IDataGridClipboardExporter? exporter)
        {
            if (ClipboardCopyMode == DataGridClipboardCopyMode.None)
            {
                return false;
            }

            var rows = BuildClipboardRows();
            if (rows.Count == 0)
            {
                return false;
            }

            var activeExporter = exporter ?? new DataGridClipboardExporter(ClipboardFormatExporters);
            var normalizedFormat = exporter == null
                ? NormalizeClipboardFormats(formats)
                : formats;
            var data = activeExporter.BuildClipboardData(
                new DataGridClipboardExportContext(
                    this,
                    rows,
                    ClipboardCopyMode,
                    normalizedFormat,
                    SelectionUnit));

            if (data == null)
            {
                return false;
            }

            return CopyToClipboard(data);
        }

        private List<DataGridRowClipboardEventArgs> BuildClipboardRows()
        {
            var rows = new List<DataGridRowClipboardEventArgs>();

            if (SelectionUnit == DataGridSelectionUnit.FullRow)
            {
                if (SelectedItems.Count == 0)
                {
                    return rows;
                }

                if (ClipboardCopyMode == DataGridClipboardCopyMode.IncludeHeader)
                {
                    DataGridRowClipboardEventArgs headerArgs = new DataGridRowClipboardEventArgs(null, true, CopyingRowClipboardContentEvent, this);
                    foreach (DataGridColumn column in ColumnsInternal.GetVisibleColumns())
                    {
                        headerArgs.ClipboardRowContent.Add(new DataGridClipboardCellContent(null, column, column.Header));
                    }
                    OnCopyingRowClipboardContent(headerArgs);
                    rows.Add(headerArgs);
                }

                HashSet<DataGridCellSpan> emittedMergedSpans = _isCellMergingActive ? new HashSet<DataGridCellSpan>() : null;

                for (int index = 0; index < SelectedItems.Count; index++)
                {
                    object item = SelectedItems[index];
                    int rowIndex = _isCellMergingActive ? DataConnection.IndexOf(item) : -1;
                    DataGridRowClipboardEventArgs itemArgs = new DataGridRowClipboardEventArgs(item, false, CopyingRowClipboardContentEvent, this);
                    foreach (DataGridColumn column in ColumnsInternal.GetVisibleColumns())
                    {
                        object content = GetClipboardCellContentForMerge(item, rowIndex, column, emittedMergedSpans);
                        itemArgs.ClipboardRowContent.Add(new DataGridClipboardCellContent(item, column, content));
                    }
                    OnCopyingRowClipboardContent(itemArgs);
                    rows.Add(itemArgs);
                }
            }
            else
            {
                var validCells = SelectedCells?.Where(c => c.IsValid).ToList();
                if (validCells == null || validCells.Count == 0)
                {
                    return rows;
                }

                var orderedColumns = validCells
                    .Select(c => c.Column)
                    .Where(c => c != null)
                    .Distinct()
                    .OrderBy(c => c.DisplayIndex)
                    .ThenBy(c => c.Index)
                    .ToList();

                if (ClipboardCopyMode == DataGridClipboardCopyMode.IncludeHeader)
                {
                    DataGridRowClipboardEventArgs headerArgs = new DataGridRowClipboardEventArgs(null, true, CopyingRowClipboardContentEvent, this);
                    foreach (var column in orderedColumns)
                    {
                        headerArgs.ClipboardRowContent.Add(new DataGridClipboardCellContent(null, column, column.Header));
                    }
                    OnCopyingRowClipboardContent(headerArgs);
                    rows.Add(headerArgs);
                }

                HashSet<DataGridCellSpan> emittedMergedSpans = _isCellMergingActive ? new HashSet<DataGridCellSpan>() : null;

                foreach (var rowGroup in validCells.GroupBy(c => c.RowIndex).OrderBy(g => g.Key))
                {
                    var item = DataConnection?.GetDataItem(rowGroup.Key);
                    DataGridRowClipboardEventArgs itemArgs = new DataGridRowClipboardEventArgs(item, false, CopyingRowClipboardContentEvent, this);
                    var rowCells = new Dictionary<DataGridColumn, DataGridCellInfo>();
                    foreach (var cell in rowGroup)
                    {
                        if (cell.Column != null)
                        {
                            rowCells[cell.Column] = cell;
                        }
                    }

                    foreach (var column in orderedColumns)
                    {
                        if (rowCells.TryGetValue(column, out var cell))
                        {
                            object content = GetClipboardCellContentForMerge(item ?? cell.Item, rowGroup.Key, cell.Column, emittedMergedSpans);
                            itemArgs.ClipboardRowContent.Add(new DataGridClipboardCellContent(item, cell.Column, content));
                        }
                        else
                        {
                            itemArgs.ClipboardRowContent.Add(new DataGridClipboardCellContent(item, column, string.Empty));
                        }
                    }
                    OnCopyingRowClipboardContent(itemArgs);
                    rows.Add(itemArgs);
                }
            }

            return rows;
        }

        private object GetClipboardCellContentForMerge(
            object item,
            int rowIndex,
            DataGridColumn column,
            HashSet<DataGridCellSpan> emittedMergedSpans)
        {
            if (!_isCellMergingActive || emittedMergedSpans == null || rowIndex < 0 || column == null)
            {
                return column.GetCellValue(item, column.ClipboardContentBinding);
            }

            int userColIndex = GetUserColumnIndex(column);
            if (userColIndex >= 0 && TryGetMergedCellSpan(rowIndex, userColIndex, out var span))
            {
                if (!emittedMergedSpans.Add(span))
                {
                    return string.Empty;
                }

                object anchorItem = span.StartRowIndex == rowIndex
                    ? item
                    : DataConnection?.GetDataItem(span.StartRowIndex) ?? item;
                DataGridColumn anchorColumn = Columns[span.StartColumnIndex];
                return anchorColumn.GetCellValue(anchorItem, anchorColumn.ClipboardContentBinding);
            }

            return column.GetCellValue(item, column.ClipboardContentBinding);
        }

        private static DataGridClipboardExportFormat NormalizeClipboardFormats(DataGridClipboardExportFormat formats)
        {
            return formats switch
            {
                DataGridClipboardExportFormat.None => DataGridClipboardExportFormat.Text,
                DataGridClipboardExportFormat.Text => DataGridClipboardExportFormat.Text,
                DataGridClipboardExportFormat.Csv => DataGridClipboardExportFormat.Csv,
                DataGridClipboardExportFormat.Html => DataGridClipboardExportFormat.Html,
                DataGridClipboardExportFormat.Markdown => DataGridClipboardExportFormat.Markdown,
                DataGridClipboardExportFormat.Xml => DataGridClipboardExportFormat.Xml,
                DataGridClipboardExportFormat.Yaml => DataGridClipboardExportFormat.Yaml,
                DataGridClipboardExportFormat.Json => DataGridClipboardExportFormat.Json,
                _ => DataGridClipboardExportFormat.Text
            };
        }

        private async void PasteFromClipboard()
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null)
            {
                return;
            }

            var text = await clipboard.TryGetTextAsync();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            PasteText(text);
        }

        internal bool PasteText(string text)
        {
            var model = ClipboardImportModel;
            if (model == null)
            {
                return false;
            }

            var selectedCells = SelectedCells?.Where(c => c.IsValid).ToList() ?? new List<DataGridCellInfo>();
            var context = new DataGridClipboardImportContext(this, text, selectedCells);
            return model.Paste(context);
        }

        internal bool TrySetCellValue(object item, int columnIndex, string text)
        {
            if (columnIndex < 0 || columnIndex >= ColumnsItemsInternal.Count)
            {
                return false;
            }

            var column = ColumnsItemsInternal[columnIndex];
            if (column == null || GetColumnEffectiveReadOnlyState(column))
            {
                return false;
            }

            var binding = column.ClipboardContentBinding;
            var bindingPath = GetColumnBindingPath(column);
            if (string.IsNullOrWhiteSpace(bindingPath))
            {
                bindingPath = GetBindingPath(binding);
            }
            if (string.IsNullOrWhiteSpace(bindingPath))
            {
                return false;
            }

            // Without reflection the value type and the setter come from the value accessor of the column.
            var accessor = DataGridReflectionFeature.IsEnabled
                ? null
                : DataGridColumnMetadata.ResolveValueAccessor(column, bindingPath);
            var propertyType = accessor != null
                ? accessor.CanWrite ? accessor.ValueType : null
                : ReflectionPropertyPath.GetPropertyType(item.GetType(), bindingPath);
            if (propertyType == null)
            {
                return false;
            }

            object converted;
            if (!TryConvertClipboardText(binding, text, propertyType, out converted))
            {
                return false;
            }

            if (converted == AvaloniaProperty.UnsetValue || converted == BindingOperations.DoNothing)
            {
                return false;
            }

            if (accessor != null)
            {
                accessor.SetValue(item, converted);
                return true;
            }

            return ReflectionPropertyPath.TrySetValue(item, bindingPath, converted);
        }

        private bool TryConvertClipboardText(BindingBase binding, string text, Type propertyType, out object converted)
        {
            converted = null;

            var converter = BindingCloneHelper.GetConverter(binding);
            if (converter != null)
            {
                var culture = BindingCloneHelper.GetConverterCulture(binding) ?? CultureInfo.CurrentCulture;
                try
                {
                    converted = converter.ConvertBack(text, propertyType, BindingCloneHelper.GetConverterParameter(binding), culture);
                }
                catch
                {
                    if (!AllowPasteConverterFallback)
                    {
                        return false;
                    }

                    return TryConvertClipboardTextFallback(text, propertyType, out converted);
                }

                if (converted != AvaloniaProperty.UnsetValue && converted != BindingOperations.DoNothing)
                {
                    return true;
                }

                if (!AllowPasteConverterFallback)
                {
                    return false;
                }

                return TryConvertClipboardTextFallback(text, propertyType, out converted);
            }

            return TryConvertClipboardTextFallback(text, propertyType, out converted);
        }

        private static bool TryConvertClipboardTextFallback(string text, Type propertyType, out object converted)
        {
            try
            {
                converted = DataGridValueConverter.Instance.ConvertBack(text, propertyType, null, CultureInfo.CurrentCulture);
            }
            catch
            {
                converted = null;
                return false;
            }

            return true;
        }


        private bool CopyToClipboard(IAsyncDataTransfer data)
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;

            if (clipboard == null)
            {
                return false;
            }

            if (data == null)
            {
                return false;
            }

            var copyTask = TryCopyToClipboardAsync(clipboard, data);
            if (copyTask.IsCompleted)
            {
                var result = copyTask.Status == TaskStatus.RanToCompletion && copyTask.Result;
                if (!result)
                {
                    Debug.WriteLine("[DataGrid] Clipboard copy failed.");
                }
                return result;
            }

            _ = copyTask.ContinueWith(
                task =>
                {
                    var succeeded = task.Status == TaskStatus.RanToCompletion && task.Result;
                    if (!succeeded)
                    {
                        Debug.WriteLine("[DataGrid] Clipboard copy failed.");
                    }
                },
                TaskScheduler.Default);

            return true;
        }

        private static async Task<bool> TryCopyToClipboardAsync(IClipboard clipboard, IAsyncDataTransfer data)
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    await clipboard.SetDataAsync(data);
                    return true;
                }
                catch
                {
                    if (attempt == 2)
                    {
                        return false;
                    }

                    await Task.Delay(10);
                }
            }

            return false;
        }

        private ContentControl _clipboardContentControl;


        /// <summary>
        /// This event is raised by OnCopyingRowClipboardContent method after the default row content is prepared.
        /// Event listeners can modify or add to the row clipboard content.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridRowClipboardEventArgs> CopyingRowClipboardContent
        {
            add => AddHandler(CopyingRowClipboardContentEvent, value);
            remove => RemoveHandler(CopyingRowClipboardContentEvent, value);
        }


        /// <summary>
        /// This is an empty content control that's used during the DataGrid's copy procedure
        /// to determine the value of a ClipboardContentBinding for a particular column and item.
        /// </summary>
        internal ContentControl ClipboardContentControl
        {
            get
            {
                if (_clipboardContentControl == null)
                {
                    _clipboardContentControl = new ContentControl();
                }
                return _clipboardContentControl;
            }
        }

    }
}
