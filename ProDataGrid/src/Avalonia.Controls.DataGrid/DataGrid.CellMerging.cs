// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Avalonia.Controls.Utils;
using Avalonia.Utilities;

namespace Avalonia.Controls
{
    /// <summary>
    /// Cell merging / spanning support for <see cref="DataGrid"/>.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    partial class DataGrid
    {
        // Kept outside DataGrid so grids without cell merging carry zero extra per-instance state.
        private static readonly ConditionalWeakTable<DataGrid, CellMergeRuntimeState> s_cellMergeStates = new();

        private sealed class CellMergeRuntimeState
        {
            public DataGridCellMergeMode Mode;
            public DataGridCellMergeDirection Direction = DataGridCellMergeDirection.Vertical;
            public IDataGridCellMergeProvider? Provider;
            public IEqualityComparer<object>? Comparer;
            public int LayoutVersion;
            public int LastArrangedFirstDisplayedSlot = -1;
            public readonly Dictionary<(int RowIndex, int ColumnIndex), DataGridCellSpan> SpanCache = new();
            public readonly HashSet<(int RowIndex, int ColumnIndex)> NonMergedCache = new();
        }

        /// <summary>
        /// Identifies the <see cref="CellMergeMode"/> property.
        /// </summary>
        public static readonly StyledProperty<DataGridCellMergeMode> CellMergeModeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridCellMergeMode>(
                nameof(CellMergeMode),
                defaultValue: DataGridCellMergeMode.None);

        /// <summary>
        /// Identifies the <see cref="CellMergeDirection"/> property.
        /// </summary>
        public static readonly StyledProperty<DataGridCellMergeDirection> CellMergeDirectionProperty =
            AvaloniaProperty.Register<DataGrid, DataGridCellMergeDirection>(
                nameof(CellMergeDirection),
                defaultValue: DataGridCellMergeDirection.Vertical);

        /// <summary>
        /// Identifies the <see cref="CellMergeProvider"/> property.
        /// </summary>
        public static readonly DirectProperty<DataGrid, IDataGridCellMergeProvider?> CellMergeProviderProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IDataGridCellMergeProvider?>(
                nameof(CellMergeProvider),
                o => o.CellMergeProvider,
                (o, v) => o.CellMergeProvider = v);

        /// <summary>
        /// Identifies the <see cref="CellMergeComparer"/> property.
        /// </summary>
        public static readonly StyledProperty<IEqualityComparer<object>?> CellMergeComparerProperty =
            AvaloniaProperty.Register<DataGrid, IEqualityComparer<object>?>(
                nameof(CellMergeComparer));

        /// <summary>
        /// Gets or sets how cells are merged in this grid.
        /// </summary>
        public DataGridCellMergeMode CellMergeMode
        {
            get => GetValue(CellMergeModeProperty);
            set => SetValue(CellMergeModeProperty, value);
        }

        /// <summary>
        /// Gets or sets the directions in which adjacent equal values are merged when
        /// <see cref="CellMergeMode"/> is <see cref="DataGridCellMergeMode.AdjacentEqualValues"/>.
        /// </summary>
        public DataGridCellMergeDirection CellMergeDirection
        {
            get => GetValue(CellMergeDirectionProperty);
            set => SetValue(CellMergeDirectionProperty, value);
        }

        /// <summary>
        /// Gets or sets an optional provider supplying explicit merged cell spans in current view coordinates.
        /// </summary>
        public IDataGridCellMergeProvider? CellMergeProvider
        {
            get => s_cellMergeStates.TryGetValue(this, out var state) ? state.Provider : null;
            set
            {
                var old = CellMergeProvider;
                if (ReferenceEquals(old, value))
                {
                    return;
                }

                if (old is INotifyCellMergeChanged oldNotify)
                {
                    WeakEventHandlerManager.Unsubscribe<EventArgs, DataGrid>(
                        oldNotify,
                        nameof(INotifyCellMergeChanged.CellMergesChanged),
                        OnCellMergeProviderChanged);
                }

                if (value != null || s_cellMergeStates.TryGetValue(this, out _))
                {
                    var state = s_cellMergeStates.GetOrCreateValue(this);
                    state.Provider = value;
                }

                if (value is INotifyCellMergeChanged newNotify)
                {
                    WeakEventHandlerManager.Subscribe<INotifyCellMergeChanged, EventArgs, DataGrid>(
                        newNotify,
                        nameof(INotifyCellMergeChanged.CellMergesChanged),
                        OnCellMergeProviderChanged);
                }

                RaisePropertyChanged(CellMergeProviderProperty, old, value);
                UpdateCellMergingActiveState();
                InvalidateCellMerges();
            }
        }

        /// <summary>
        /// Gets or sets an optional equality comparer used when <see cref="CellMergeMode"/>
        /// is <see cref="DataGridCellMergeMode.AdjacentEqualValues"/>.
        /// </summary>
        public IEqualityComparer<object>? CellMergeComparer
        {
            get => GetValue(CellMergeComparerProperty);
            set => SetValue(CellMergeComparerProperty, value);
        }

        internal bool IsCellMergingActive => _isCellMergingActive;

        internal int CellMergeLayoutVersion =>
            _isCellMergingActive && s_cellMergeStates.TryGetValue(this, out var state)
                ? state.LayoutVersion
                : 0;

        internal int LastMergedFirstDisplayedSlot
        {
            get => _isCellMergingActive && s_cellMergeStates.TryGetValue(this, out var state)
                ? state.LastArrangedFirstDisplayedSlot
                : -1;
            set
            {
                if (_isCellMergingActive && s_cellMergeStates.TryGetValue(this, out var state))
                {
                    state.LastArrangedFirstDisplayedSlot = value;
                }
            }
        }

        private void OnCellMergeModeChanged(AvaloniaPropertyChangedEventArgs e)
        {
            var mode = e.GetNewValue<DataGridCellMergeMode>();
            if (mode != DataGridCellMergeMode.None || s_cellMergeStates.TryGetValue(this, out _))
            {
                s_cellMergeStates.GetOrCreateValue(this).Mode = mode;
            }

            UpdateCellMergingActiveState();
            InvalidateCellMerges();
        }

        private void OnCellMergeDirectionChanged(AvaloniaPropertyChangedEventArgs e)
        {
            var direction = e.GetNewValue<DataGridCellMergeDirection>();
            if (s_cellMergeStates.TryGetValue(this, out var state) || direction != DataGridCellMergeDirection.Vertical)
            {
                s_cellMergeStates.GetOrCreateValue(this).Direction = direction;
            }

            if (_isCellMergingActive)
            {
                InvalidateCellMerges();
            }
        }

        private void OnCellMergeComparerChanged(AvaloniaPropertyChangedEventArgs e)
        {
            var comparer = e.GetNewValue<IEqualityComparer<object>?>();
            if (comparer != null || s_cellMergeStates.TryGetValue(this, out _))
            {
                s_cellMergeStates.GetOrCreateValue(this).Comparer = comparer;
            }

            if (_isCellMergingActive)
            {
                InvalidateCellMerges();
            }
        }

        private void OnCellMergeProviderChanged(object? sender, EventArgs e)
        {
            InvalidateCellMerges();
        }

        private void UpdateCellMergingActiveState()
        {
            bool active = false;
            if (s_cellMergeStates.TryGetValue(this, out var state))
            {
                active = state.Mode == DataGridCellMergeMode.AdjacentEqualValues
                    || (state.Mode == DataGridCellMergeMode.Explicit && state.Provider != null);
            }

            if (_isCellMergingActive == active)
            {
                return;
            }

            _isCellMergingActive = active;
            RefreshVirtualCellBackendIfEligibilityChanged();

            if (!active)
            {
                ResetDisplayedMergedCellStates();
            }
        }

        /// <summary>
        /// Clears cached cell merge spans and requests a layout refresh of displayed rows.
        /// </summary>
        public void InvalidateCellMerges()
        {
            if (s_cellMergeStates.TryGetValue(this, out var state))
            {
                state.SpanCache.Clear();
                state.NonMergedCache.Clear();
                state.LayoutVersion++;
            }

            if (_isCellMergingActive)
            {
                InvalidateRowsMeasure(true);
                InvalidateRowsArrange();
                RequestSelectionOverlayRefresh();
            }
        }

        internal void InvalidateCellMergesIfActive()
        {
            if (_isCellMergingActive)
            {
                InvalidateCellMerges();
            }
        }

        private void ResetDisplayedMergedCellStates()
        {
            foreach (Control element in DisplayData.GetScrollingElements())
            {
                if (element is DataGridRow row)
                {
                    ResetRowMergedCellState(row);
                }
            }

            DisplayData.ForEachRecycledRow(ResetRowMergedCellState);
            InvalidateRowsMeasure(true);
            InvalidateRowsArrange();
        }

        internal static void ResetRowMergedCellState(DataGridRow row)
        {
            if (row == null)
            {
                return;
            }

            if (row.ZIndex != 0)
            {
                row.ZIndex = 0;
            }

            for (int i = 0; i < row.Cells.Count; i++)
            {
                var cell = row.Cells[i];
                cell.ClearMergedState();
                if (cell.OwningColumn != null)
                {
                    cell.IsVisible = cell.OwningColumn.IsVisible;
                }
            }
        }

        /// <summary>
        /// Attempts to resolve the merged cell span containing (<paramref name="rowIndex"/>, <paramref name="columnIndex"/>)
        /// in current view coordinates (where <paramref name="columnIndex"/> is the zero-based index into <see cref="Columns"/>).
        /// </summary>
        public bool TryGetMergedCellSpan(int rowIndex, int columnIndex, out DataGridCellSpan span)
        {
            if (!_isCellMergingActive ||
                DataConnection == null ||
                rowIndex < 0 ||
                rowIndex >= DataConnection.Count ||
                columnIndex < 0 ||
                columnIndex >= Columns.Count ||
                !s_cellMergeStates.TryGetValue(this, out var state))
            {
                span = default;
                return false;
            }

            var key = (rowIndex, columnIndex);
            if (state.SpanCache.TryGetValue(key, out span))
            {
                return true;
            }

            if (state.NonMergedCache.Contains(key))
            {
                span = default;
                return false;
            }

            // Cap cache size to prevent unbounded memory growth across huge virtualized datasets.
            if (state.SpanCache.Count + state.NonMergedCache.Count > 16384)
            {
                state.SpanCache.Clear();
                state.NonMergedCache.Clear();
            }

            if (TryComputeMergedSpan(state, rowIndex, columnIndex, out span) && span.IsMerged)
            {
                CacheSpan(state, span);
                return true;
            }

            state.NonMergedCache.Add(key);
            span = default;
            return false;
        }

        /// <summary>
        /// Returns the merged cell span containing (<paramref name="rowIndex"/>, <paramref name="columnIndex"/>),
        /// or a 1x1 span if the cell is not merged.
        /// </summary>
        public DataGridCellSpan GetMergedCellSpan(int rowIndex, int columnIndex)
        {
            if (TryGetMergedCellSpan(rowIndex, columnIndex, out var span))
            {
                return span;
            }

            return new DataGridCellSpan(Math.Max(0, rowIndex), Math.Max(0, columnIndex), 1, 1);
        }

        internal int GetUserColumnIndex(DataGridColumn column)
        {
            if (column == null || column == ColumnsInternal.FillerColumn || column == ColumnsInternal.RowGroupSpacerColumn)
            {
                return -1;
            }

            int offset = ColumnsInternal.RowGroupSpacerColumn.IsRepresented ? 1 : 0;
            int candidate = column.Index - offset;
            if (candidate >= 0 && candidate < Columns.Count && ReferenceEquals(Columns[candidate], column))
            {
                return candidate;
            }

            return Columns.IndexOf(column);
        }

        internal int GetInternalColumnIndexFromUserIndex(int userColumnIndex)
        {
            if (userColumnIndex < 0 || userColumnIndex >= Columns.Count)
            {
                return -1;
            }

            return Columns[userColumnIndex].Index;
        }

        internal bool TryGetInternalColumnMergedSpan(
            int rowIndex,
            int internalColumnIndex,
            out DataGridCellSpan span,
            out int anchorInternalColumnIndex)
        {
            span = default;
            anchorInternalColumnIndex = internalColumnIndex;

            if (!_isCellMergingActive ||
                rowIndex < 0 ||
                IsColumnOutOfBounds(internalColumnIndex))
            {
                return false;
            }

            var column = ColumnsItemsInternal[internalColumnIndex];
            int userColumnIndex = GetUserColumnIndex(column);
            if (userColumnIndex < 0)
            {
                return false;
            }

            if (!TryGetMergedCellSpan(rowIndex, userColumnIndex, out span))
            {
                return false;
            }

            anchorInternalColumnIndex = GetInternalColumnIndexFromUserIndex(span.StartColumnIndex);
            return anchorInternalColumnIndex >= 0;
        }

        internal bool TryResolveMergedAnchor(
            int rowIndex,
            int internalColumnIndex,
            out int anchorRowIndex,
            out int anchorInternalColumnIndex,
            out DataGridCellSpan span)
        {
            anchorRowIndex = rowIndex;
            anchorInternalColumnIndex = internalColumnIndex;
            span = default;

            if (!TryGetInternalColumnMergedSpan(rowIndex, internalColumnIndex, out span, out int resolvedAnchorCol))
            {
                return false;
            }

            anchorRowIndex = span.StartRowIndex;
            anchorInternalColumnIndex = resolvedAnchorCol;
            return true;
        }

        internal void NormalizeSlotAndColumnForMergedCell(ref int columnIndex, ref int slot)
        {
            if (!_isCellMergingActive || slot < 0 || columnIndex < 0 || IsGroupSlot(slot))
            {
                return;
            }

            int rowIndex = RowIndexFromSlot(slot);
            if (TryResolveMergedAnchor(rowIndex, columnIndex, out int anchorRow, out int anchorCol, out _))
            {
                int anchorSlot = SlotFromRowIndex(anchorRow);
                if (anchorSlot >= 0 && anchorSlot < SlotCount)
                {
                    slot = anchorSlot;
                    columnIndex = anchorCol;
                }
            }
        }

        internal DataGridCellRange ExpandCellRangeForMergedSpans(DataGridCellRange range)
        {
            if (!_isCellMergingActive || DataConnection == null)
            {
                return range;
            }

            int startRow = range.StartRow;
            int endRow = range.EndRow;
            int startDisplayCol = range.StartColumn;
            int endDisplayCol = range.EndColumn;

            // Fixed-point expansion (bounded to avoid pathological loops) so any intersecting merged span is included whole.
            for (int pass = 0; pass < 8; pass++)
            {
                bool expanded = false;
                for (int r = startRow; r <= endRow; r++)
                {
                    foreach (DataGridColumn col in ColumnsInternal.GetVisibleColumns())
                    {
                        if (col.DisplayIndex < startDisplayCol || col.DisplayIndex > endDisplayCol)
                        {
                            continue;
                        }

                        int userCol = GetUserColumnIndex(col);
                        if (userCol < 0 || !TryGetMergedCellSpan(r, userCol, out var span))
                        {
                            continue;
                        }

                        if (span.StartRowIndex < startRow)
                        {
                            startRow = span.StartRowIndex;
                            expanded = true;
                        }

                        if (span.EndRowIndex > endRow)
                        {
                            endRow = span.EndRowIndex;
                            expanded = true;
                        }

                        DataGridColumn anchorCol = Columns[span.StartColumnIndex];
                        DataGridColumn endCol = Columns[span.EndColumnIndex];
                        int minDisplay = Math.Min(anchorCol.DisplayIndex, endCol.DisplayIndex);
                        int maxDisplay = Math.Max(anchorCol.DisplayIndex, endCol.DisplayIndex);
                        if (minDisplay < startDisplayCol)
                        {
                            startDisplayCol = minDisplay;
                            expanded = true;
                        }

                        if (maxDisplay > endDisplayCol)
                        {
                            endDisplayCol = maxDisplay;
                            expanded = true;
                        }
                    }
                }

                if (!expanded)
                {
                    break;
                }
            }

            return new DataGridCellRange(startRow, endRow, startDisplayCol, endDisplayCol);
        }

        internal void AddMergedOrSingleCellSelection(int columnIndex, int slot, List<DataGridCellInfo> added)
        {
            if (_isCellMergingActive &&
                slot >= 0 &&
                !IsGroupSlot(slot) &&
                TryGetInternalColumnMergedSpan(RowIndexFromSlot(slot), columnIndex, out var span, out _))
            {
                for (int r = span.StartRowIndex; r <= span.EndRowIndex; r++)
                {
                    int targetSlot = SlotFromRowIndex(r);
                    if (targetSlot < 0 || targetSlot >= SlotCount)
                    {
                        continue;
                    }

                    for (int c = span.StartColumnIndex; c <= span.EndColumnIndex; c++)
                    {
                        int internalCol = GetInternalColumnIndexFromUserIndex(c);
                        if (internalCol >= 0)
                        {
                            AddSingleCellSelection(internalCol, targetSlot, added);
                        }
                    }
                }

                return;
            }

            AddSingleCellSelection(columnIndex, slot, added);
        }

        internal void RemoveMergedOrSingleCellSelection(int columnIndex, int slot, List<DataGridCellInfo> removed)
        {
            if (_isCellMergingActive &&
                slot >= 0 &&
                !IsGroupSlot(slot) &&
                TryGetInternalColumnMergedSpan(RowIndexFromSlot(slot), columnIndex, out var span, out _))
            {
                for (int r = span.StartRowIndex; r <= span.EndRowIndex; r++)
                {
                    int targetSlot = SlotFromRowIndex(r);
                    if (targetSlot < 0 || targetSlot >= SlotCount)
                    {
                        continue;
                    }

                    for (int c = span.StartColumnIndex; c <= span.EndColumnIndex; c++)
                    {
                        int internalCol = GetInternalColumnIndexFromUserIndex(c);
                        if (internalCol >= 0)
                        {
                            RemoveCellSelectionFromSlot(targetSlot, internalCol, removed);
                        }
                    }
                }

                return;
            }

            RemoveCellSelectionFromSlot(slot, columnIndex, removed);
        }

        internal int GetFirstDisplayedDataRowIndex()
        {
            int firstSlot = DisplayData.FirstScrollingSlot;
            int lastSlot = DisplayData.LastScrollingSlot;
            if (firstSlot < 0 || lastSlot < firstSlot)
            {
                return -1;
            }

            for (int slot = firstSlot; slot <= lastSlot; slot++)
            {
                if (!IsGroupSlot(slot) && !_collapsedSlotsTable.Contains(slot))
                {
                    return RowIndexFromSlot(slot);
                }
            }

            return -1;
        }

        internal double ComputeMergedSpanWidth(DataGridColumn anchorColumn, int columnSpan)
        {
            if (anchorColumn == null || columnSpan <= 1)
            {
                return anchorColumn?.LayoutRoundedWidth ?? 0;
            }

            double width = anchorColumn.ActualWidth;
            DataGridColumn current = anchorColumn;
            for (int i = 1; i < columnSpan; i++)
            {
                DataGridColumn next = ColumnsInternal.GetNextVisibleColumn(current);
                if (next == null || next.FrozenPosition != anchorColumn.FrozenPosition)
                {
                    break;
                }

                width += next.ActualWidth;
                current = next;
            }

            return width;
        }

        internal double ComputeMergedSpanHeight(int hostRowIndex, int endRowIndex, double hostRowHeight)
        {
            if (endRowIndex <= hostRowIndex)
            {
                return hostRowHeight;
            }

            double totalHeight = hostRowHeight;
            double fallbackRowHeight = double.IsFinite(RowHeight) && RowHeight > 0
                ? RowHeight
                : Math.Max(hostRowHeight, RowHeightEstimate);

            for (int r = hostRowIndex + 1; r <= endRowIndex; r++)
            {
                int slot = SlotFromRowIndex(r);
                if (slot >= DisplayData.FirstScrollingSlot &&
                    slot <= DisplayData.LastScrollingSlot &&
                    !DisplayData.HasVirtualScrollingElements &&
                    DisplayData.GetDisplayedElement(slot) is DataGridRow displayedRow)
                {
                    double h = displayedRow.DesiredSize.Height;
                    totalHeight += h > 0 ? h : fallbackRowHeight;
                }
                else
                {
                    totalHeight += fallbackRowHeight;
                }
            }

            return totalHeight;
        }

        internal bool DoesHorizontalSpanIntersectViewport(
            DataGridColumn anchorColumn,
            int columnSpan,
            double anchorLeftEdge,
            double frozenLeftWidth,
            double rightFrozenStart)
        {
            double spanWidth = ComputeMergedSpanWidth(anchorColumn, columnSpan);
            double leftEdge = anchorLeftEdge + HorizontalAdjustment;
            double rightEdge = leftEdge + spanWidth;

            if (anchorColumn.IsFrozen)
            {
                return MathUtilities.GreaterThan(rightEdge, 0) &&
                       MathUtilities.LessThanOrClose(leftEdge, CellsWidth);
            }

            return MathUtilities.GreaterThan(rightEdge, 0) &&
                   MathUtilities.LessThanOrClose(leftEdge, CellsWidth) &&
                   MathUtilities.GreaterThan(rightEdge, frozenLeftWidth) &&
                   MathUtilities.LessThan(leftEdge, rightFrozenStart);
        }

        private bool TryComputeMergedSpan(
            CellMergeRuntimeState state,
            int rowIndex,
            int userColumnIndex,
            out DataGridCellSpan normalized)
        {
            normalized = default;

            if (state.Provider != null &&
                state.Provider.TryGetCellSpan(this, rowIndex, userColumnIndex, out var rawSpan) &&
                rawSpan.IsMerged &&
                TryNormalizeSpan(rawSpan, out normalized) &&
                normalized.Contains(rowIndex, userColumnIndex))
            {
                return true;
            }

            if (state.Mode != DataGridCellMergeMode.AdjacentEqualValues ||
                state.Direction == DataGridCellMergeDirection.None)
            {
                return false;
            }

            return TryComputeAdjacentEqualSpan(state, rowIndex, userColumnIndex, out normalized);
        }

        private bool TryNormalizeSpan(DataGridCellSpan rawSpan, out DataGridCellSpan normalized)
        {
            normalized = default;
            if (DataConnection == null || DataConnection.Count == 0 || Columns.Count == 0)
            {
                return false;
            }

            int startRow = Math.Max(0, rawSpan.StartRowIndex);
            int maxEndRow = Math.Min(DataConnection.Count - 1, rawSpan.EndRowIndex);
            if (startRow > maxEndRow)
            {
                return false;
            }

            // Clamp vertical span so it never crosses a group header/footer or collapsed slot.
            int clampedEndRow = startRow;
            int prevSlot = SlotFromRowIndex(startRow);
            if (prevSlot < 0 || _collapsedSlotsTable.Contains(prevSlot))
            {
                return false;
            }

            bool hasGroupsOrCollapsed = !RowGroupHeadersTable.IsEmpty || !RowGroupFootersTable.IsEmpty || !_collapsedSlotsTable.IsEmpty;
            if (!hasGroupsOrCollapsed)
            {
                clampedEndRow = maxEndRow;
            }
            else
            {
                for (int r = startRow + 1; r <= maxEndRow; r++)
                {
                    int nextSlot = SlotFromRowIndex(r);
                    if (nextSlot != prevSlot + 1 || _collapsedSlotsTable.Contains(nextSlot))
                    {
                        break;
                    }

                    prevSlot = nextSlot;
                    clampedEndRow = r;
                }
            }

            int startCol = rawSpan.StartColumnIndex;
            if (startCol < 0 || startCol >= Columns.Count)
            {
                return false;
            }

            DataGridColumn anchorColumn = Columns[startCol];
            if (!anchorColumn.IsVisible)
            {
                return false;
            }

            // Clamp horizontal span to contiguous visible columns in the same freeze zone.
            int clampedColSpan = 1;
            int requestedColSpan = Math.Min(rawSpan.ColumnSpan, Columns.Count - startCol);
            DataGridColumn currentCol = anchorColumn;
            for (int c = 1; c < requestedColSpan; c++)
            {
                DataGridColumn candidate = Columns[startCol + c];
                DataGridColumn nextVisible = ColumnsInternal.GetNextVisibleColumn(currentCol);
                if (!candidate.IsVisible ||
                    !ReferenceEquals(nextVisible, candidate) ||
                    candidate.FrozenPosition != anchorColumn.FrozenPosition)
                {
                    break;
                }

                currentCol = candidate;
                clampedColSpan++;
            }

            int clampedRowSpan = clampedEndRow - startRow + 1;
            if (clampedRowSpan <= 1 && clampedColSpan <= 1)
            {
                return false;
            }

            normalized = new DataGridCellSpan(startRow, startCol, clampedRowSpan, clampedColSpan);
            return true;
        }

        private bool TryComputeAdjacentEqualSpan(
            CellMergeRuntimeState state,
            int rowIndex,
            int userColumnIndex,
            out DataGridCellSpan span)
        {
            span = default;
            if (DataConnection == null || userColumnIndex < 0 || userColumnIndex >= Columns.Count)
            {
                return false;
            }

            DataGridColumn column = Columns[userColumnIndex];
            if (!IsColumnEligibleForAdjacentMerge(column))
            {
                return false;
            }

            object? targetValue = GetCellMergeValue(rowIndex, column);
            IEqualityComparer<object>? customComparer = state.Comparer;
            if (targetValue == null && customComparer == null)
            {
                return false;
            }

            IEqualityComparer<object> comparer = customComparer ?? EqualityComparer<object>.Default;
            int startRow = rowIndex;
            int endRow = rowIndex;
            int startCol = userColumnIndex;
            int endCol = userColumnIndex;

            bool mergeVertical = (state.Direction & DataGridCellMergeDirection.Vertical) != 0;
            bool mergeHorizontal = (state.Direction & DataGridCellMergeDirection.Horizontal) != 0;
            bool hasGroupsOrCollapsed = !RowGroupHeadersTable.IsEmpty || !RowGroupFootersTable.IsEmpty || !_collapsedSlotsTable.IsEmpty;

            if (mergeVertical)
            {
                // Scan upward
                int prevSlot = SlotFromRowIndex(startRow);
                while (startRow > 0)
                {
                    int candidateRow = startRow - 1;
                    if (hasGroupsOrCollapsed)
                    {
                        int candidateSlot = SlotFromRowIndex(candidateRow);
                        if (candidateSlot != prevSlot - 1 || _collapsedSlotsTable.Contains(candidateSlot))
                        {
                            break;
                        }
                        prevSlot = candidateSlot;
                    }

                    if (state.Provider != null &&
                        state.Provider.TryGetCellSpan(this, candidateRow, userColumnIndex, out var explicitSpan) &&
                        explicitSpan.IsMerged)
                    {
                        break;
                    }

                    object? candidateValue = GetCellMergeValue(candidateRow, column);
                    if (!ValuesEqualForMerge(targetValue, candidateValue, comparer, customComparer != null))
                    {
                        break;
                    }

                    startRow = candidateRow;
                }

                // Scan downward
                int nextPrevSlot = SlotFromRowIndex(endRow);
                int rowCount = DataConnection.Count;
                while (endRow + 1 < rowCount)
                {
                    int candidateRow = endRow + 1;
                    if (hasGroupsOrCollapsed)
                    {
                        int candidateSlot = SlotFromRowIndex(candidateRow);
                        if (candidateSlot != nextPrevSlot + 1 || _collapsedSlotsTable.Contains(candidateSlot))
                        {
                            break;
                        }
                        nextPrevSlot = candidateSlot;
                    }

                    if (state.Provider != null &&
                        state.Provider.TryGetCellSpan(this, candidateRow, userColumnIndex, out var explicitSpan) &&
                        explicitSpan.IsMerged)
                    {
                        break;
                    }

                    object? candidateValue = GetCellMergeValue(candidateRow, column);
                    if (!ValuesEqualForMerge(targetValue, candidateValue, comparer, customComparer != null))
                    {
                        break;
                    }

                    endRow = candidateRow;
                }
            }

            if (mergeHorizontal)
            {
                // Scan left in contiguous visible columns of the same freeze zone where every row in [startRow..endRow] matches.
                while (startCol > 0)
                {
                    int candidateColIndex = startCol - 1;
                    DataGridColumn candidateCol = Columns[candidateColIndex];
                    DataGridColumn currentLeftCol = Columns[startCol];
                    if (!IsColumnEligibleForAdjacentMerge(candidateCol) ||
                        candidateCol.FrozenPosition != column.FrozenPosition ||
                        !ReferenceEquals(ColumnsInternal.GetNextVisibleColumn(candidateCol), currentLeftCol) ||
                        !ColumnRangeMatchesValue(state, startRow, endRow, candidateColIndex, candidateCol, targetValue, comparer, customComparer != null))
                    {
                        break;
                    }

                    startCol = candidateColIndex;
                }

                // Scan right
                while (endCol + 1 < Columns.Count)
                {
                    int candidateColIndex = endCol + 1;
                    DataGridColumn candidateCol = Columns[candidateColIndex];
                    DataGridColumn currentRightCol = Columns[endCol];
                    if (!IsColumnEligibleForAdjacentMerge(candidateCol) ||
                        candidateCol.FrozenPosition != column.FrozenPosition ||
                        !ReferenceEquals(ColumnsInternal.GetNextVisibleColumn(currentRightCol), candidateCol) ||
                        !ColumnRangeMatchesValue(state, startRow, endRow, candidateColIndex, candidateCol, targetValue, comparer, customComparer != null))
                    {
                        break;
                    }

                    endCol = candidateColIndex;
                }
            }

            int rowSpan = endRow - startRow + 1;
            int colSpan = endCol - startCol + 1;
            if (rowSpan <= 1 && colSpan <= 1)
            {
                return false;
            }

            span = new DataGridCellSpan(startRow, startCol, rowSpan, colSpan);
            return true;
        }

        private bool ColumnRangeMatchesValue(
            CellMergeRuntimeState state,
            int startRow,
            int endRow,
            int candidateColIndex,
            DataGridColumn candidateCol,
            object? targetValue,
            IEqualityComparer<object> comparer,
            bool allowNullEquality)
        {
            for (int r = startRow; r <= endRow; r++)
            {
                if (state.Provider != null &&
                    state.Provider.TryGetCellSpan(this, r, candidateColIndex, out var explicitSpan) &&
                    explicitSpan.IsMerged)
                {
                    return false;
                }

                object? val = GetCellMergeValue(r, candidateCol);
                if (!ValuesEqualForMerge(targetValue, val, comparer, allowNullEquality))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsColumnEligibleForAdjacentMerge(DataGridColumn column)
        {
            return column != null && column.IsVisible && column.CanMergeCells != false;
        }

        private static bool ValuesEqualForMerge(
            object? left,
            object? right,
            IEqualityComparer<object> comparer,
            bool allowNullEquality)
        {
            if (left == null || right == null)
            {
                return allowNullEquality && comparer.Equals(left!, right!);
            }

            return comparer.Equals(left, right);
        }

        private object? GetCellMergeValue(int rowIndex, DataGridColumn column)
        {
            if (DataConnection == null || rowIndex < 0 || rowIndex >= DataConnection.Count)
            {
                return null;
            }

            object? item = DataConnection.GetDataItem(rowIndex);
            if (item == null || ReferenceEquals(item, Collections.DataGridCollectionView.NewItemPlaceholder))
            {
                return null;
            }

            var accessor = DataGridColumnMetadata.GetValueAccessor(column);
            if (accessor != null)
            {
                return accessor.GetValue(item);
            }

            if (column is DataGridBoundColumn boundColumn && boundColumn.Binding != null)
            {
                return column.GetCellValue(item, boundColumn.Binding);
            }

            if (column.ClipboardContentBinding != null)
            {
                return column.GetCellValue(item, column.ClipboardContentBinding);
            }

            return null;
        }

        private static void CacheSpan(CellMergeRuntimeState state, DataGridCellSpan span)
        {
            // Avoid caching huge spans cell-by-cell if someone defines a 10,000-row span.
            long cellCount = (long)span.RowSpan * span.ColumnSpan;
            if (cellCount > 512)
            {
                return;
            }

            for (int r = span.StartRowIndex; r <= span.EndRowIndex; r++)
            {
                for (int c = span.StartColumnIndex; c <= span.EndColumnIndex; c++)
                {
                    state.SpanCache[(r, c)] = span;
                }
            }
        }
    }
}
