// This source is subject to the Microsoft Public License (Ms-PL).
// Please see http://go.microsoft.com/fwlink/?LinkID=131993 for details.
// All other rights reserved.

#nullable disable

using Avalonia.Interactivity;
using System;

namespace Avalonia.Controls
{
    /// <summary>
    /// Event declarations
    /// </summary>
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
    partial class DataGrid
    {
        /// <summary>
        /// Identifies the <see cref="AutoGeneratingColumn"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridAutoGeneratingColumnEventArgs> AutoGeneratingColumnEvent =
            RoutedEvent.Register<DataGrid, DataGridAutoGeneratingColumnEventArgs>(nameof(AutoGeneratingColumn), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="ColumnDisplayIndexChanged"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridColumnEventArgs> ColumnDisplayIndexChangedEvent =
            RoutedEvent.Register<DataGrid, DataGridColumnEventArgs>(nameof(ColumnDisplayIndexChanged), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="ColumnReordered"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridColumnEventArgs> ColumnReorderedEvent =
            RoutedEvent.Register<DataGrid, DataGridColumnEventArgs>(nameof(ColumnReordered), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="ColumnReordering"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridColumnReorderingEventArgs> ColumnReorderingEvent =
            RoutedEvent.Register<DataGrid, DataGridColumnReorderingEventArgs>(nameof(ColumnReordering), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="ColumnHeaderDragStarted"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridColumnHeaderDragStartedEventArgs> ColumnHeaderDragStartedEvent =
            RoutedEvent.Register<DataGrid, DataGridColumnHeaderDragStartedEventArgs>(nameof(ColumnHeaderDragStarted), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="ColumnHeaderDragCompleted"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridColumnHeaderDragCompletedEventArgs> ColumnHeaderDragCompletedEvent =
            RoutedEvent.Register<DataGrid, DataGridColumnHeaderDragCompletedEventArgs>(nameof(ColumnHeaderDragCompleted), RoutingStrategies.Bubble);

        private struct ActiveColumnHeaderDragState
        {
            public DataGrid Grid;
            public DataGridColumn Column;
            public DataGridColumnHeaderDragMode Mode;
            public double OriginalWidth;
            public int OriginalDisplayIndex;
        }

        private static ActiveColumnHeaderDragState _activeColumnHeaderDrag;

        /// <summary>
        /// Gets the active interactive column header drag mode on this grid, or <see cref="DataGridColumnHeaderDragMode.None"/> when idle.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridColumnHeaderDragMode ColumnHeaderDragMode =>
            ReferenceEquals(_activeColumnHeaderDrag.Grid, this)
                ? _activeColumnHeaderDrag.Mode
                : DataGridColumnHeaderDragMode.None;

        /// <summary>
        /// Gets the column currently being dragged or resized via its header on this grid, or <see langword="null"/> when idle.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridColumn DraggingColumn =>
            ReferenceEquals(_activeColumnHeaderDrag.Grid, this)
                ? _activeColumnHeaderDrag.Column
                : null;

        /// <summary>
        /// Identifies the <see cref="LoadingRow"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridRowEventArgs> LoadingRowEvent =
            RoutedEvent.Register<DataGrid, DataGridRowEventArgs>(nameof(LoadingRow), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="Sorting"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridColumnEventArgs> SortingEvent =
            RoutedEvent.Register<DataGrid, DataGridColumnEventArgs>(nameof(Sorting), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="UnloadingRow"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridRowEventArgs> UnloadingRowEvent =
            RoutedEvent.Register<DataGrid, DataGridRowEventArgs>(nameof(UnloadingRow), RoutingStrategies.Bubble);

        /// <summary>
        /// Occurs one time for each public, non-static property in the bound data type when the
        /// <see cref="P:Avalonia.Controls.DataGrid.ItemsSource" /> property is changed and the
        /// <see cref="P:Avalonia.Controls.DataGrid.AutoGenerateColumns" /> property is true.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridAutoGeneratingColumnEventArgs> AutoGeneratingColumn
        {
            add => AddHandler(AutoGeneratingColumnEvent, value);
            remove => RemoveHandler(AutoGeneratingColumnEvent, value);
        }

        /// <summary>
        /// Occurs when the <see cref="P:Avalonia.Controls.DataGridColumn.DisplayIndex" />
        /// property of a column changes.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridColumnEventArgs> ColumnDisplayIndexChanged
        {
            add => AddHandler(ColumnDisplayIndexChangedEvent, value);
            remove => RemoveHandler(ColumnDisplayIndexChangedEvent, value);
        }

        /// <summary>
        /// Raised when column reordering ends, to allow subscribers to clean up.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridColumnEventArgs> ColumnReordered
        {
            add => AddHandler(ColumnReorderedEvent, value);
            remove => RemoveHandler(ColumnReorderedEvent, value);
        }

        /// <summary>
        /// Raised when starting a column reordering action.  Subscribers to this event can
        /// set tooltip and caret UIElements, constrain tooltip position, indicate that
        /// a preview should be shown, or cancel reordering.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridColumnReorderingEventArgs> ColumnReordering
        {
            add => AddHandler(ColumnReorderingEvent, value);
            remove => RemoveHandler(ColumnReorderingEvent, value);
        }

        /// <summary>
        /// Occurs when a column header drag (reorder or resize) begins.
        /// Subscribers may set <see cref="DataGridColumnHeaderDragStartedEventArgs.Cancel"/> to abort the drag.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridColumnHeaderDragStartedEventArgs> ColumnHeaderDragStarted
        {
            add => AddHandler(ColumnHeaderDragStartedEvent, value);
            remove => RemoveHandler(ColumnHeaderDragStartedEvent, value);
        }

        /// <summary>
        /// Occurs when a column header drag (reorder or resize) finishes or is canceled (for example, on capture loss).
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridColumnHeaderDragCompletedEventArgs> ColumnHeaderDragCompleted
        {
            add => AddHandler(ColumnHeaderDragCompletedEvent, value);
            remove => RemoveHandler(ColumnHeaderDragCompletedEvent, value);
        }

        /// <summary>
        /// Occurs after a <see cref="T:Avalonia.Controls.DataGridRow" />
        /// is instantiated, so that you can customize it before it is used.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridRowEventArgs> LoadingRow
        {
            add => AddHandler(LoadingRowEvent, value);
            remove => RemoveHandler(LoadingRowEvent, value);
        }

        /// <summary>
        /// Identifies the <see cref="SelectionChanged"/> routed event.
        /// </summary>
        public static readonly RoutedEvent<SelectionChangedEventArgs> SelectionChangedEvent =
            RoutedEvent.Register<DataGrid, SelectionChangedEventArgs>(nameof(SelectionChanged), RoutingStrategies.Bubble);

        /// <summary>
        /// Occurs when the <see cref="DataGridColumn"/> sorting request is triggered.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridColumnEventArgs> Sorting
        {
            add => AddHandler(SortingEvent, value);
            remove => RemoveHandler(SortingEvent, value);
        }

        /// <summary>
        /// Occurs when a <see cref="T:Avalonia.Controls.DataGridRow" />
        /// object becomes available for reuse.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridRowEventArgs> UnloadingRow
        {
            add => AddHandler(UnloadingRowEvent, value);
            remove => RemoveHandler(UnloadingRowEvent, value);
        }

        /// <summary>
        /// Raises the AutoGeneratingColumn event.
        /// </summary>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void OnAutoGeneratingColumn(DataGridAutoGeneratingColumnEventArgs e)
        {
            e.RoutedEvent ??= AutoGeneratingColumnEvent;
            e.Source ??= this;
            RaiseEvent(e);
        }

        /// <summary>
        /// Raises the <see cref="ColumnHeaderDragStarted"/> event.
        /// </summary>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void OnColumnHeaderDragStarted(DataGridColumnHeaderDragStartedEventArgs e)
        {
            e.RoutedEvent ??= ColumnHeaderDragStartedEvent;
            e.Source ??= this;
            RaiseEvent(e);
        }

        /// <summary>
        /// Raises the <see cref="ColumnHeaderDragCompleted"/> event.
        /// </summary>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void OnColumnHeaderDragCompleted(DataGridColumnHeaderDragCompletedEventArgs e)
        {
            e.RoutedEvent ??= ColumnHeaderDragCompletedEvent;
            e.Source ??= this;
            RaiseEvent(e);
        }

        internal bool NotifyColumnHeaderDragStarted(DataGridColumn column, DataGridColumnHeaderDragMode mode)
        {
            if (column == null || mode == DataGridColumnHeaderDragMode.None)
            {
                return false;
            }

            double originalWidth = column.ActualWidth;
            int originalDisplayIndex = column.DisplayIndex;
            _activeColumnHeaderDrag = new ActiveColumnHeaderDragState
            {
                Grid = this,
                Column = column,
                Mode = mode,
                OriginalWidth = originalWidth,
                OriginalDisplayIndex = originalDisplayIndex
            };

            bool shouldRaise = GetType() != typeof(DataGrid);
            if (!shouldRaise)
            {
                using var route = BuildEventRoute(ColumnHeaderDragStartedEvent);
                shouldRaise = route.HasHandlers;
            }

            if (!shouldRaise)
            {
                return true;
            }

            var args = new DataGridColumnHeaderDragStartedEventArgs(
                column,
                mode,
                originalWidth,
                originalDisplayIndex,
                ColumnHeaderDragStartedEvent,
                this);
            OnColumnHeaderDragStarted(args);

            if (args.Cancel)
            {
                if (ReferenceEquals(_activeColumnHeaderDrag.Grid, this))
                {
                    _activeColumnHeaderDrag = default;
                }
                return false;
            }

            return true;
        }

        internal void NotifyColumnHeaderDragCompleted(bool canceled)
        {
            if (!ReferenceEquals(_activeColumnHeaderDrag.Grid, this) ||
                _activeColumnHeaderDrag.Mode == DataGridColumnHeaderDragMode.None ||
                _activeColumnHeaderDrag.Column == null)
            {
                return;
            }

            var state = _activeColumnHeaderDrag;
            _activeColumnHeaderDrag = default;

            bool shouldRaise = GetType() != typeof(DataGrid);
            if (!shouldRaise)
            {
                using var route = BuildEventRoute(ColumnHeaderDragCompletedEvent);
                shouldRaise = route.HasHandlers;
            }

            if (!shouldRaise)
            {
                return;
            }

            var args = new DataGridColumnHeaderDragCompletedEventArgs(
                state.Column,
                state.Mode,
                canceled,
                state.OriginalWidth,
                state.Column.ActualWidth,
                state.OriginalDisplayIndex,
                state.Column.DisplayIndex,
                ColumnHeaderDragCompletedEvent,
                this);
            OnColumnHeaderDragCompleted(args);
        }
    }
}
