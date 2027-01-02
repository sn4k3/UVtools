// (c) Copyright Microsoft Corporation.
// This source is subject to the Microsoft Public License (Ms-PL).
// Please see http://go.microsoft.com/fwlink/?LinkID=131993 for details.
// All other rights reserved.

#nullable disable

using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Utilities;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using Avalonia;

namespace Avalonia.Controls.Primitives
{
    /// <summary>
    /// Used within the template of a <see cref="T:Avalonia.Controls.DataGrid" />
    /// to specify the location in the control's visual tree where the cells are to be added. 
    /// </summary>
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
    sealed class DataGridCellsPresenter : Panel, IChildIndexProvider
    {
        private double _fillerLeftEdge;
        private EventHandler<ChildIndexChangedEventArgs> _childIndexChanged;
        private DataGridRow _owningRow;

        // The desired height needs to be cached due to column virtualization; otherwise, the cells
        // would grow and shrink as the DataGrid scrolls horizontally
        private double DesiredHeight
        {
            get;
            set;
        }

        private DataGrid OwningGrid
        {
            get
            {
                return OwningRow?.OwningGrid;
            }
        }

        public static readonly DirectProperty<DataGridCellsPresenter, DataGridRow> OwningRowProperty =
            AvaloniaProperty.RegisterDirect<DataGridCellsPresenter, DataGridRow>(
                nameof(OwningRow),
                o => o.OwningRow,
                (o, v) => o.OwningRow = v);

        /// <summary>
        /// Gets the row that owns this cells presenter.
        /// </summary>
        public DataGridRow OwningRow
        {
            get => _owningRow;
            internal set => SetAndRaise(OwningRowProperty, ref _owningRow, value);
        }

        event EventHandler<ChildIndexChangedEventArgs> IChildIndexProvider.ChildIndexChanged
        {
            add => _childIndexChanged += value;
            remove => _childIndexChanged -= value;
        }

        int IChildIndexProvider.GetChildIndex(ILogical child)
        {
            return child is DataGridCell cell
                ? cell.OwningColumn?.DisplayIndex ?? -1
                : throw new InvalidOperationException("Invalid cell type");
        }

        bool IChildIndexProvider.TryGetTotalCount(out int count)
        {
            count = Children.Count;
            if (OwningRow?.ExistingFillerCell is { } fillerCell && Children.Contains(fillerCell))
            {
                count--;
            }
            return true;
        }

        /// <summary>
        /// Arranges the content of the <see cref="T:Avalonia.Controls.Primitives.DataGridCellsPresenter" />.
        /// </summary>
        /// <returns>
        /// The actual size used by the <see cref="T:Avalonia.Controls.Primitives.DataGridCellsPresenter" />.
        /// </returns>
        /// <param name="finalSize">
        /// The final area within the parent that this element should use to arrange itself and its children.
        /// </param>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (OwningGrid == null)
            {
                return base.ArrangeOverride(finalSize);
            }

            using var arrangeScope = DataGridDiagnostics.BeginCellsArrange();

            if (OwningGrid.AutoSizingColumns)
            {
                // When we initially load an auto-column, we have to wait for all the rows to be measured
                // before we know its final desired size.  We need to trigger a new round of measures now
                // that the final sizes have been calculated.
                OwningGrid.AutoSizingColumns = false;
                return base.ArrangeOverride(finalSize);
            }

