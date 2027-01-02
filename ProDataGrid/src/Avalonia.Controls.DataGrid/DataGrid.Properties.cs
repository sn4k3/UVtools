// This source is subject to the Microsoft Public License (Ms-PL).
// Please see http://go.microsoft.com/fwlink/?LinkID=131993 for details.
// All other rights reserved.

#nullable disable

using Avalonia.Collections;
using Avalonia.Controls.DataGridDragDrop;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Selection;
using Avalonia.Controls.DataGridSorting;
using Avalonia.Controls.DataGridSearching;
using Avalonia.Controls.DataGridFilling;
using Avalonia.Controls.DataGridSizing;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Styling;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Avalonia.Controls
{
    /// <summary>
    /// Styled and direct properties
    /// </summary>
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
    partial class DataGrid
    {
        /// <summary>
        /// Identifies the CanUserReorderColumns dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserReorderColumnsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserReorderColumns));

        /// <summary>
        /// Gets or sets a value that indicates whether the user can change
        /// the column display order by dragging column headers with the mouse.
        /// </summary>
        public bool CanUserReorderColumns
        {
            get { return GetValue(CanUserReorderColumnsProperty); }
            set { SetValue(CanUserReorderColumnsProperty, value); }
        }

        /// <summary>
        /// Identifies the CanUserResizeColumns dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserResizeColumnsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserResizeColumns));

        /// <summary>
        /// Gets or sets a value that indicates whether the user can adjust column widths using the mouse.
        /// </summary>
        public bool CanUserResizeColumns
        {
            get { return GetValue(CanUserResizeColumnsProperty); }
            set { SetValue(CanUserResizeColumnsProperty, value); }
        }

        /// <summary>
        /// Identifies the CanUserResizeColumnsOnDoubleClick dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserResizeColumnsOnDoubleClickProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserResizeColumnsOnDoubleClick), true);

        /// <summary>
        /// Gets or sets a value that indicates whether a column can be auto-fit by double-clicking its resize handle.
        /// </summary>
        public bool CanUserResizeColumnsOnDoubleClick
        {
            get { return GetValue(CanUserResizeColumnsOnDoubleClickProperty); }
            set { SetValue(CanUserResizeColumnsOnDoubleClickProperty, value); }
        }

        /// <summary>
        /// Identifies the CanUserSortColumns dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserSortColumnsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserSortColumns), true);

        /// <summary>
        /// Gets or sets a value that indicates whether the user can sort columns by clicking the column header.
        /// </summary>
        public bool CanUserSortColumns
        {
            get { return GetValue(CanUserSortColumnsProperty); }
            set { SetValue(CanUserSortColumnsProperty, value); }
        }

        /// <summary>
        /// Identifies the CanUserHideColumns dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserHideColumnsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserHideColumns), true);

        /// <summary>
        /// Gets or sets a value that indicates whether the user can hide columns via UI features
        /// such as the column chooser.
        /// </summary>
        public bool CanUserHideColumns
        {
            get { return GetValue(CanUserHideColumnsProperty); }
            set { SetValue(CanUserHideColumnsProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="CanUserSelectColumns"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserSelectColumnsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserSelectColumns));

        /// <summary>
        /// Gets or sets a value that indicates whether the user can select entire columns by clicking the column header.
        /// </summary>
        public bool CanUserSelectColumns
        {
            get { return GetValue(CanUserSelectColumnsProperty); }
            set { SetValue(CanUserSelectColumnsProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="CanUserSelectRows"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserSelectRowsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserSelectRows), true);

        /// <summary>
        /// Gets or sets a value that indicates whether the user can select entire rows by clicking the row header.
        /// </summary>
        public bool CanUserSelectRows
        {
            get { return GetValue(CanUserSelectRowsProperty); }
            set { SetValue(CanUserSelectRowsProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="SuppressSortOnColumnHeaderSelection"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> SuppressSortOnColumnHeaderSelectionProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(SuppressSortOnColumnHeaderSelection), true);

        /// <summary>
        /// Gets or sets a value that indicates whether column header selection suppresses sorting clicks.
        /// </summary>
        public bool SuppressSortOnColumnHeaderSelection
        {
            get { return GetValue(SuppressSortOnColumnHeaderSelectionProperty); }
            set { SetValue(SuppressSortOnColumnHeaderSelectionProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="CanUserAddRows"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserAddRowsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserAddRows), true);

        /// <summary>
        /// Gets or sets a value that indicates whether the user can add rows.
        /// </summary>
        public bool CanUserAddRows
        {
            get { return GetValue(CanUserAddRowsProperty); }
            set { SetValue(CanUserAddRowsProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="CanUserDeleteRows"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserDeleteRowsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserDeleteRows), true);

        /// <summary>
        /// Gets or sets a value that indicates whether the user can delete rows.
        /// </summary>
        public bool CanUserDeleteRows
        {
            get { return GetValue(CanUserDeleteRowsProperty); }
            set { SetValue(CanUserDeleteRowsProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="CanUserPaste"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserPasteProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserPaste));

        /// <summary>
        /// Gets or sets a value that indicates whether the user can paste clipboard content into cells.
        /// </summary>
        public bool CanUserPaste
        {
            get { return GetValue(CanUserPasteProperty); }
            set { SetValue(CanUserPasteProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="AllowPasteConverterFallback"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> AllowPasteConverterFallbackProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(AllowPasteConverterFallback), true);

        /// <summary>
        /// Gets or sets whether paste falls back to default conversion when a binding converter fails.
        /// </summary>
        public bool AllowPasteConverterFallback
        {
            get { return GetValue(AllowPasteConverterFallbackProperty); }
            set { SetValue(AllowPasteConverterFallbackProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="CanUserReorderRows"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> CanUserReorderRowsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserReorderRows));

        /// <summary>
        /// Gets or sets a value that indicates whether the user can reorder rows via drag-and-drop.
        /// </summary>
        public bool CanUserReorderRows
        {
            get { return GetValue(CanUserReorderRowsProperty); }
            set { SetValue(CanUserReorderRowsProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ColumnDragHandle"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<DataGridColumnDragHandle> ColumnDragHandleProperty =
            AvaloniaProperty.Register<DataGrid, DataGridColumnDragHandle>(
                nameof(ColumnDragHandle),
                defaultValue: DataGridColumnDragHandle.ColumnHeader);

        /// <summary>
        /// Gets or sets the column drag handle surface.
        /// </summary>
        public DataGridColumnDragHandle ColumnDragHandle
        {
            get { return GetValue(ColumnDragHandleProperty); }
            set { SetValue(ColumnDragHandleProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ColumnDragHandleVisible"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> ColumnDragHandleVisibleProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(ColumnDragHandleVisible),
                defaultValue: true);

        /// <summary>
        /// Gets or sets a value that indicates whether the drag handle grip is visible in the column header.
        /// </summary>
        public bool ColumnDragHandleVisible
        {
            get => GetValue(ColumnDragHandleVisibleProperty);
            set => SetValue(ColumnDragHandleVisibleProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="RowDragHandle"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<DataGridRowDragHandle> RowDragHandleProperty =
            AvaloniaProperty.Register<DataGrid, DataGridRowDragHandle>(
                nameof(RowDragHandle),
                defaultValue: DataGridRowDragHandle.RowHeader);

        /// <summary>
        /// Gets or sets the row drag handle surface.
        /// </summary>
        public DataGridRowDragHandle RowDragHandle
        {
            get { return GetValue(RowDragHandleProperty); }
            set { SetValue(RowDragHandleProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="RowDragHandleVisible"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> RowDragHandleVisibleProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(RowDragHandleVisible),
                defaultValue: true);

        /// <summary>
        /// Gets or sets a value that indicates whether the drag handle grip is visible in the row header.
        /// </summary>
        public bool RowDragHandleVisible
        {
            get => GetValue(RowDragHandleVisibleProperty);
            set => SetValue(RowDragHandleVisibleProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="RowDragDropOptions"/> direct property.
        /// </summary>
        public static readonly DirectProperty<DataGrid, DataGridRowDragDropOptions> RowDragDropOptionsProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, DataGridRowDragDropOptions>(
                nameof(RowDragDropOptions),
                o => o.RowDragDropOptions,
                (o, v) => o.RowDragDropOptions = v);

        /// <summary>
        /// Gets or sets row drag/drop options.
        /// </summary>
        public DataGridRowDragDropOptions RowDragDropOptions
        {
            get => _rowDragDropOptions;
            set => SetAndRaise(RowDragDropOptionsProperty, ref _rowDragDropOptions, value ?? new DataGridRowDragDropOptions());
        }

        /// <summary>
        /// Identifies the <see cref="ActiveRowDragSession"/> direct property.
        /// </summary>
#nullable enable
        public static readonly DirectProperty<DataGrid, DataGridRowDragSession?> ActiveRowDragSessionProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, DataGridRowDragSession?>(
                nameof(ActiveRowDragSession),
                o => o.ActiveRowDragSession);

        /// <summary>
        /// Gets the current active row drag session for this grid, or <c>null</c> when no row drag is active.
        /// </summary>
        public DataGridRowDragSession? ActiveRowDragSession
        {
            get => _activeRowDragSession;
        }
#nullable restore

        /// <summary>
        /// Identifies the <see cref="RowDragFeedbackTemplate"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<IDataTemplate> RowDragFeedbackTemplateProperty =
            AvaloniaProperty.Register<DataGrid, IDataTemplate>(nameof(RowDragFeedbackTemplate));

        /// <summary>
        /// Gets or sets the template used to render custom row drag feedback content.
        /// </summary>
        public IDataTemplate RowDragFeedbackTemplate
        {
            get => GetValue(RowDragFeedbackTemplateProperty);
            set => SetValue(RowDragFeedbackTemplateProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="RowDragFeedbackOffset"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<Point> RowDragFeedbackOffsetProperty =
            AvaloniaProperty.Register<DataGrid, Point>(
                nameof(RowDragFeedbackOffset),
                new Point(16, 16));

        /// <summary>
        /// Gets or sets the pointer-relative offset for the custom row drag feedback template.
        /// </summary>
        public Point RowDragFeedbackOffset
        {
            get => GetValue(RowDragFeedbackOffsetProperty);
            set => SetValue(RowDragFeedbackOffsetProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="RowDropHandler"/> dependency property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<IDataGridRowDropHandler> RowDropHandlerProperty =
            AvaloniaProperty.Register<DataGrid, IDataGridRowDropHandler>(nameof(RowDropHandler));

        /// <summary>
        /// Gets or sets the handler used to perform row drops.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IDataGridRowDropHandler RowDropHandler
        {
            get => GetValue(RowDropHandlerProperty);
            set => SetValue(RowDropHandlerProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="RowDragDropControllerFactory"/> dependency property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<IDataGridRowDragDropControllerFactory> RowDragDropControllerFactoryProperty =
            AvaloniaProperty.Register<DataGrid, IDataGridRowDragDropControllerFactory>(
                nameof(RowDragDropControllerFactory));

        /// <summary>
        /// Gets or sets the controller factory used to wire drag/drop.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IDataGridRowDragDropControllerFactory RowDragDropControllerFactory
        {
            get => GetValue(RowDragDropControllerFactoryProperty);
            set => SetValue(RowDragDropControllerFactoryProperty, value);
        }

        /// <summary>
        /// Identifies the ColumnHeaderHeight dependency property.
        /// </summary>
        public static readonly StyledProperty<double> ColumnHeaderHeightProperty =
            AvaloniaProperty.Register<DataGrid, double>(
                nameof(ColumnHeaderHeight),
                defaultValue: double.NaN,
                validate: IsValidColumnHeaderHeight);

        private static bool IsValidColumnHeaderHeight(double value)
        {
            return double.IsNaN(value) ||
                (value >= DATAGRID_minimumColumnHeaderHeight && value <= DATAGRID_maxHeadersThickness);
        }

        /// <summary>
        /// Gets or sets the height of the column headers row.
        /// </summary>
        public double ColumnHeaderHeight
        {
            get { return GetValue(ColumnHeaderHeightProperty); }
            set { SetValue(ColumnHeaderHeightProperty, value); }
        }

        /// <summary>
        /// Identifies the ColumnWidth dependency property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridLength> ColumnWidthProperty =
            AvaloniaProperty.Register<DataGrid, DataGridLength>(nameof(ColumnWidth), defaultValue: DataGridLength.Auto);

        /// <summary>
        /// Gets or sets the standard width or automatic sizing mode of columns in the control.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridLength ColumnWidth
        {
            get { return GetValue(ColumnWidthProperty); }
            set { SetValue(ColumnWidthProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ColumnWidthSharingScope"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<DataGridColumnWidthSharingScope> ColumnWidthSharingScopeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridColumnWidthSharingScope>(nameof(ColumnWidthSharingScope));

        /// <summary>
        /// Gets or sets the scope that synchronizes columns with matching width-sharing group names.
        /// </summary>
        public DataGridColumnWidthSharingScope ColumnWidthSharingScope
        {
            get { return GetValue(ColumnWidthSharingScopeProperty); }
            set { SetValue(ColumnWidthSharingScopeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="VisualLayoutMode"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<DataGridVisualLayoutMode> VisualLayoutModeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridVisualLayoutMode>(
                nameof(VisualLayoutMode),
                defaultValue: DataGridVisualLayoutMode.Nested);

        /// <summary>
        /// Gets or sets how realized rows and cells are attached to the visual tree.
        /// </summary>
        /// <remarks>
        /// <see cref="DataGridVisualLayoutMode.Nested"/> is the compatibility default.
        /// <see cref="DataGridVisualLayoutMode.Flat"/> and
        /// <see cref="DataGridVisualLayoutMode.Virtualized"/> require a matching flat row
        /// theme, a finite <see cref="RowHeight"/>, and non-auto column widths.
        /// </remarks>
        public DataGridVisualLayoutMode VisualLayoutMode
        {
            get { return GetValue(VisualLayoutModeProperty); }
            set { SetValue(VisualLayoutModeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="RowTheme"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> RowThemeProperty =
            AvaloniaProperty.Register<DataGrid, ControlTheme>(nameof(RowTheme));

        /// <summary>
        /// Gets or sets the theme applied to all rows.
        /// </summary>
        public ControlTheme RowTheme
        {
            get { return GetValue(RowThemeProperty); }
            set { SetValue(RowThemeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="CellTheme"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> CellThemeProperty =
            AvaloniaProperty.Register<DataGrid, ControlTheme>(nameof(CellTheme));

        /// <summary>
        /// Gets or sets the theme applied to all cells.
        /// </summary>
        public ControlTheme CellTheme
        {
            get { return GetValue(CellThemeProperty); }
            set { SetValue(CellThemeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="UseLightweightFiller"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> UseLightweightFillerProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(UseLightweightFiller));

        /// <summary>
        /// Gets or sets whether unused trailing row width is represented by the row background instead of a filler cell control.
        /// </summary>
        public bool UseLightweightFiller
        {
            get { return GetValue(UseLightweightFillerProperty); }
            set { SetValue(UseLightweightFillerProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ColumnHeaderTheme"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> ColumnHeaderThemeProperty =
            AvaloniaProperty.Register<DataGrid, ControlTheme>(nameof(ColumnHeaderTheme));

        /// <summary>
        /// Gets or sets the theme applied to all column headers.
        /// </summary>
        public ControlTheme ColumnHeaderTheme
        {
            get { return GetValue(ColumnHeaderThemeProperty); }
            set { SetValue(ColumnHeaderThemeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ColumnHeaderContextMenu"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ContextMenu> ColumnHeaderContextMenuProperty =
            AvaloniaProperty.Register<DataGrid, ContextMenu>(nameof(ColumnHeaderContextMenu));

        /// <summary>
        /// Gets or sets the context menu applied to all column headers by default.
        /// </summary>
        public ContextMenu ColumnHeaderContextMenu
        {
            get { return GetValue(ColumnHeaderContextMenuProperty); }
            set { SetValue(ColumnHeaderContextMenuProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ColumnHeaderContextMenuColumnId"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<object> ColumnHeaderContextMenuColumnIdProperty =
            AvaloniaProperty.Register<DataGrid, object>(nameof(ColumnHeaderContextMenuColumnId));

        /// <summary>
        /// Gets or sets the column id associated with the last header context menu invocation.
        /// </summary>
        public object ColumnHeaderContextMenuColumnId
        {
            get { return GetValue(ColumnHeaderContextMenuColumnIdProperty); }
            set { SetValue(ColumnHeaderContextMenuColumnIdProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ColumnHeaderFilterTheme"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> ColumnHeaderFilterThemeProperty =
            AvaloniaProperty.Register<DataGrid, ControlTheme>(nameof(ColumnHeaderFilterTheme));

        /// <summary>
        /// Gets or sets the theme applied to column header filter buttons.
        /// </summary>
        public ControlTheme ColumnHeaderFilterTheme
        {
            get { return GetValue(ColumnHeaderFilterThemeProperty); }
            set { SetValue(ColumnHeaderFilterThemeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="RowGroupTheme"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> RowGroupThemeProperty =
            AvaloniaProperty.Register<DataGrid, ControlTheme>(nameof(RowGroupTheme));

        /// <summary>
        /// Gets or sets the theme applied to all row groups.
        /// </summary>
        public ControlTheme RowGroupTheme
        {
            get { return GetValue(RowGroupThemeProperty); }
            set { SetValue(RowGroupThemeProperty, value); }
        }

        public static readonly StyledProperty<int> FrozenColumnCountProperty =
            AvaloniaProperty.Register<DataGrid, int>(
                nameof(FrozenColumnCount),
                validate: ValidateFrozenColumnCount);

        /// <summary>
        /// Gets or sets the number of columns frozen on the left side of the grid.
        /// </summary>
        public int FrozenColumnCount
        {
            get { return GetValue(FrozenColumnCountProperty); }
            set { SetValue(FrozenColumnCountProperty, value); }
        }

        public static readonly StyledProperty<int> FrozenColumnCountRightProperty =
            AvaloniaProperty.Register<DataGrid, int>(
                nameof(FrozenColumnCountRight),
                validate: ValidateFrozenColumnCount);

        /// <summary>
        /// Gets or sets the number of columns frozen on the right side of the grid.
        /// </summary>
        public int FrozenColumnCountRight
        {
            get { return GetValue(FrozenColumnCountRightProperty); }
            set { SetValue(FrozenColumnCountRightProperty, value); }
        }

        private static bool ValidateFrozenColumnCount(int value) => value >= 0;

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridGridLinesVisibility> GridLinesVisibilityProperty =
            AvaloniaProperty.Register<DataGrid, DataGridGridLinesVisibility>(nameof(GridLinesVisibility));

        /// <summary>
        /// Gets or sets a value that indicates which grid lines separating inner cells are shown.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridGridLinesVisibility GridLinesVisibility
        {
            get { return GetValue(GridLinesVisibilityProperty); }
            set { SetValue(GridLinesVisibilityProperty, value); }
        }

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridHeadersVisibility> HeadersVisibilityProperty =
            AvaloniaProperty.Register<DataGrid, DataGridHeadersVisibility>(nameof(HeadersVisibility));

        /// <summary>
        /// Gets or sets a value that indicates the visibility of row and column headers.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridHeadersVisibility HeadersVisibility
        {
            get { return GetValue(HeadersVisibilityProperty); }
            set { SetValue(HeadersVisibilityProperty, value); }
        }

        public static readonly StyledProperty<IBrush> HorizontalGridLinesBrushProperty =
            AvaloniaProperty.Register<DataGrid, IBrush>(nameof(HorizontalGridLinesBrush));

        /// <summary>
        /// Gets or sets the <see cref="T:System.Windows.Media.Brush" /> that is used to paint grid lines separating rows.
        /// </summary>
        public IBrush HorizontalGridLinesBrush
        {
            get { return GetValue(HorizontalGridLinesBrushProperty); }
            set { SetValue(HorizontalGridLinesBrushProperty, value); }
        }

        public static readonly StyledProperty<ScrollBarVisibility> HorizontalScrollBarVisibilityProperty =
            AvaloniaProperty.Register<DataGrid, ScrollBarVisibility>(nameof(HorizontalScrollBarVisibility));

        /// <summary>
        /// Gets or sets a value that indicates how the horizontal scroll bar is displayed.
        /// </summary>
        public ScrollBarVisibility HorizontalScrollBarVisibility
        {
            get { return GetValue(HorizontalScrollBarVisibilityProperty); }
            set { SetValue(HorizontalScrollBarVisibilityProperty, value); }
        }

        public static readonly StyledProperty<bool> IsReadOnlyProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(IsReadOnly));

        /// <summary>
        /// Gets or sets a value that indicates whether the user can edit the values in the control.
        /// </summary>
        public bool IsReadOnly
        {
            get { return GetValue(IsReadOnlyProperty); }
            set { SetValue(IsReadOnlyProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="EditTriggers"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<DataGridEditTriggers> EditTriggersProperty =
            AvaloniaProperty.Register<DataGrid, DataGridEditTriggers>(
                nameof(EditTriggers),
                defaultValue: DataGridEditTriggers.Default);

        /// <summary>
        /// Gets or sets the user gestures that can enter edit mode.
        /// </summary>
        public DataGridEditTriggers EditTriggers
        {
            get { return GetValue(EditTriggersProperty); }
            set { SetValue(EditTriggersProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="EnterKeyNavigationMode"/> property.
        /// </summary>
        public static readonly StyledProperty<DataGridEnterKeyNavigationMode> EnterKeyNavigationModeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridEnterKeyNavigationMode>(
                nameof(EnterKeyNavigationMode),
                defaultValue: DataGridEnterKeyNavigationMode.Down);

        /// <summary>
        /// Gets or sets how ENTER moves the current cell while a cell is being edited.
        /// </summary>
        public DataGridEnterKeyNavigationMode EnterKeyNavigationMode
        {
            get { return GetValue(EnterKeyNavigationModeProperty); }
            set { SetValue(EnterKeyNavigationModeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ContinueEditingOnEnter"/> property.
        /// </summary>
        public static readonly StyledProperty<bool> ContinueEditingOnEnterProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(ContinueEditingOnEnter));

        /// <summary>
        /// Gets or sets a value that indicates whether ENTER opens the editor in the destination cell
        /// after committing the current cell.
        /// </summary>
        public bool ContinueEditingOnEnter
        {
            get { return GetValue(ContinueEditingOnEnterProperty); }
            set { SetValue(ContinueEditingOnEnterProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="RestrictTextInputEditToCells"/> dependency property.
        /// </summary>
        public static readonly StyledProperty<bool> RestrictTextInputEditToCellsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(RestrictTextInputEditToCells));

        /// <summary>
        /// Gets or sets a value that indicates whether text input can begin editing only from data cells.
        /// </summary>
        public bool RestrictTextInputEditToCells
        {
            get { return GetValue(RestrictTextInputEditToCellsProperty); }
            set { SetValue(RestrictTextInputEditToCellsProperty, value); }
        }

        public static readonly StyledProperty<bool> AreRowGroupHeadersFrozenProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(AreRowGroupHeadersFrozen),
                defaultValue: true);

        /// <summary>
        /// Gets or sets a value that indicates whether the row group header sections
        /// remain fixed at the width of the display area or can scroll horizontally.
        /// </summary>
        public bool AreRowGroupHeadersFrozen
        {
            get { return GetValue(AreRowGroupHeadersFrozenProperty); }
            set { SetValue(AreRowGroupHeadersFrozenProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="RowGroupSublevelIndent"/> property.
        /// </summary>
        public static readonly StyledProperty<double> RowGroupSublevelIndentProperty =
            AvaloniaProperty.Register<DataGrid, double>(
                nameof(RowGroupSublevelIndent),
                defaultValue: DATAGRID_defaultRowGroupSublevelIndent,
                validate: value => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0);

        /// <summary>
        /// Gets or sets the indent of each grouping level: the width the row group spacer column
        /// adds per level, before any row group header has been shown.
        /// </summary>
        public double RowGroupSublevelIndent
        {
            get { return GetValue(RowGroupSublevelIndentProperty); }
            set { SetValue(RowGroupSublevelIndentProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="RowGroupSpacerCellTheme"/> property.
        /// </summary>
        public static readonly StyledProperty<ControlTheme> RowGroupSpacerCellThemeProperty =
            AvaloniaProperty.Register<DataGrid, ControlTheme>(nameof(RowGroupSpacerCellTheme));

        /// <summary>
        /// Gets or sets the <see cref="ControlTheme"/> applied to cells in the row group spacer column.
        /// </summary>
        public ControlTheme RowGroupSpacerCellTheme
        {
            get { return GetValue(RowGroupSpacerCellThemeProperty); }
            set { SetValue(RowGroupSpacerCellThemeProperty, value); }
        }

        /// <summary>
        /// Defines the <see cref="IsScrollInertiaEnabled"/> property.
        /// </summary>
        public static readonly AttachedProperty<bool> IsScrollInertiaEnabledProperty =
            ScrollViewer.IsScrollInertiaEnabledProperty.AddOwner<DataGrid>();

        /// <summary>
        /// Gets or sets whether scroll gestures should include inertia in their behavior and value.
        /// </summary>
        public bool IsScrollInertiaEnabled
        {
            get => GetValue(IsScrollInertiaEnabledProperty);
            set => SetValue(IsScrollInertiaEnabledProperty, value);
        }

        public static readonly DirectProperty<DataGrid, bool> IsValidProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, bool>(
                nameof(IsValid),
                o => o.IsValid);

        public static readonly StyledProperty<double> MaxColumnWidthProperty =
            AvaloniaProperty.Register<DataGrid, double>(
                nameof(MaxColumnWidth),
                defaultValue: DATAGRID_defaultMaxColumnWidth,
                validate: IsValidColumnWidth);

        private static bool IsValidColumnWidth(double value)
        {
            return !double.IsNaN(value) && value > 0;
        }

        /// <summary>
        /// Gets or sets the maximum width of columns in the <see cref="T:Avalonia.Controls.DataGrid" /> .
        /// </summary>
        public double MaxColumnWidth
        {
            get { return GetValue(MaxColumnWidthProperty); }
            set { SetValue(MaxColumnWidthProperty, value); }
        }

        public static readonly StyledProperty<double> MinColumnWidthProperty =
            AvaloniaProperty.Register<DataGrid, double>(
                nameof(MinColumnWidth),
                defaultValue: DATAGRID_defaultMinColumnWidth,
                validate: IsValidMinColumnWidth);

        private static bool IsValidMinColumnWidth(double value)
        {
            return !double.IsNaN(value) && !double.IsPositiveInfinity(value) && value >= 0;
        }

        /// <summary>
        /// Gets or sets the minimum width of columns in the <see cref="T:Avalonia.Controls.DataGrid" />.
        /// </summary>
        public double MinColumnWidth
        {
            get { return GetValue(MinColumnWidthProperty); }
            set { SetValue(MinColumnWidthProperty, value); }
        }

        public static readonly StyledProperty<IBrush> RowBackgroundProperty =
            AvaloniaProperty.Register<DataGrid, IBrush>(nameof(RowBackground));

        /// <summary>
        /// Gets or sets the <see cref="T:System.Windows.Media.Brush" /> that is used to paint row backgrounds.
        /// </summary>
        public IBrush RowBackground
        {
            get { return GetValue(RowBackgroundProperty); }
            set { SetValue(RowBackgroundProperty, value); }
        }

        public static readonly StyledProperty<double> RowHeightProperty =
            AvaloniaProperty.Register<DataGrid, double>(
                nameof(RowHeight),
                defaultValue: double.NaN,
                validate: IsValidRowHeight);

        private static bool IsValidRowHeight(double value)
        {
            return double.IsNaN(value) ||
                (value >= DataGridRow.DATAGRIDROW_minimumHeight &&
                 value <= DataGridRow.DATAGRIDROW_maximumHeight);
        }

        /// <summary>
        /// Gets or sets the standard height of rows in the control.
        /// </summary>
        public double RowHeight
        {
            get { return GetValue(RowHeightProperty); }
            set { SetValue(RowHeightProperty, value); }
        }

        public static readonly StyledProperty<double> RowHeaderWidthProperty =
            AvaloniaProperty.Register<DataGrid, double>(
                nameof(RowHeaderWidth),
                defaultValue: double.NaN,
                validate: IsValidRowHeaderWidth);

        private static bool IsValidRowHeaderWidth(double value)
        {
            return double.IsNaN(value) ||
                (value >= DATAGRID_minimumRowHeaderWidth &&
                 value <= DATAGRID_maxHeadersThickness);
        }

        /// <summary>
        /// Gets or sets the width of the row header column.
        /// </summary>
        public double RowHeaderWidth
        {
            get { return GetValue(RowHeaderWidthProperty); }
            set { SetValue(RowHeaderWidthProperty, value); }
        }

        public static readonly StyledProperty<bool> ShowRowNumbersProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(ShowRowNumbers));

        /// <summary>
        /// Gets or sets a value indicating whether row headers display 1-based row numbers.
        /// </summary>
        public bool ShowRowNumbers
        {
            get { return GetValue(ShowRowNumbersProperty); }
            set { SetValue(ShowRowNumbersProperty, value); }
        }

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridSelectionMode> SelectionModeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridSelectionMode>(nameof(SelectionMode));

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridSelectionUnit> SelectionUnitProperty =
            AvaloniaProperty.Register<DataGrid, DataGridSelectionUnit>(
                nameof(SelectionUnit),
                defaultValue: DataGridSelectionUnit.FullRow);

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<bool> AllowTouchDragSelectionProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(AllowTouchDragSelection));

        /// <summary>
        /// Gets or sets the selection behavior of the data grid.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridSelectionMode SelectionMode
        {
            get { return GetValue(SelectionModeProperty); }
            set { SetValue(SelectionModeProperty, value); }
        }

        /// <summary>
        /// Gets or sets whether selection targets rows or cells.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridSelectionUnit SelectionUnit
        {
            get { return GetValue(SelectionUnitProperty); }
            set { SetValue(SelectionUnitProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="TrackSelectedCellsByItem"/> property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<bool> TrackSelectedCellsByItemProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(TrackSelectedCellsByItem));

        /// <summary>
        /// Gets or sets whether selected cells follow their row item instead of their row index.
        /// When <c>true</c>, the <see cref="DataGridCellInfo.RowIndex"/> of a selected cell reports
        /// the current row of its item, and inserting, removing, moving or sorting rows no longer
        /// rewrites the selected cells or raises <see cref="SelectedCellsChanged"/> for cells that only
        /// moved; cells only leave the selection when their row leaves the view. When <c>false</c>
        /// (the default), selected cells are kept by row index and every row change that moves a selected
        /// cell reports it with its new row index.
        /// </summary>
        /// <remarks>
        /// Rows are identified by item reference (value-type items by value). A selected cell whose item is
        /// shown by more than one row cannot follow its item, so as soon as the cell selection includes such
        /// an item (a cell is selected in one of those rows, or a row change shows a selected item again),
        /// the selected cells are kept by row index, exactly as when this property is <c>false</c>, until
        /// the cell selection is cleared. Each of those rows then has its own cells.
        /// </remarks>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        bool TrackSelectedCellsByItem
        {
            get { return GetValue(TrackSelectedCellsByItemProperty); }
            set { SetValue(TrackSelectedCellsByItemProperty, value); }
        }

        /// <summary>
        /// Gets or sets whether drag selection is allowed for touch or pen input.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        bool AllowTouchDragSelection
        {
            get { return GetValue(AllowTouchDragSelectionProperty); }
            set { SetValue(AllowTouchDragSelectionProperty, value); }
        }

        /// <summary>
        /// Defines the <see cref="KeyboardGestureOverrides"/> property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridKeyboardGestures> KeyboardGestureOverridesProperty =
            AvaloniaProperty.Register<DataGrid, DataGridKeyboardGestures>(nameof(KeyboardGestureOverrides));

        /// <summary>
        /// Gets or sets gesture overrides for built-in keyboard handling.
        /// </summary>
        /// <remarks>
        /// When set, any non-null gesture replaces the default mapping for that action.
        /// Use <see cref="Avalonia.Input.KeyGesture.Key"/> set to <see cref="Avalonia.Input.Key.None"/> to disable an action.
        /// </remarks>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridKeyboardGestures KeyboardGestureOverrides
        {
            get { return GetValue(KeyboardGestureOverridesProperty); }
            set { SetValue(KeyboardGestureOverridesProperty, value); }
        }

        public static readonly StyledProperty<IBrush> VerticalGridLinesBrushProperty =
            AvaloniaProperty.Register<DataGrid, IBrush>(nameof(VerticalGridLinesBrush));

        /// <summary>
        /// Gets or sets the <see cref="T:System.Windows.Media.Brush" /> that is used to paint grid lines separating columns.
        /// </summary>
        public IBrush VerticalGridLinesBrush
        {
            get { return GetValue(VerticalGridLinesBrushProperty); }
            set { SetValue(VerticalGridLinesBrushProperty, value); }
        }

        public static readonly StyledProperty<ScrollBarVisibility> VerticalScrollBarVisibilityProperty =
            AvaloniaProperty.Register<DataGrid, ScrollBarVisibility>(nameof(VerticalScrollBarVisibility));

        /// <summary>
        /// Gets or sets a value that indicates how the vertical scroll bar is displayed.
        /// </summary>
        public ScrollBarVisibility VerticalScrollBarVisibility
        {
            get { return GetValue(VerticalScrollBarVisibilityProperty); }
            set { SetValue(VerticalScrollBarVisibilityProperty, value); }
        }

        /// <summary>
        /// Defines the <see cref="RecycledContainerHidingMode"/> property.
        /// </summary>
        public static readonly StyledProperty<DataGridRecycleHidingMode> RecycledContainerHidingModeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridRecycleHidingMode>(
                nameof(RecycledContainerHidingMode),
                defaultValue: DataGridRecycleHidingMode.MoveOffscreen);

        /// <summary>
        /// Gets or sets how recycled containers are hidden: either moved far offscreen or simply
        /// marked invisible. Defaults to offscreen.
        /// </summary>
        public DataGridRecycleHidingMode RecycledContainerHidingMode
        {
            get { return GetValue(RecycledContainerHidingModeProperty); }
            set { SetValue(RecycledContainerHidingModeProperty, value); }
        }

        /// <summary>
        /// Defines the <see cref="KeepRecycledContainersInVisualTree"/> property.
        /// </summary>
        public static readonly StyledProperty<bool> KeepRecycledContainersInVisualTreeProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(KeepRecycledContainersInVisualTree),
                defaultValue: true);

        /// <summary>
        /// Gets or sets a value indicating whether recycled rows/group headers should remain in the
        /// rows presenter visual tree (arranged off-screen by default) instead of being removed.
        /// Defaults to true.
        /// </summary>
        public bool KeepRecycledContainersInVisualTree
        {
            get { return GetValue(KeepRecycledContainersInVisualTreeProperty); }
            set { SetValue(KeepRecycledContainersInVisualTreeProperty, value); }
        }

        /// <summary>
        /// Defines the <see cref="TrimRecycledContainers"/> property.
        /// </summary>
        public static readonly StyledProperty<bool> TrimRecycledContainersProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(TrimRecycledContainers),
                defaultValue: false);

        /// <summary>
        /// Gets or sets a value indicating whether recycled rows/group headers should be trimmed
        /// to a small buffer when the viewport contracts. Defaults to false to retain larger
        /// recycle pools unless explicitly trimmed.
        /// </summary>
        public bool TrimRecycledContainers
        {
            get { return GetValue(TrimRecycledContainersProperty); }
            set { SetValue(TrimRecycledContainersProperty, value); }
        }

        /// <summary>
        /// Defines the <see cref="UseLogicalScrollable"/> property.
        /// </summary>
        public static readonly StyledProperty<bool> UseLogicalScrollableProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(UseLogicalScrollable),
                defaultValue: false);

        /// <summary>
        /// Gets or sets a value indicating whether the DataGrid should use the new ILogicalScrollable
        /// implementation for scrolling. When true, the DataGridRowsPresenter participates in Avalonia's
        /// standard scroll contract. When false (default), uses the legacy custom ScrollBar handling.
        /// </summary>
        /// <remarks>
        /// This property is a feature flag for gradual migration to the new scrolling architecture.
        /// Setting this to true enables:
        /// - Standard ScrollViewer integration via ILogicalScrollable
        /// - Improved scroll chaining support
        /// - Better touch/inertia scrolling behavior
        /// - Potential future support for scroll anchoring
        /// 
        /// Note: Theme updates may be required for full ScrollViewer integration.
        /// </remarks>
        public bool UseLogicalScrollable
        {
            get { return GetValue(UseLogicalScrollableProperty); }
            set { SetValue(UseLogicalScrollableProperty, value); }
        }

        public static readonly StyledProperty<ITemplate<Control>> DropLocationIndicatorTemplateProperty =
            AvaloniaProperty.Register<DataGrid, ITemplate<Control>>(nameof(DropLocationIndicatorTemplate));

        /// <summary>
        /// Gets or sets the template that is used when rendering the column headers.
        /// </summary>
        public ITemplate<Control> DropLocationIndicatorTemplate
        {
            get { return GetValue(DropLocationIndicatorTemplateProperty); }
            set { SetValue(DropLocationIndicatorTemplateProperty, value); }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the grid should automatically scroll the
        /// selected item into view when selection changes.
        /// </summary>
        public static readonly StyledProperty<bool> AutoScrollToSelectedItemProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(AutoScrollToSelectedItem),
                defaultValue: false);

        /// <summary>
        /// Gets or sets whether the grid automatically scrolls to the selected item when selection
        /// changes.
        /// </summary>
        public bool AutoScrollToSelectedItem
        {
            get { return GetValue(AutoScrollToSelectedItemProperty); }
            set { SetValue(AutoScrollToSelectedItemProperty, value); }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the grid should automatically expand ancestor
        /// nodes when <see cref="SelectedItem"/> targets a collapsed hierarchical item.
        /// </summary>
        public static readonly StyledProperty<bool> AutoExpandSelectedItemProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(AutoExpandSelectedItem),
                defaultValue: false);

        /// <summary>
        /// Gets or sets whether the grid automatically expands ancestors when <see cref="SelectedItem"/>
        /// refers to a collapsed hierarchical item.
        /// </summary>
        public bool AutoExpandSelectedItem
        {
            get { return GetValue(AutoExpandSelectedItemProperty); }
            set { SetValue(AutoExpandSelectedItemProperty, value); }
        }

        /// <summary>
        /// Gets or sets whether the grid selects the current item when a new
        /// <see cref="IDataGridCollectionView"/> is assigned to <see cref="ItemsSource"/>.
        /// </summary>
        public static readonly StyledProperty<bool> AutoSelectCurrentItemOnItemsSourceChangeProperty =
            AvaloniaProperty.Register<DataGrid, bool>(
                nameof(AutoSelectCurrentItemOnItemsSourceChange),
                defaultValue: true);

        /// <summary>
        /// Gets or sets whether the grid selects the current item when a new
        /// <see cref="IDataGridCollectionView"/> is assigned to <see cref="ItemsSource"/>.
        /// </summary>
        public bool AutoSelectCurrentItemOnItemsSourceChange
        {
            get { return GetValue(AutoSelectCurrentItemOnItemsSourceChangeProperty); }
            set { SetValue(AutoSelectCurrentItemOnItemsSourceChangeProperty, value); }
        }

        private int _selectedIndex = -1;
        private object _selectedItem;
        private DataGridCellInfo _currentCell = DataGridCellInfo.Unset;

        public static readonly DirectProperty<DataGrid, int> SelectedIndexProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, int>(
                nameof(SelectedIndex),
                o => o.SelectedIndex,
                (o, v) => o.SelectedIndex = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the index of the current selection.
        /// </summary>
        /// <returns>
        /// The index of the current selection, or -1 if the selection is empty.
        /// </returns>
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set { SetSelectedIndexWithPreview(value); }
        }

        public static readonly DirectProperty<DataGrid, object> SelectedItemProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, object>(
                nameof(SelectedItem),
                o => o.SelectedItem,
                (o, v) => o.SelectedItem = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the data item corresponding to the selected row.
        /// </summary>
        public object SelectedItem
        {
            get { return _selectedItem; }
            set { SetSelectedItemWithPreview(value); }
        }

        public static readonly DirectProperty<DataGrid, IList> SelectedItemsProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IList>(
                nameof(SelectedItems),
                o => o.SelectedItems,
                (o, v) => o.SelectedItems = v,
                defaultBindingMode: BindingMode.TwoWay);

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly DirectProperty<DataGrid, IList<DataGridCellInfo>> SelectedCellsProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IList<DataGridCellInfo>>(
                nameof(SelectedCells),
                o => o.SelectedCells,
                (o, v) => o.SelectedCells = v,
                defaultBindingMode: BindingMode.TwoWay);

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly DirectProperty<DataGrid, IList<DataGridColumn>> SelectedColumnsProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IList<DataGridColumn>>(
                nameof(SelectedColumns),
                o => o.SelectedColumns,
                (o, v) => o.SelectedColumns = v,
                defaultBindingMode: BindingMode.TwoWay);

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly DirectProperty<DataGrid, DataGridCellInfo> CurrentCellProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, DataGridCellInfo>(
                nameof(CurrentCell),
                o => o.CurrentCell,
                (o, v) => o.CurrentCell = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets information about the current cell.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridCellInfo CurrentCell
        {
            get => _currentCell;
            set => TrySetCurrentCell(value);
        }

        /// <summary>
        /// Gets or sets the selection model that drives row selection. If not provided, a default
        /// selection model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, ISelectionModel> SelectionProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, ISelectionModel>(
                nameof(Selection),
                o => o.Selection,
                (o, v) => o.Selection = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the sorting model that drives column sorting. If not provided, a default
        /// sorting model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, ISortingModel> SortingModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, ISortingModel>(
                nameof(SortingModel),
                o => o.SortingModel,
                (o, v) => o.SortingModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the filtering model that drives column filtering. If not provided, a default
        /// filtering model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, Avalonia.Controls.DataGridFiltering.IFilteringModel> FilteringModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, Avalonia.Controls.DataGridFiltering.IFilteringModel>(
                nameof(FilteringModel),
                o => o.FilteringModel,
                (o, v) => o.FilteringModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the search model that drives global search. If not provided, a default
        /// search model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, ISearchModel> SearchModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, ISearchModel>(
                nameof(SearchModel),
                o => o.SearchModel,
                (o, v) => o.SearchModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the accessor-only fast-path options used by sorting, filtering, and searching.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly DirectProperty<DataGrid, DataGridFastPathOptions> FastPathOptionsProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, DataGridFastPathOptions>(
                nameof(FastPathOptions),
                o => o.FastPathOptions,
                (o, v) => o.FastPathOptions = v,
                defaultBindingMode: BindingMode.OneWay);

        /// <summary>
        /// Gets or sets the conditional formatting model that drives cell/row styling. If not provided, a default
        /// model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, Avalonia.Controls.DataGridConditionalFormatting.IConditionalFormattingModel> ConditionalFormattingModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, Avalonia.Controls.DataGridConditionalFormatting.IConditionalFormattingModel>(
                nameof(ConditionalFormattingModel),
                o => o.ConditionalFormattingModel,
                (o, v) => o.ConditionalFormattingModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the formula model that provides calculated column values. If not provided, a default
        /// model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel> FormulaModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel>(
                nameof(FormulaModel),
                o => o.FormulaModel,
                (o, v) => o.FormulaModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the fill model that drives the fill handle behavior. If not provided, a default
        /// fill model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, IDataGridFillModel> FillModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IDataGridFillModel>(
                nameof(FillModel),
                o => o.FillModel,
                (o, v) => o.FillModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the range interaction model that drives selection drag and fill handle ranges.
        /// </summary>
        public static readonly DirectProperty<DataGrid, Avalonia.Controls.DataGridInteractions.IDataGridRangeInteractionModel> RangeInteractionModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, Avalonia.Controls.DataGridInteractions.IDataGridRangeInteractionModel>(
                nameof(RangeInteractionModel),
                o => o.RangeInteractionModel,
                (o, v) => o.RangeInteractionModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the clipboard import model that drives paste behavior.
        /// </summary>
        public static readonly DirectProperty<DataGrid, Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModel> ClipboardImportModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModel>(
                nameof(ClipboardImportModel),
                o => o.ClipboardImportModel,
                (o, v) => o.ClipboardImportModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the editing interaction model that drives edit triggers and text input behavior.
        /// </summary>
        public static readonly DirectProperty<DataGrid, Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModel> EditingInteractionModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModel>(
                nameof(EditingInteractionModel),
                o => o.EditingInteractionModel,
                (o, v) => o.EditingInteractionModel = v,
                defaultBindingMode: BindingMode.TwoWay);

        /// <summary>
        /// Gets or sets the hierarchical model that drives tree-like rows. If not provided, a default
        /// hierarchical model is created.
        /// </summary>
        public static readonly DirectProperty<DataGrid, Avalonia.Controls.DataGridHierarchical.IHierarchicalModel> HierarchicalModelProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, Avalonia.Controls.DataGridHierarchical.IHierarchicalModel>(
                nameof(HierarchicalModel),
                o => o.HierarchicalModel,
                (o, v) => o.HierarchicalModel = v,
                defaultBindingMode: BindingMode.TwoWay);

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridClipboardCopyMode> ClipboardCopyModeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridClipboardCopyMode>(
                nameof(ClipboardCopyMode),
                defaultValue: DataGridClipboardCopyMode.ExcludeHeader);

        /// <summary>
        /// The property which determines how DataGrid content is copied to the Clipboard.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridClipboardCopyMode ClipboardCopyMode
        {
            get { return GetValue(ClipboardCopyModeProperty); }
            set { SetValue(ClipboardCopyModeProperty, value); }
        }

        /// <summary>
        /// Identifies the <see cref="ClipboardExportFormat"/> styled property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridClipboardExportFormat> ClipboardExportFormatProperty =
            AvaloniaProperty.Register<DataGrid, DataGridClipboardExportFormat>(
                nameof(ClipboardExportFormat),
                defaultValue: DataGridClipboardExportFormat.Text);

        /// <summary>
        /// Gets or sets the clipboard format emitted by the grid's default exporter. Use None to fall back to Text.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridClipboardExportFormat ClipboardExportFormat
        {
            get => GetValue(ClipboardExportFormatProperty);
            set => SetValue(ClipboardExportFormatProperty, value);
        }


        /// <summary>
        /// Identifies the <see cref="ClipboardExporter"/> styled property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<IDataGridClipboardExporter?> ClipboardExporterProperty =
            AvaloniaProperty.Register<DataGrid, IDataGridClipboardExporter?>(
                nameof(ClipboardExporter));

        /// <summary>
        /// Gets or sets the clipboard exporter responsible for building the clipboard payload.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IDataGridClipboardExporter? ClipboardExporter
        {
            get => GetValue(ClipboardExporterProperty);
            set => SetValue(ClipboardExporterProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="ClipboardFormatExporters"/> styled property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<IReadOnlyList<IDataGridClipboardFormatExporter>?> ClipboardFormatExportersProperty =
            AvaloniaProperty.Register<DataGrid, IReadOnlyList<IDataGridClipboardFormatExporter>?>(nameof(ClipboardFormatExporters));

        /// <summary>
        /// Gets or sets the per-format exporters used by the default clipboard exporter.
        /// If unset, built-in exporters (text, CSV, HTML) are used.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IReadOnlyList<IDataGridClipboardFormatExporter>? ClipboardFormatExporters
        {
            get => GetValue(ClipboardFormatExportersProperty);
            set => SetValue(ClipboardFormatExportersProperty, value);
        }

        /// <summary>
        /// Identifies the Columns direct property; bindings to Columns are fully supported.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly DirectProperty<DataGrid, IList<DataGridColumn>> ColumnsProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IList<DataGridColumn>>(
                nameof(Columns),
                o => o.Columns,
                (o, v) => o.Columns = v,
                defaultBindingMode: BindingMode.OneWay);

        /// <summary>
        /// Identifies the ColumnDefinitionsSource direct property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly DirectProperty<DataGrid, IList<DataGridColumnDefinition>> ColumnDefinitionsSourceProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IList<DataGridColumnDefinition>>(
                nameof(ColumnDefinitionsSource),
                o => o.ColumnDefinitionsSource,
                (o, v) => o.ColumnDefinitionsSource = v,
                defaultBindingMode: BindingMode.OneWay);

        /// <summary>
        /// Identifies the ColumnsSynchronizationMode styled property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<ColumnsSynchronizationMode> ColumnsSynchronizationModeProperty =
            AvaloniaProperty.Register<DataGrid, ColumnsSynchronizationMode>(
                nameof(ColumnsSynchronizationMode),
                ColumnsSynchronizationMode.OneWayToGrid,
                defaultBindingMode: BindingMode.OneWay);

        /// <summary>
        /// Identifies the ColumnsSourceResetBehavior styled property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<ColumnsSourceResetBehavior> ColumnsSourceResetBehaviorProperty =
            AvaloniaProperty.Register<DataGrid, ColumnsSourceResetBehavior>(
                nameof(ColumnsSourceResetBehavior),
                ColumnsSourceResetBehavior.Reload,
                defaultBindingMode: BindingMode.OneWay);

        /// <summary>
        /// Identifies the AutoGeneratedColumnsPlacement styled property.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<AutoGeneratedColumnsPlacement> AutoGeneratedColumnsPlacementProperty =
            AvaloniaProperty.Register<DataGrid, AutoGeneratedColumnsPlacement>(
                nameof(AutoGeneratedColumnsPlacement),
                AutoGeneratedColumnsPlacement.AfterSource,
                defaultBindingMode: BindingMode.OneWay);

        /// <summary>
        /// Gets or sets how a bound columns collection synchronizes with the grid.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        ColumnsSynchronizationMode ColumnsSynchronizationMode
        {
            get => GetValue(ColumnsSynchronizationModeProperty);
            set => SetValue(ColumnsSynchronizationModeProperty, value);
        }

        /// <summary>
        /// Gets or sets how the grid reacts to Reset notifications from the bound columns collection.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        ColumnsSourceResetBehavior ColumnsSourceResetBehavior
        {
            get => GetValue(ColumnsSourceResetBehaviorProperty);
            set => SetValue(ColumnsSourceResetBehaviorProperty, value);
        }

        /// <summary>
        /// Gets or sets where auto-generated columns should be placed relative to bound columns.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        AutoGeneratedColumnsPlacement AutoGeneratedColumnsPlacement
        {
            get => GetValue(AutoGeneratedColumnsPlacementProperty);
            set => SetValue(AutoGeneratedColumnsPlacementProperty, value);
        }

        public static readonly StyledProperty<bool> AutoGenerateColumnsProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(AutoGenerateColumns));

        /// <summary>
        /// Gets or sets a value that indicates whether columns are created
        /// automatically when the <see cref="P:Avalonia.Controls.DataGrid.ItemsSource" /> property is set.
        /// </summary>
        public bool AutoGenerateColumns
        {
            get { return GetValue(AutoGenerateColumnsProperty); }
            set { SetValue(AutoGenerateColumnsProperty, value); }
        }

        /// <summary>
        /// Identifies the ItemsSource property.
        /// </summary>
        public static readonly StyledProperty<IEnumerable> ItemsSourceProperty =
            AvaloniaProperty.Register<DataGrid, IEnumerable>(nameof(ItemsSource));

        /// <summary>
        /// Gets or sets a collection that is used to generate the content of the control.
        /// </summary>
        public IEnumerable ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly StyledProperty<bool> AreRowDetailsFrozenProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(AreRowDetailsFrozen));

        /// <summary>
        /// Gets or sets a value that indicates whether the row details sections remain
        /// fixed at the width of the display area or can scroll horizontally.
        /// </summary>
        public bool AreRowDetailsFrozen
        {
            get { return GetValue(AreRowDetailsFrozenProperty); }
            set { SetValue(AreRowDetailsFrozenProperty, value); }
        }

        public static readonly StyledProperty<IDataTemplate> RowDetailsTemplateProperty =
            AvaloniaProperty.Register<DataGrid, IDataTemplate>(nameof(RowDetailsTemplate));

        /// <summary>
        /// Gets or sets the template that is used to display the content of the details section of rows.
        /// </summary>
        public IDataTemplate RowDetailsTemplate
        {
            get { return GetValue(RowDetailsTemplateProperty); }
            set { SetValue(RowDetailsTemplateProperty, value); }
        }

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly StyledProperty<DataGridRowDetailsVisibilityMode> RowDetailsVisibilityModeProperty =
            AvaloniaProperty.Register<DataGrid, DataGridRowDetailsVisibilityMode>(nameof(RowDetailsVisibilityMode));

        /// <summary>
        /// Gets or sets a value that indicates when the details sections of rows are displayed.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridRowDetailsVisibilityMode RowDetailsVisibilityMode
        {
            get { return GetValue(RowDetailsVisibilityModeProperty); }
            set { SetValue(RowDetailsVisibilityModeProperty, value); }
        }

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly DirectProperty<DataGrid, IDataGridCollectionView> CollectionViewProperty =
            AvaloniaProperty.RegisterDirect<DataGrid, IDataGridCollectionView>(nameof(CollectionView),
                o => o.CollectionView);

        /// <summary>
        /// Gets current <see cref="IDataGridCollectionView"/>.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IDataGridCollectionView CollectionView =>
            DataConnection.CollectionView;

        // Estimators keep per-grid state, so no grid uses this instance: EffectiveRowHeightEstimator replaces it with the grid's own.
        private static readonly AdvancedRowHeightEstimator SharedDefaultRowHeightEstimator = new AdvancedRowHeightEstimator();

        /// <summary>
        /// Identifies the RowHeightEstimator dependency property.
        /// </summary>
        public static readonly StyledProperty<IDataGridRowHeightEstimator> RowHeightEstimatorProperty =
            AvaloniaProperty.Register<DataGrid, IDataGridRowHeightEstimator>(
                nameof(RowHeightEstimator),
                defaultValue: SharedDefaultRowHeightEstimator);

        /// <summary>
        /// Gets or sets the row height estimator used for scroll calculations.
        /// Setting this property allows using different algorithms for handling variable row heights.
        /// If not set, a default average-based estimator is used.
        /// </summary>
        public IDataGridRowHeightEstimator RowHeightEstimator
        {
            get { return GetValue(RowHeightEstimatorProperty); }
            set { SetValue(RowHeightEstimatorProperty, value); }
        }
    }
}
