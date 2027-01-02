// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using System;

namespace Avalonia.Controls
{
    /// <summary>
    /// Represents a rectangular merged cell region in a <see cref="DataGrid"/>'s current view coordinates.
    /// Row indices refer to zero-based data row indices; column indices refer to zero-based indices
    /// in <see cref="DataGrid.Columns"/> (or contiguous display-order offsets starting from the anchor column).
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    readonly struct DataGridCellSpan : IEquatable<DataGridCellSpan>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DataGridCellSpan"/> struct.
        /// </summary>
        /// <param name="startRowIndex">Zero-based anchor data row index.</param>
        /// <param name="startColumnIndex">Zero-based anchor column index in <see cref="DataGrid.Columns"/>.</param>
        /// <param name="rowSpan">Number of consecutive rows spanned (must be at least 1).</param>
        /// <param name="columnSpan">Number of consecutive columns spanned (must be at least 1).</param>
        public DataGridCellSpan(int startRowIndex, int startColumnIndex, int rowSpan, int columnSpan)
        {
            if (startRowIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startRowIndex), "StartRowIndex must be non-negative.");
            }

            if (startColumnIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startColumnIndex), "StartColumnIndex must be non-negative.");
            }

            if (rowSpan < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(rowSpan), "RowSpan must be at least 1.");
            }

            if (columnSpan < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(columnSpan), "ColumnSpan must be at least 1.");
            }

            StartRowIndex = startRowIndex;
            StartColumnIndex = startColumnIndex;
            RowSpan = rowSpan;
            ColumnSpan = columnSpan;
        }

        /// <summary>
        /// Gets the zero-based anchor data row index.
        /// </summary>
        public int StartRowIndex { get; }

        /// <summary>
        /// Gets the zero-based anchor column index in <see cref="DataGrid.Columns"/>.
        /// </summary>
        public int StartColumnIndex { get; }

        /// <summary>
        /// Gets the number of rows spanned (at least 1).
        /// </summary>
        public int RowSpan { get; }

        /// <summary>
        /// Gets the number of columns spanned (at least 1).
        /// </summary>
        public int ColumnSpan { get; }

        /// <summary>
        /// Gets the inclusive last data row index covered by this span.
        /// </summary>
        public int EndRowIndex => StartRowIndex + RowSpan - 1;

        /// <summary>
        /// Gets the inclusive last column index covered by this span.
        /// </summary>
        public int EndColumnIndex => StartColumnIndex + ColumnSpan - 1;

        /// <summary>
        /// Gets a value indicating whether this span merges more than a single cell.
        /// </summary>
        public bool IsMerged => RowSpan > 1 || ColumnSpan > 1;

        /// <summary>
        /// Returns whether the given view coordinates lie within this span.
        /// </summary>
        public bool Contains(int rowIndex, int columnIndex)
        {
            return rowIndex >= StartRowIndex
                && rowIndex <= EndRowIndex
                && columnIndex >= StartColumnIndex
                && columnIndex <= EndColumnIndex;
        }

        /// <summary>
        /// Returns whether the given view coordinates represent the top-left anchor cell of this span.
        /// </summary>
        public bool IsAnchor(int rowIndex, int columnIndex)
        {
            return rowIndex == StartRowIndex && columnIndex == StartColumnIndex;
        }

        /// <summary>
        /// Returns whether this span overlaps with <paramref name="other"/>.
        /// </summary>
        public bool Intersects(DataGridCellSpan other)
        {
            return StartRowIndex <= other.EndRowIndex
                && other.StartRowIndex <= EndRowIndex
                && StartColumnIndex <= other.EndColumnIndex
                && other.StartColumnIndex <= EndColumnIndex;
        }

        /// <inheritdoc />
        public bool Equals(DataGridCellSpan other)
        {
            return StartRowIndex == other.StartRowIndex
                && StartColumnIndex == other.StartColumnIndex
                && RowSpan == other.RowSpan
                && ColumnSpan == other.ColumnSpan;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj is DataGridCellSpan other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return HashCode.Combine(StartRowIndex, StartColumnIndex, RowSpan, ColumnSpan);
        }

        public static bool operator ==(DataGridCellSpan left, DataGridCellSpan right) => left.Equals(right);

        public static bool operator !=(DataGridCellSpan left, DataGridCellSpan right) => !left.Equals(right);

        /// <inheritdoc />
        public override string ToString()
        {
            return $"({StartRowIndex},{StartColumnIndex}) [{RowSpan}x{ColumnSpan}]";
        }
    }
}