            double frozenLeftEdge = 0;
            double frozenLeftWidth = OwningGrid.GetVisibleFrozenColumnsWidthLeft();
            double frozenRightWidth = OwningGrid.GetVisibleFrozenColumnsWidthRight();
            double rightFrozenStart = frozenRightWidth > 0 ? Math.Max(0, OwningGrid.CellsWidth - frozenRightWidth) : double.PositiveInfinity;
            double rightFrozenEdge = frozenRightWidth > 0 ? rightFrozenStart : 0;
            double horizontalOffset = OwningGrid.HorizontalOffset;
            double scrollingLeftEdge = -horizontalOffset;
            // DataGridRowsPresenter already translates rows by -HorizontalOffset (except in flat visual
            // layout). Frozen presenters cancel that with a +HorizontalOffset RenderTransform; unfrozen
            // presenters do not, so arrange their cells in row coordinates to avoid doubling the offset.
            double arrangeOffset = horizontalOffset != 0 &&
                                   !OwningGrid.UsesFlatVisualLayout &&
                                   (OwningRow.RootElement == null || !DataGridFrozenGrid.GetIsFrozen(this))
                ? horizontalOffset
                : 0D;
            double lastScrollingRightEdge = frozenLeftWidth;
            bool cellMergingActive = OwningGrid.IsCellMergingActive;
            int rowIndex = cellMergingActive ? OwningRow.Index : -1;
            int firstDisplayedRowIndex = cellMergingActive ? OwningGrid.GetFirstDisplayedDataRowIndex() : -1;

            double cellLeftEdge;
            foreach (DataGridColumn column in OwningGrid.ColumnsInternal.GetVisibleColumns())
            {
                DataGridCell cell = OwningRow.Cells[column.Index];
                Debug.Assert(cell.OwningColumn == column);
                Debug.Assert(column.IsVisible);

                if (column.IsFrozenLeft)
                {
                    cellLeftEdge = frozenLeftEdge;
                    // This can happen before or after clipping because frozen cells aren't clipped
                    frozenLeftEdge += column.ActualWidth;
                }
                else if (column.IsFrozenRight)
                {
                    cellLeftEdge = rightFrozenEdge;
                    rightFrozenEdge += column.ActualWidth;
                }
                else
                {
                    cellLeftEdge = scrollingLeftEdge;
                }

                if (cellMergingActive &&
                    rowIndex >= 0 &&
                    OwningGrid.TryGetInternalColumnMergedSpan(rowIndex, column.Index, out var span, out int anchorInternalCol))
                {
                    int visualHostRowIndex = firstDisplayedRowIndex >= 0
                        ? Math.Min(span.EndRowIndex, Math.Max(span.StartRowIndex, firstDisplayedRowIndex))
                        : span.StartRowIndex;

                    if (column.Index == anchorInternalCol && rowIndex == visualHostRowIndex)
                    {
                        bool isTopClippedHost = rowIndex > span.StartRowIndex;
                        object anchorDataContext = isTopClippedHost
                            ? OwningGrid.DataConnection?.GetDataItem(span.StartRowIndex)
                            : null;
                        cell.SetMergedHostState(
                            span.RowSpan,
                            span.ColumnSpan,
                            span.StartRowIndex,
                            span.StartColumnIndex,
                            anchorDataContext,
                            applyAnchorDataContextOverride: isTopClippedHost);

                        double spanWidth = span.ColumnSpan > 1
                            ? OwningGrid.ComputeMergedSpanWidth(column, span.ColumnSpan)
                            : column.LayoutRoundedWidth;
                        double spanHeight = span.EndRowIndex > rowIndex
                            ? OwningGrid.ComputeMergedSpanHeight(rowIndex, span.EndRowIndex, finalSize.Height)
                            : finalSize.Height;

                        bool displayHost = OwningGrid.DoesHorizontalSpanIntersectViewport(
                            column,
                            span.ColumnSpan,
                            cellLeftEdge,
                            frozenLeftWidth,
                            rightFrozenStart);
                        if (displayHost)
                        {
                            if (!cell.IsVisible)
                            {
                                cell.IsVisible = true;
                            }

                            if (spanWidth != column.LayoutRoundedWidth || spanHeight != finalSize.Height || !cell.IsMeasureValid)
                            {
                                cell.Measure(new Size(spanWidth, spanHeight));
                            }

                            cell.Arrange(new Rect(cellLeftEdge + arrangeOffset, 0, spanWidth, spanHeight));
                            EnsureCellClip(cell, spanWidth, spanHeight, frozenLeftWidth, rightFrozenStart, cellLeftEdge);
                        }
                        else
                        {
                            EnsureCellDisplay(cell, displayColumn: false);
                        }
                    }
                    else
                    {
                        cell.SetMergedCoveredState(span.StartRowIndex, span.StartColumnIndex);
                    }
                }
                else
                {
                    if (cellMergingActive)
                    {
                        cell.ClearMergedState();
                    }

                    if (cell.IsVisible)
                    {
                        cell.Arrange(new Rect(cellLeftEdge + arrangeOffset, 0, column.LayoutRoundedWidth, finalSize.Height));
                        EnsureCellClip(cell, column.ActualWidth, finalSize.Height, frozenLeftWidth, rightFrozenStart, cellLeftEdge);
                    }
                }
                if (!column.IsFrozen)
                {
                    lastScrollingRightEdge = Math.Max(lastScrollingRightEdge, cellLeftEdge + column.ActualWidth);
                }
                scrollingLeftEdge += column.ActualWidth;
                column.IsInitialDesiredWidthDetermined = true;
            }

