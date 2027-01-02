// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using System;

namespace Avalonia.Controls
{
    /// <summary>
    /// Supplies merged cell span definitions for a <see cref="DataGrid"/> in its current view coordinates.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    interface IDataGridCellMergeProvider
    {
        /// <summary>
        /// Attempts to resolve the merged cell span that contains (<paramref name="rowIndex"/>, <paramref name="columnIndex"/>).
        /// </summary>
        /// <param name="grid">The owning <see cref="DataGrid"/>.</param>
        /// <param name="rowIndex">Zero-based data row index in the current sorted/filtered view.</param>
        /// <param name="columnIndex">Zero-based column index in <see cref="DataGrid.Columns"/>.</param>
        /// <param name="span">When this method returns <see langword="true"/>, the merged span containing the cell.</param>
        /// <returns><see langword="true"/> if the cell belongs to a merged span; otherwise, <see langword="false"/>.</returns>
        bool TryGetCellSpan(DataGrid grid, int rowIndex, int columnIndex, out DataGridCellSpan span);
    }

    /// <summary>
    /// Optional change notification interface implemented by <see cref="IDataGridCellMergeProvider"/> instances
    /// that can mutate spans dynamically at runtime.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    interface INotifyCellMergeChanged
    {
        /// <summary>
        /// Raised when the set of merged cell spans has changed and dependent grids should re-layout.
        /// </summary>
        event EventHandler? CellMergesChanged;
    }
}
