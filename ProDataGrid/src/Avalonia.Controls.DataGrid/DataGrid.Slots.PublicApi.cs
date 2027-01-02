// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable disable

using System;
using System.Collections.Generic;
using Avalonia.Utilities;

namespace Avalonia.Controls
{
    /// <summary>
    /// Public read-only slot inspection, slot-level scrolling, group slot queries,
    /// current-cell positioning, and selection update batching APIs.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    partial class DataGrid
    {
        /// <summary>
        /// Gets the current vertical scroll offset in device-independent pixels.
        /// </summary>
        public double VerticalOffset => _verticalOffset;

        /// <summary>
        /// Gets the first currently displayed (realized/virtualized) scrolling slot index,
        /// or -1 when no scrolling slots are displayed.
        /// </summary>
        public int FirstDisplayedSlot => DisplayData.FirstScrollingSlot;

        /// <summary>
        /// Gets the last currently displayed (realized/virtualized) scrolling slot index,
        /// or -1 when no scrolling slots are displayed.
        /// </summary>
        public int LastDisplayedSlot => DisplayData.LastScrollingSlot;

        /// <summary>
        /// Gets the current actual width of the row group spacer column, or 0 when row grouping is inactive.
        /// </summary>
        public double RowGroupSpacerWidth =>
            ColumnsInternal.RowGroupSpacerColumn.IsRepresented
                ? ColumnsInternal.RowGroupSpacerColumn.ActualWidth
                : 0;

        /// <summary>
        /// Returns whether the specified slot index is currently collapsed (for example, inside a collapsed row group).
        /// Returns <see langword="false"/> for out-of-range slot indices.
        /// </summary>
        public bool IsSlotCollapsed(int slot)
        {
            return slot >= 0 && slot < SlotCount && _collapsedSlotsTable.Contains(slot);
        }

        /// <summary>
        /// Returns whether the specified slot index is currently within the displayed viewport range and not collapsed.
        /// </summary>
        public bool IsSlotDisplayed(int slot)
        {
            return slot >= 0 && slot < SlotCount && IsSlotVisible(slot);
        }

        /// <summary>
        /// Returns the first non-collapsed slot index in the grid, or -1 if no visible slots exist.
        /// </summary>
        public int GetFirstVisibleSlot()
        {
            return TryGetNextVisibleSlot(-1, out int first) ? first : -1;
        }

        /// <summary>
        /// Returns the last non-collapsed slot index in the grid, or -1 if no visible slots exist.
        /// </summary>
        public int GetLastVisibleSlot()
        {
            return TryGetPreviousVisibleSlot(SlotCount, out int last) ? last : -1;
        }

        /// <summary>
        /// Attempts to find the next non-collapsed slot index strictly greater than <paramref name="slot"/>.
        /// Pass -1 to find the first visible slot.
        /// </summary>
        public bool TryGetNextVisibleSlot(int slot, out int nextSlot)
        {
            if (SlotCount <= 0 || slot >= SlotCount - 1)
            {
                nextSlot = -1;
                return false;
            }

            int start = slot < -1 ? -1 : slot;
            int candidate = GetNextVisibleSlot(start);
            if (candidate < 0 || candidate >= SlotCount)
            {
                nextSlot = -1;
                return false;
            }

            nextSlot = candidate;
            return true;
        }

        /// <summary>
        /// Attempts to find the previous non-collapsed slot index strictly less than <paramref name="slot"/>.
        /// Pass <see cref="SlotCount"/> to find the last visible slot.
        /// </summary>
        public bool TryGetPreviousVisibleSlot(int slot, out int previousSlot)
        {
            if (SlotCount <= 0 || slot <= 0)
            {
                previousSlot = -1;
                return false;
            }

            int start = slot > SlotCount ? SlotCount : slot;
            int candidate = GetPreviousVisibleSlot(start);
            if (candidate < 0 || candidate >= SlotCount)
            {
                previousSlot = -1;
                return false;
            }

            previousSlot = candidate;
            return true;
        }

        /// <summary>
        /// Maps a zero-based data row index (in the current filtered/sorted/hierarchical view)
        /// to its slot index, or returns -1 if the row index is out of range.
        /// </summary>
        public int GetSlotFromRowIndex(int rowIndex)
        {
            if (DataConnection == null || rowIndex < 0 || rowIndex >= DataConnection.Count)
            {
                return -1;
            }

            int slot = SlotFromRowIndex(rowIndex);
            return slot >= 0 && slot < SlotCount ? slot : -1;
        }

        /// <summary>
        /// Maps a slot index to its zero-based data row index, or returns -1 if the slot is
        /// out of range or represents a row group header or footer.
        /// </summary>
        public int GetRowIndexFromSlot(int slot)
        {
            if (DataConnection == null || slot < 0 || slot >= SlotCount || IsGroupSlot(slot))
            {
                return -1;
            }

            int rowIndex = RowIndexFromSlot(slot);
            return rowIndex >= 0 && rowIndex < DataConnection.Count ? rowIndex : -1;
        }

        /// <summary>
        /// Returns whether the specified slot index represents a row group header or footer.
        /// </summary>
        public bool IsRowGroupSlot(int slot)
        {
            return slot >= 0 && slot < SlotCount && IsGroupSlot(slot);
        }

        /// <summary>
        /// Returns whether the specified slot index represents a row group header.
        /// </summary>
        public bool IsRowGroupHeaderSlot(int slot)
        {
            return slot >= 0 && slot < SlotCount && IsGroupHeaderSlot(slot);
        }

        /// <summary>
        /// Returns whether the specified slot index represents a row group footer.
        /// </summary>
        public bool IsRowGroupFooterSlot(int slot)
        {
            return slot >= 0 && slot < SlotCount && IsGroupFooterSlot(slot);
        }

        /// <summary>
        /// Gets the data item at the specified slot index, or <see langword="null"/> if the slot
        /// is out of range or represents a row group header or footer.
        /// </summary>
        public object GetItemForSlot(int slot)
        {
            int rowIndex = GetRowIndexFromSlot(slot);
            return rowIndex >= 0 ? DataConnection.GetDataItem(rowIndex) : null;
        }

        /// <summary>
        /// Attempts to retrieve an immutable snapshot of the row group metadata for a group header or footer slot.
        /// </summary>
        public bool TryGetGroupInfoForSlot(int slot, out DataGridRowGroupSlotInfo groupInfo)
        {
            if (slot < 0 || slot >= SlotCount)
            {
                groupInfo = DataGridRowGroupSlotInfo.Unset;
                return false;
            }

            var headerInfo = RowGroupHeadersTable.GetValueAt(slot);
            if (headerInfo != null)
            {
                groupInfo = DataGridRowGroupSlotInfo.FromInternal(headerInfo, isFooter: false);
                return true;
            }

            var footerInfo = RowGroupFootersTable.GetValueAt(slot);
            if (footerInfo != null)
            {
                groupInfo = DataGridRowGroupSlotInfo.FromInternal(footerInfo, isFooter: true);
                return true;
            }

            groupInfo = DataGridRowGroupSlotInfo.Unset;
            return false;
        }

        /// <summary>
        /// Attempts to retrieve an immutable snapshot of the innermost enclosing row group for any slot
        /// (including data rows and nested groups), useful for sticky group headers.
        /// </summary>
        public bool TryGetEnclosingGroupInfo(int slot, out DataGridRowGroupSlotInfo groupInfo)
        {
            if (slot < 0 || slot >= SlotCount || RowGroupHeadersTable.IsEmpty)
            {
                groupInfo = DataGridRowGroupSlotInfo.Unset;
                return false;
            }

            var directHeader = RowGroupHeadersTable.GetValueAt(slot);
            if (directHeader != null)
            {
                groupInfo = DataGridRowGroupSlotInfo.FromInternal(directHeader, isFooter: false);
                return true;
            }

            var directFooter = RowGroupFootersTable.GetValueAt(slot);
            if (directFooter != null)
            {
                groupInfo = DataGridRowGroupSlotInfo.FromInternal(directFooter, isFooter: true);
                return true;
            }

            int headerSlot = RowGroupHeadersTable.GetPreviousIndex(slot);
            while (headerSlot >= 0)
            {
                var candidate = RowGroupHeadersTable.GetValueAt(headerSlot);
                if (candidate != null && slot <= candidate.LastSubItemSlot)
                {
                    groupInfo = DataGridRowGroupSlotInfo.FromInternal(candidate, isFooter: false);
                    return true;
                }

                headerSlot = RowGroupHeadersTable.GetPreviousIndex(headerSlot);
            }

            groupInfo = DataGridRowGroupSlotInfo.Unset;
            return false;
        }

        /// <summary>
        /// Returns an immutable snapshot of all row group header slots currently in the grid, ordered by slot index.
        /// </summary>
        public IReadOnlyList<DataGridRowGroupSlotInfo> GetRowGroupSlotInfos()
        {
            int count = RowGroupHeadersTable.IndexCount;
            if (count == 0)
            {
                return Array.Empty<DataGridRowGroupSlotInfo>();
            }

            var list = new List<DataGridRowGroupSlotInfo>(count);
            foreach (int slot in RowGroupHeadersTable.GetIndexes())
            {
                var info = RowGroupHeadersTable.GetValueAt(slot);
                if (info != null)
                {
                    list.Add(DataGridRowGroupSlotInfo.FromInternal(info, isFooter: false));
                }
            }

            return list;
        }

        /// <summary>
        /// Attempts to retrieve the currently realized visual container (<see cref="DataGridRow"/>,
        /// <see cref="DataGridRowGroupHeader"/>, or <see cref="DataGridRowGroupFooter"/>) for the specified slot.
        /// Returns <see langword="false"/> if the slot is not currently realized or when using a lightweight virtual cell surface.
        /// </summary>
        public bool TryGetRealizedElementForSlot(int slot, out Control element)
        {
            if (slot < 0 ||
                slot >= SlotCount ||
                !IsSlotVisible(slot) ||
                DisplayData.HasVirtualScrollingElements)
            {
                element = null;
                return false;
            }

            element = DisplayData.GetDisplayedElement(slot);
            return element != null;
        }

        /// <summary>
        /// Scrolls the grid so that <paramref name="slot"/> is positioned at the top of the viewport,
        /// optionally scrolled into the slot by <paramref name="offsetWithinSlot"/> pixels.
        /// </summary>
        /// <param name="slot">The zero-based target slot index.</param>
        /// <param name="offsetWithinSlot">Optional non-negative vertical pixel offset within the target slot.</param>
        /// <param name="expandCollapsedGroups">
        /// When <see langword="true"/>, expands collapsed parent groups so the slot becomes visible;
        /// when <see langword="false"/>, returns <see langword="false"/> if the slot is collapsed.
        /// </param>
        /// <returns><see langword="true"/> if the scroll succeeded; otherwise, <see langword="false"/>.</returns>
        public bool ScrollToSlot(int slot, double offsetWithinSlot = 0, bool expandCollapsedGroups = false)
        {
            if (SlotCount <= 0 ||
                slot < 0 ||
                slot >= SlotCount ||
                !double.IsFinite(offsetWithinSlot) ||
                ColumnsItemsInternal.Count == 0 ||
                MathUtilities.LessThanOrClose(CellsEstimatedHeight, 0))
            {
                return false;
            }

            if (_collapsedSlotsTable.Contains(slot))
            {
                if (!expandCollapsedGroups || !TryExpandCollapsedSlotForScroll(slot))
                {
                    return false;
                }
            }

            double clampedWithinSlot = Math.Max(0, offsetWithinSlot);

            if (DisplayData.FirstScrollingSlot != -1)
            {
                if (!CanRetainDisplayedRowsForScrollTarget(slot))
                {
                    ResetDisplayedRows();
                }
                else if (DisplayData.FirstScrollingSlot < slot)
                {
                    TrimDisplayedRowsBefore(slot);
                }
            }

            NegVerticalOffset = clampedWithinSlot;
            UpdateDisplayedRows(slot, CellsEstimatedHeight);

            if (DisplayData.FirstScrollingSlot < 0)
            {
                return false;
            }

            double firstHeight = GetExactSlotElementHeight(DisplayData.FirstScrollingSlot);
            if (firstHeight > 0 && MathUtilities.GreaterThanOrClose(NegVerticalOffset, firstHeight))
            {
                NegVerticalOffset = Math.Max(0, firstHeight - MathUtilities.DoubleEpsilon);
            }

            double targetOffset;
            if (DisplayData.FirstScrollingSlot == 0)
            {
                targetOffset = NegVerticalOffset;
            }
            else
            {
                var estimator = EffectiveRowHeightEstimator;
                double baseOffset = estimator != null
                    ? EstimateOffsetToVisibleSlot(DisplayData.FirstScrollingSlot, estimator)
                    : DisplayData.FirstScrollingSlot * RowHeightEstimate;
                targetOffset = Math.Max(0, baseOffset + NegVerticalOffset);
            }

            SetVerticalOffset(targetOffset);
            SyncLogicalScrollableOffset();
            InvalidateMeasure();
            InvalidateRowsMeasure(false);
            return true;
        }

        /// <summary>
        /// Scrolls the grid vertically by a relative pixel distance without re-anchoring to a whole row.
        /// Positive values scroll down; negative values scroll up.
        /// </summary>
        public bool ScrollByVerticalOffset(double deltaY)
        {
            if (SlotCount <= 0 ||
                !double.IsFinite(deltaY) ||
                ColumnsItemsInternal.Count == 0 ||
                MathUtilities.LessThanOrClose(CellsEstimatedHeight, 0))
            {
                return false;
            }

            if (MathUtilities.IsZero(deltaY))
            {
                return true;
            }

            ScrollSlotsByHeight(deltaY);
            SyncLogicalScrollableOffset();
            return true;
        }

        /// <summary>
        /// Ensures the specified slot index is scrolled into view, expanding any collapsed parent groups if necessary.
        /// </summary>
        /// <param name="slot">The zero-based target slot index.</param>
        /// <returns><see langword="true"/> if the slot was scrolled into view; otherwise, <see langword="false"/>.</returns>
        public bool ScrollSlotIntoView(int slot)
        {
            return TryScrollSlotIntoView(slot, expandCollapsedGroups: true);
        }

        /// <summary>
        /// Attempts to scroll the specified slot index into view.
        /// </summary>
        /// <param name="slot">The zero-based target slot index.</param>
        /// <param name="expandCollapsedGroups">
        /// When <see langword="true"/>, expands collapsed parent groups if necessary;
        /// when <see langword="false"/>, returns <see langword="false"/> if the slot is collapsed.
        /// </param>
        /// <returns><see langword="true"/> if the slot was scrolled into view; otherwise, <see langword="false"/>.</returns>
        public bool TryScrollSlotIntoView(int slot, bool expandCollapsedGroups = true)
        {
            if (SlotCount <= 0 || slot < 0 || slot >= SlotCount)
            {
                return false;
            }

            if (_collapsedSlotsTable.Contains(slot))
            {
                if (!expandCollapsedGroups || !TryExpandCollapsedSlotForScroll(slot))
                {
                    return false;
                }
            }

            return ScrollSlotIntoView(slot, scrolledHorizontally: false);
        }

        /// <summary>
        /// Moves the current cell to the specified data row and user column index,
        /// optionally updating the selection and scrolling the target cell into view.
        /// Pass (-1, -1) to clear the current cell.
        /// </summary>
        /// <param name="rowIndex">The zero-based data row index, or -1 (with <paramref name="columnIndex"/> == -1) to clear.</param>
        /// <param name="columnIndex">The zero-based index into <see cref="Columns"/>, or -1 (with <paramref name="rowIndex"/> == -1) to clear.</param>
        /// <param name="updateSelection">Whether the selection should also be updated to the target cell/row.</param>
        /// <param name="scrollIntoView">Whether the target cell should be scrolled into view.</param>
        /// <returns><see langword="true"/> if the current cell was updated; otherwise, <see langword="false"/>.</returns>
        public bool SetCurrentCell(int rowIndex, int columnIndex, bool updateSelection = false, bool scrollIntoView = false)
        {
            if (rowIndex == -1 && columnIndex == -1)
            {
                return ClearCurrentCellPublic(updateSelection);
            }

            if (rowIndex < 0 ||
                DataConnection == null ||
                rowIndex >= DataConnection.Count ||
                columnIndex < 0 ||
                columnIndex >= Columns.Count)
            {
                return false;
            }

            return SetCurrentCell(rowIndex, Columns[columnIndex], updateSelection, scrollIntoView);
        }

        /// <summary>
        /// Moves the current cell to the specified data row and column,
        /// optionally updating the selection and scrolling the target cell into view.
        /// </summary>
        public bool SetCurrentCell(int rowIndex, DataGridColumn column, bool updateSelection = false, bool scrollIntoView = false)
        {
            if (column == null ||
                column.OwningGrid != this ||
                !column.IsVisible ||
                (ColumnsInternal.RowGroupSpacerColumn.IsRepresented && ReferenceEquals(column, ColumnsInternal.RowGroupSpacerColumn)))
            {
                return false;
            }

            int slot = GetSlotFromRowIndex(rowIndex);
            if (slot < 0)
            {
                return false;
            }

            return SetCurrentSlotInternal(slot, column.Index, updateSelection, scrollIntoView);
        }

        /// <summary>
        /// Moves currency to the specified slot (including row group header slots) and optional user column index,
        /// without requiring a data row index. Pass (-1, -1) to clear the current cell.
        /// </summary>
        /// <param name="slot">The target slot index, or -1 to clear.</param>
        /// <param name="columnIndex">
        /// Optional zero-based index into <see cref="Columns"/>. When -1, preserves the current column
        /// or falls back to the first visible non-filler column.
        /// </param>
        /// <param name="updateSelection">Whether the selection should also be updated.</param>
        /// <param name="scrollIntoView">Whether the target slot should be scrolled into view.</param>
        public bool SetCurrentSlot(int slot, int columnIndex = -1, bool updateSelection = false, bool scrollIntoView = false)
        {
            if (slot == -1 && columnIndex == -1)
            {
                return ClearCurrentCellPublic(updateSelection);
            }

            if (slot < 0 || slot >= SlotCount || _collapsedSlotsTable.Contains(slot))
            {
                return false;
            }

            int internalColumnIndex;
            if (columnIndex == -1)
            {
                internalColumnIndex = ResolveDefaultCurrentColumnIndex();
            }
            else
            {
                if (columnIndex < 0 || columnIndex >= Columns.Count)
                {
                    return false;
                }

                var column = Columns[columnIndex];
                if (column == null || !column.IsVisible)
                {
                    return false;
                }

                internalColumnIndex = column.Index;
            }

            if (internalColumnIndex < 0)
            {
                return false;
            }

            return SetCurrentSlotInternal(slot, internalColumnIndex, updateSelection, scrollIntoView);
        }

        /// <summary>
        /// Begins a deferred selection update scope. While active, <see cref="SelectionChanged"/>
        /// notifications are coalesced and raised once when the outermost scope is disposed.
        /// Scopes may be nested and disposing a scope multiple times is safe.
        /// </summary>
        public IDisposable BeginSelectionUpdate()
        {
            _noSelectionChangeCount++;
            return new PublicSelectionUpdateScope(this);
        }

        private bool ClearCurrentCellPublic(bool updateSelection)
        {
            using var origin = BeginSelectionChangeScope(DataGridSelectionChangeSource.Programmatic);

            if (!updateSelection)
            {
                return TrySetCurrentCell(DataGridCellInfo.Unset, updateSelection: false);
            }

            _noSelectionChangeCount++;
            _noCurrentCellChangeCount++;
            try
            {
                if (!TryPreviewCurrentCell(DataGridCellInfo.Unset))
                {
                    return false;
                }

                using var commit = BeginSelectionCommit();
                if (!ResetCurrentCellCore())
                {
                    return false;
                }

                ClearRowSelection(resetAnchorSlot: true);
                return true;
            }
            finally
            {
                NoCurrentCellChangeCount--;
                NoSelectionChangeCount--;
            }
        }

        private bool SetCurrentSlotInternal(int slot, int internalColumnIndex, bool updateSelection, bool scrollIntoView)
        {
            if (slot < 0 ||
                slot >= SlotCount ||
                _collapsedSlotsTable.Contains(slot) ||
                IsColumnOutOfBounds(internalColumnIndex))
            {
                return false;
            }

            var column = ColumnsItemsInternal[internalColumnIndex];
            if (column == null ||
                !column.IsVisible ||
                (ColumnsInternal.RowGroupSpacerColumn.IsRepresented && ReferenceEquals(column, ColumnsInternal.RowGroupSpacerColumn)))
            {
                return false;
            }

            using var origin = BeginSelectionChangeScope(DataGridSelectionChangeSource.Programmatic);
            var action = updateSelection ? DataGridSelectionAction.SelectCurrent : DataGridSelectionAction.None;
            return UpdateSelectionAndCurrency(internalColumnIndex, slot, action, scrollIntoView);
        }

        private int ResolveDefaultCurrentColumnIndex()
        {
            if (CurrentColumnIndex >= 0 &&
                !IsColumnOutOfBounds(CurrentColumnIndex) &&
                ColumnsItemsInternal[CurrentColumnIndex].IsVisible &&
                !(ColumnsInternal.RowGroupSpacerColumn.IsRepresented &&
                  CurrentColumnIndex == ColumnsInternal.RowGroupSpacerColumn.Index))
            {
                return CurrentColumnIndex;
            }

            int firstDisplayed = FirstDisplayedNonFillerColumnIndex;
            if (firstDisplayed >= 0)
            {
                return firstDisplayed;
            }

            var firstVisible = ColumnsInternal.FirstVisibleNonFillerColumn;
            return firstVisible != null ? firstVisible.Index : -1;
        }

        private sealed class PublicSelectionUpdateScope : IDisposable
        {
            private DataGrid _owner;

            public PublicSelectionUpdateScope(DataGrid owner)
            {
                _owner = owner;
            }

            public void Dispose()
            {
                var owner = _owner;
                if (owner != null)
                {
                    _owner = null;
                    owner.NoSelectionChangeCount--;
                }
            }
        }
    }
}