            _fillerLeftEdge = lastScrollingRightEdge + arrangeOffset;

            if (!OwningGrid.UseLightweightFiller && OwningGrid.ColumnsInternal.FillerColumn.IsActive)
            {
                OwningRow.FillerCell.Arrange(new Rect(_fillerLeftEdge, 0, OwningGrid.ColumnsInternal.FillerColumn.FillerWidth, finalSize.Height));
            }

            return finalSize;
        }

        private static void EnsureCellClip(DataGridCell cell, double width, double height, double frozenLeftWidth, double rightFrozenStart, double cellLeftEdge)
        {
            // Clip the cell only if it's scrolled under frozen columns. Unfortunately, we need to clip in this case
            // because cells could be transparent.
            if (cell.OwningColumn.IsFrozen)
            {
                cell.Clip = null;
                return;
            }

            double leftClip = Math.Max(0, frozenLeftWidth - cellLeftEdge);
            double rightClip = rightFrozenStart < double.PositiveInfinity
                ? Math.Max(0, (cellLeftEdge + width) - rightFrozenStart)
                : 0;

            if (leftClip > 0 || rightClip > 0)
            {
                var rg = new RectangleGeometry();
                double clipWidth = Math.Max(0, width - leftClip - rightClip);
                rg.Rect = new Rect(leftClip, 0, clipWidth, height);
                cell.Clip = rg;
            }
            else
            {
                cell.Clip = null;
            }
        }

        protected override void ChildrenChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            base.ChildrenChanged(sender, e);

