// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

#nullable enable

using Avalonia.Interactivity;

namespace Avalonia.Controls
{
    /// <summary>
    /// Identifies the kind of interactive drag currently active on a <see cref="DataGridColumnHeader"/>.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    enum DataGridColumnHeaderDragMode
    {
        /// <summary>
        /// No column header drag is active.
        /// </summary>
        None = 0,

        /// <summary>
        /// A column header is being dragged to reorder columns.
        /// </summary>
        Reorder = 1,

        /// <summary>
        /// A column header edge is being dragged to resize a column.
        /// </summary>
        Resize = 2
    }

    /// <summary>
    /// Provides data for the <see cref="DataGrid.ColumnHeaderDragStarted"/> event.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    class DataGridColumnHeaderDragStartedEventArgs : RoutedEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DataGridColumnHeaderDragStartedEventArgs"/> class.
        /// </summary>
        public DataGridColumnHeaderDragStartedEventArgs(
            DataGridColumn column,
            DataGridColumnHeaderDragMode dragMode,
            double originalWidth,
            int originalDisplayIndex,
            RoutedEvent? routedEvent = null,
            object? source = null)
            : base(routedEvent, source)
        {
            Column = column;
            DragMode = dragMode;
            OriginalWidth = originalWidth;
            OriginalDisplayIndex = originalDisplayIndex;
        }

        /// <summary>
        /// Gets the column being dragged or resized.
        /// </summary>
        public DataGridColumn Column { get; }

        /// <summary>
        /// Gets the kind of drag operation that is starting.
        /// </summary>
        public DataGridColumnHeaderDragMode DragMode { get; }

        /// <summary>
        /// Gets the column's actual width before the drag started.
        /// </summary>
        public double OriginalWidth { get; }

        /// <summary>
        /// Gets the column's display index before the drag started.
        /// </summary>
        public int OriginalDisplayIndex { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the drag operation should be canceled.
        /// </summary>
        public bool Cancel { get; set; }
    }

    /// <summary>
    /// Provides data for the <see cref="DataGrid.ColumnHeaderDragCompleted"/> event.
    /// </summary>
#if !DATAGRID_INTERNAL
    public
#else
    internal
#endif
    class DataGridColumnHeaderDragCompletedEventArgs : RoutedEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DataGridColumnHeaderDragCompletedEventArgs"/> class.
        /// </summary>
        public DataGridColumnHeaderDragCompletedEventArgs(
            DataGridColumn column,
            DataGridColumnHeaderDragMode dragMode,
            bool canceled,
            double originalWidth,
            double finalWidth,
            int originalDisplayIndex,
            int finalDisplayIndex,
            RoutedEvent? routedEvent = null,
            object? source = null)
            : base(routedEvent, source)
        {
            Column = column;
            DragMode = dragMode;
            Canceled = canceled;
            OriginalWidth = originalWidth;
            FinalWidth = finalWidth;
            OriginalDisplayIndex = originalDisplayIndex;
            FinalDisplayIndex = finalDisplayIndex;
        }

        /// <summary>
        /// Gets the column that was dragged or resized.
        /// </summary>
        public DataGridColumn Column { get; }

        /// <summary>
        /// Gets the kind of drag operation that ended.
        /// </summary>
        public DataGridColumnHeaderDragMode DragMode { get; }

        /// <summary>
        /// Gets a value indicating whether the drag was canceled (for example, by losing pointer capture).
        /// </summary>
        public bool Canceled { get; }

        /// <summary>
        /// Gets the column's actual width before the drag started.
        /// </summary>
        public double OriginalWidth { get; }

        /// <summary>
        /// Gets the column's actual width after the drag completed.
        /// </summary>
        public double FinalWidth { get; }

        /// <summary>
        /// Gets the column's display index before the drag started.
        /// </summary>
        public int OriginalDisplayIndex { get; }

        /// <summary>
        /// Gets the column's display index after the drag completed.
        /// </summary>
        public int FinalDisplayIndex { get; }
    }
}
