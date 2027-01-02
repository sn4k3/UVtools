// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using System;

namespace Avalonia.Controls
{
    /// <summary>
    /// Controls how cells are merged (spanned across rows and/or columns) in a <see cref="DataGrid"/>.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    enum DataGridCellMergeMode
    {
        /// <summary>
        /// Cell merging is disabled.
        /// </summary>
        None = 0,

        /// <summary>
        /// Only explicit cell spans supplied by <see cref="DataGrid.CellMergeProvider"/> are applied.
        /// </summary>
        Explicit = 1,

        /// <summary>
        /// Automatically merges adjacent cells with equal values in the current sorted/filtered view,
        /// in addition to any explicit spans supplied by <see cref="DataGrid.CellMergeProvider"/>.
        /// </summary>
        AdjacentEqualValues = 2
    }

    /// <summary>
    /// Specifies the directions in which adjacent equal cell values are automatically merged
    /// when <see cref="DataGrid.CellMergeMode"/> is <see cref="DataGridCellMergeMode.AdjacentEqualValues"/>.
    /// </summary>
    [Flags]
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    enum DataGridCellMergeDirection
    {
        /// <summary>
        /// Do not automatically merge adjacent equal values.
        /// </summary>
        None = 0,

        /// <summary>
        /// Merge adjacent equal values vertically down a column.
        /// </summary>
        Vertical = 1 << 0,

        /// <summary>
        /// Merge adjacent equal values horizontally across adjacent visible columns in the same freeze zone.
        /// </summary>
        Horizontal = 1 << 1,

        /// <summary>
        /// Merge adjacent equal values both vertically and horizontally when rectangular regions match.
        /// </summary>
        Both = Vertical | Horizontal
    }
}