            InvalidateChildIndex();
        }

        private static void EnsureCellDisplay(DataGridCell cell, bool displayColumn)
        {
            if (cell.IsCurrent)
            {
                if (displayColumn)
                {
                    cell.IsVisible = true;
                    cell.Clip = null;
                }
                else
                {
                    // Clip
                    RectangleGeometry rg = new RectangleGeometry();
                    rg.Rect = default;
                    cell.Clip = rg;
                }
            }
            else
            {
                cell.IsVisible = displayColumn;
            }
        }

        internal void EnsureFillerVisibility()
        {
            DataGridFillerColumn fillerColumn = OwningGrid.ColumnsInternal.FillerColumn;
            bool newVisibility = fillerColumn.IsActive;
            if (OwningGrid.UseLightweightFiller)
            {
                if (OwningRow.ExistingFillerCell is { } existingFiller)
                {
                    existingFiller.IsVisible = false;
                }
                newVisibility = false;
            }
            DataGridCell fillerCell = OwningRow.ExistingFillerCell;
            if (fillerCell == null && newVisibility)
            {
                fillerCell = OwningRow.FillerCell;
            }

            if (fillerCell != null && fillerCell.IsVisible != newVisibility)
            {
                fillerCell.IsVisible = newVisibility;
                if (newVisibility)
                {
                    fillerCell.Arrange(new Rect(_fillerLeftEdge, 0, fillerColumn.FillerWidth, Bounds.Height));
                }
            }

            // This must be done after the Filler visibility is determined.  This also must be done
            // regardless of whether or not the filler visibility actually changed values because
            // we could scroll in a cell that didn't have EnsureGridLine called yet
            DataGridColumn lastVisibleColumn = OwningGrid.ColumnsInternal.LastVisibleColumn;
            if (lastVisibleColumn != null)
            {
                DataGridCell cell = OwningRow.Cells[lastVisibleColumn.Index];
                cell.EnsureGridLine(lastVisibleColumn);
            }
        }

        /// <summary>
        /// Measures the children of a <see cref="T:Avalonia.Controls.Primitives.DataGridCellsPresenter" /> to 
        /// prepare for arranging them during the <see cref="M:System.Windows.FrameworkElement.ArrangeOverride(System.Windows.Size)" /> pass.
        /// </summary>
        /// <param name="availableSize">
        /// The available size that this element can give to child elements. Indicates an upper limit that child elements should not exceed.
        /// </param>
        /// <returns>
        /// The size that the <see cref="T:Avalonia.Controls.Primitives.DataGridCellsPresenter" /> determines it needs during layout, based on its calculations of child object allocated sizes.
        /// </returns>
        protected override Size MeasureOverride(Size availableSize)
        {
            if (OwningGrid == null)
            {
                return base.MeasureOverride(availableSize);
            }

            using var measureScope = DataGridDiagnostics.BeginCellsMeasure();

            bool autoSizeHeight;
            double measureHeight;
            if (double.IsNaN(OwningGrid.RowHeight))
            {
                // No explicit height values were set so we can autosize
                autoSizeHeight = true;
                // We need to invalidate desired height in order to grow or shrink as needed
                InvalidateDesiredHeight();
                measureHeight = double.PositiveInfinity;
            }
            else
            {
                DesiredHeight = OwningGrid.RowHeight;
                measureHeight = DesiredHeight;
                autoSizeHeight = false;
            }

            double frozenLeftEdge = 0;
            double frozenLeftWidth = OwningGrid.GetVisibleFrozenColumnsWidthLeft();
            double frozenRightWidth = OwningGrid.GetVisibleFrozenColumnsWidthRight();
            double rightFrozenStart = frozenRightWidth > 0 ? Math.Max(0, OwningGrid.CellsWidth - frozenRightWidth) : double.PositiveInfinity;
            double rightFrozenEdge = frozenRightWidth > 0 ? rightFrozenStart : 0;
            double totalDisplayWidth = 0;
            double scrollingLeftEdge = -OwningGrid.HorizontalOffset;
            OwningGrid.ColumnsInternal.EnsureVisibleEdgedColumnsWidth();
            DataGridColumn lastVisibleColumn = OwningGrid.ColumnsInternal.LastVisibleColumn;
            bool cellMergingActive = OwningGrid.IsCellMergingActive;
            int rowIndex = cellMergingActive ? OwningRow.Index : -1;
            int firstDisplayedRowIndex = cellMergingActive ? OwningGrid.GetFirstDisplayedDataRowIndex() : -1;
            foreach (DataGridColumn column in OwningGrid.ColumnsInternal.GetVisibleColumns())
            {
                DataGridCell cell = OwningRow.Cells[column.Index];
                bool isCoveredByMerge = false;
                bool isMergedHost = false;
                double mergedMeasureWidth = double.NaN;
                DataGridCellSpan mergedSpan = default;

                if (cellMergingActive &&
                    rowIndex >= 0 &&
                    OwningGrid.TryGetInternalColumnMergedSpan(rowIndex, column.Index, out mergedSpan, out int anchorInternalCol))
                {
                    int visualHostRowIndex = firstDisplayedRowIndex >= 0
                        ? Math.Min(mergedSpan.EndRowIndex, Math.Max(mergedSpan.StartRowIndex, firstDisplayedRowIndex))
                        : mergedSpan.StartRowIndex;

                    if (column.Index == anchorInternalCol && rowIndex == visualHostRowIndex)
                    {
                        isMergedHost = true;
                        bool isTopClippedHost = rowIndex > mergedSpan.StartRowIndex;
                        object anchorDataContext = isTopClippedHost
                            ? OwningGrid.DataConnection?.GetDataItem(mergedSpan.StartRowIndex)
                            : null;
                        cell.SetMergedHostState(
                            mergedSpan.RowSpan,
                            mergedSpan.ColumnSpan,
                            mergedSpan.StartRowIndex,
                            mergedSpan.StartColumnIndex,
                            anchorDataContext,
                            applyAnchorDataContextOverride: isTopClippedHost);
                    }
                    else
                    {
                        isCoveredByMerge = true;
                        cell.SetMergedCoveredState(mergedSpan.StartRowIndex, mergedSpan.StartColumnIndex);
                    }
                }
                else if (cellMergingActive)
                {
                    cell.ClearMergedState();
                }

                // Measure the entire first row to make the horizontal scrollbar more accurate
                bool shouldDisplayCell;
                if (isCoveredByMerge)
                {
                    shouldDisplayCell = false;
                }
                else if (isMergedHost && mergedSpan.ColumnSpan > 1)
                {
                    double hostLeftEdge = column.IsFrozenLeft
                        ? frozenLeftEdge
                        : (column.IsFrozenRight ? rightFrozenEdge : scrollingLeftEdge);
                    shouldDisplayCell = OwningGrid.DoesHorizontalSpanIntersectViewport(
                        column,
                        mergedSpan.ColumnSpan,
                        hostLeftEdge,
                        frozenLeftWidth,
                        rightFrozenStart) || OwningRow.Index == 0;
                    EnsureCellDisplay(cell, shouldDisplayCell);
                    if (shouldDisplayCell)
                    {
                        mergedMeasureWidth = OwningGrid.ComputeMergedSpanWidth(column, mergedSpan.ColumnSpan);
                    }
                }
                else
                {
                    shouldDisplayCell = ShouldDisplayCell(column, frozenLeftEdge, scrollingLeftEdge, rightFrozenEdge, rightFrozenStart) || OwningRow.Index == 0;
                    EnsureCellDisplay(cell, shouldDisplayCell);
                }
                if (shouldDisplayCell)
                {
                    DataGridLength columnWidth = column.Width;
                    bool autoGrowWidth = !isMergedHost && (columnWidth.IsSizeToCells || columnWidth.IsAuto);
                    if (column != lastVisibleColumn)
                    {
                        cell.EnsureGridLine(lastVisibleColumn);
                    }

                    // If we're not using star sizing or the current column can't be resized,
                    // then just set the display width according to the column's desired width
                    if (!OwningGrid.UsesStarSizing || (!column.ActualCanUserResize && !column.Width.IsStar))
                    {
                        // In the edge-case where we're given infinite width and we have star columns, the 
                        // star columns grow to their predefined limit of 10,000 (or their MaxWidth)
                        double newDisplayWidth = column.Width.IsStar ?
                            Math.Min(column.ActualMaxWidth, DataGrid.DATAGRID_maximumStarColumnWidth) :
                            Math.Max(column.ActualMinWidth, Math.Min(column.ActualMaxWidth, column.Width.DesiredValue));
                        column.SetWidthDisplayValue(newDisplayWidth);
                    }

                    // If we're auto-growing the column based on the cell content, we want to measure it at its maximum value
                    if (autoGrowWidth)
                    {
                        cell.Measure(new Size(column.ActualMaxWidth, measureHeight));
                        OwningGrid.AutoSizeColumn(column, cell.DesiredSize.Width);
                        column.ComputeLayoutRoundedWidth(totalDisplayWidth);
                    }
                    else if (!OwningGrid.UsesStarSizing || OwningGrid.AutoSizingColumns)
                    {
                        // Until auto widths settle, visible fixed/star cells still need a provisional
                        // measure. Otherwise rows with only offscreen auto cells report zero height,
                        // causing viewport realization to walk the entire source before the first arrange.
                        column.ComputeLayoutRoundedWidth(scrollingLeftEdge);
                        double effectiveMeasureWidth = !double.IsNaN(mergedMeasureWidth) ? mergedMeasureWidth : column.LayoutRoundedWidth;
                        cell.Measure(new Size(effectiveMeasureWidth, measureHeight));
                    }

                    // We need to track the largest height in order to auto-size
                    if (autoSizeHeight && (!isMergedHost || mergedSpan.RowSpan <= 1))
                    {
                        DesiredHeight = Math.Max(DesiredHeight, cell.DesiredSize.Height);
                    }
                }

                if (column.IsFrozenLeft)
                {
                    frozenLeftEdge += column.ActualWidth;
                }
                else if (column.IsFrozenRight)
                {
                    rightFrozenEdge += column.ActualWidth;
                }
                scrollingLeftEdge += column.ActualWidth;
                totalDisplayWidth += column.ActualWidth;
            }

            // If we're using star sizing (and we're not waiting for an auto-column to finish growing)
            // then we will resize all the columns to fit the available space.
            if (OwningGrid.UsesStarSizing && !OwningGrid.AutoSizingColumns)
            {
                double adjustment = OwningGrid.CellsWidth - totalDisplayWidth;
                totalDisplayWidth += adjustment - OwningGrid.AdjustColumnWidths(0, adjustment, false);

                // Since we didn't know the final widths of the columns until we resized,
                // we waited until now to measure each cell
                double leftEdge = 0;
                if (autoSizeHeight)
                    DesiredHeight = 0;

                foreach (DataGridColumn column in OwningGrid.ColumnsInternal.GetVisibleColumns())
                {
                    DataGridCell cell = OwningRow.Cells[column.Index];
                    column.ComputeLayoutRoundedWidth(leftEdge);
                    cell.Measure(new Size(column.LayoutRoundedWidth, measureHeight));
                    if (autoSizeHeight)
                    {
                        DesiredHeight = Math.Max(DesiredHeight, cell.DesiredSize.Height);
                    }
                    leftEdge += column.ActualWidth;
                }
            }

            // Measure FillerCell, we're doing it unconditionally here because we don't know if we'll need the filler
            // column and we don't want to cause another Measure if we do
            if (!OwningGrid.UseLightweightFiller && OwningGrid.ColumnsInternal.FillerColumn.IsActive)
            {
                OwningRow.FillerCell.Measure(new Size(double.PositiveInfinity, DesiredHeight));
            }

            OwningGrid.ColumnsInternal.EnsureVisibleEdgedColumnsWidth();
            return new Size(OwningGrid.ColumnsInternal.VisibleEdgedColumnsWidth, DesiredHeight);
        }

        internal void Recycle()
        {
            // Clear out the cached desired height so it is not reused for other rows
            DesiredHeight = 0;
        }

        internal void InvalidateDesiredHeight()
        {
            DesiredHeight = 0;
        }

        internal void InvalidateChildIndex()
        {
            _childIndexChanged?.Invoke(this, ChildIndexChangedEventArgs.ChildIndexesReset);
        }

        private bool ShouldDisplayCell(DataGridColumn column, double frozenLeftEdge, double scrollingLeftEdge, double rightFrozenEdge, double rightFrozenStart)
        {
            if (!column.IsVisible)
            {
                return false;
            }

            scrollingLeftEdge += OwningGrid.HorizontalAdjustment;
            double leftEdge;
            if (column.IsFrozenLeft)
            {
                leftEdge = frozenLeftEdge;
            }
            else if (column.IsFrozenRight)
            {
                leftEdge = rightFrozenEdge;
            }
            else
            {
                leftEdge = scrollingLeftEdge;
            }
            double rightEdge = leftEdge + column.ActualWidth;
            if (column.IsFrozen)
            {
                return MathUtilities.GreaterThan(rightEdge, 0) &&
                       MathUtilities.LessThanOrClose(leftEdge, OwningGrid.CellsWidth);
            }

            return
                MathUtilities.GreaterThan(rightEdge, 0) &&
                MathUtilities.LessThanOrClose(leftEdge, OwningGrid.CellsWidth) &&
                MathUtilities.GreaterThan(rightEdge, frozenLeftEdge) &&
                MathUtilities.LessThan(leftEdge, rightFrozenStart);
        }
    }
}
