// This source is subject to the Microsoft Public License (Ms-PL).
// Please see http://go.microsoft.com/fwlink/?LinkID=131993 for details.
// All other rights reserved.

#nullable disable

using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Controls.DataGridSelection;
using Avalonia.Controls.Selection;
using Avalonia.Controls.DataGridFiltering;
using Avalonia.Controls.DataGridSearching;
using Avalonia.Controls.DataGridFilling;
using Avalonia.Controls.DataGridConditionalFormatting;
using Avalonia.Controls.DataGridClipboard;
using Avalonia.Controls.DataGridEditing;
using Avalonia.Controls.DataGridInteractions;
using Avalonia.Controls.DataGridHierarchical;
using Avalonia.Controls.DataGridDragDrop;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Utilities;
using Avalonia.Threading;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Linq;
using Avalonia.Input.Platform;
using System.ComponentModel.DataAnnotations;
using Avalonia.Automation.Peers;
using Avalonia.Controls.Automation.Peers;
using Avalonia.Controls.Utils;
using Avalonia.Layout;
using Avalonia.Controls.Metadata;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Controls.DataGridSorting;
using Avalonia.Styling;
using Avalonia.Reactive;
using System.Reflection;
using System.Globalization;
using System.Threading;

namespace Avalonia.Controls
{
    /// <summary>
    /// Displays data in a customizable grid.
    /// </summary>
    [TemplatePart(DATAGRID_elementBottomRightCornerHeaderName,     typeof(Visual))]
    [TemplatePart(DATAGRID_elementColumnHeadersPresenterName,      typeof(DataGridColumnHeadersPresenter))]
    [TemplatePart(DATAGRID_elementFrozenColumnScrollBarSpacerName, typeof(Control))]
    [TemplatePart(DATAGRID_elementFrozenColumnScrollBarSpacerRightName, typeof(Control))]
    [TemplatePart(DATAGRID_elementHorizontalScrollbarName,         typeof(ScrollBar))]
    [TemplatePart(DATAGRID_elementRowsPresenterName,               typeof(DataGridRowsPresenter))]
    [TemplatePart(DATAGRID_elementSelectionOverlayName,            typeof(Canvas))]
    [TemplatePart(DATAGRID_elementSelectionOutlineName,            typeof(Border))]
    [TemplatePart(DATAGRID_elementFillHandleName,                  typeof(Border))]
    [TemplatePart(DATAGRID_elementScrollViewerName,                typeof(ScrollViewer))]
    [TemplatePart(DATAGRID_elementTopLeftCornerHeaderName,         typeof(ContentControl))]
    [TemplatePart(DATAGRID_elementTopRightCornerHeaderName,        typeof(ContentControl))]
    [TemplatePart(DATAGRID_elementVerticalScrollbarName,           typeof(ScrollBar))]
    [PseudoClasses(":invalid", ":empty-rows", ":empty-columns")]
#if !DATAGRID_INTERNAL
public
#else
internal
#endif
    partial class DataGrid : TemplatedControl
    {
        private const string DATAGRID_elementRowsPresenterName = "PART_RowsPresenter";
        private const string DATAGRID_elementColumnHeadersPresenterName = "PART_ColumnHeadersPresenter";
        private const string DATAGRID_elementFrozenColumnScrollBarSpacerName = "PART_FrozenColumnScrollBarSpacer";
        private const string DATAGRID_elementFrozenColumnScrollBarSpacerRightName = "PART_FrozenColumnScrollBarSpacerRight";
        private const string DATAGRID_elementScrollViewerName = "PART_ScrollViewer";
        private const string DATAGRID_elementSelectionOverlayName = "PART_SelectionOverlay";
        private const string DATAGRID_elementSelectionOutlineName = "PART_SelectionOutline";
        private const string DATAGRID_elementFillHandleName = "PART_FillHandle";
        private const string DATAGRID_elementTopLeftCornerHeaderName = "PART_TopLeftCornerHeader";
        private const string DATAGRID_elementTopRightCornerHeaderName = "PART_TopRightCornerHeader";
        private const string DATAGRID_elementBottomRightCornerHeaderName = "PART_BottomRightCorner";
        private const string DATAGRID_elementTotalSummaryRowName = "PART_TotalSummaryRow";
        internal const bool DATAGRID_defaultCanUserReorderColumns = true;
        internal const bool DATAGRID_defaultCanUserResizeColumns = true;
        internal const bool DATAGRID_defaultCanUserSortColumns = true;
        internal const bool DATAGRID_defaultCanUserHideColumns = true;

        /// <summary>
        /// The default order to use for columns when there is no <see cref="DisplayAttribute.Order"/>
        /// value available for the property.
        /// </summary>
        /// <remarks>
        /// The value of 10,000 comes from the DataAnnotations spec, allowing
        /// some properties to be ordered at the beginning and some at the end.
        /// </remarks>
        private const int DATAGRID_defaultColumnDisplayOrder = 10000;

        private const double DATAGRID_horizontalGridLinesThickness = 1;
        private const double DATAGRID_minimumRowHeaderWidth = 4;
        private const double DATAGRID_minimumColumnHeaderHeight = 4;
        internal const double DATAGRID_maximumStarColumnWidth = 10000;
        internal const double DATAGRID_minimumStarColumnWidth = 0.001;
        private const double DATAGRID_mouseWheelDelta = 50.0;
        private const double DATAGRID_maxHeadersThickness = 32768;

        private const double DATAGRID_defaultRowHeight = 22;
        internal const double DATAGRID_defaultRowGroupSublevelIndent = 20;
        private const double DATAGRID_defaultMinColumnWidth = 20;
        private const double DATAGRID_defaultMaxColumnWidth = double.PositiveInfinity;

        /// <summary>
        /// Invoked when preparing a row container for an item.
        /// Mirrors ItemsControl naming while using the DataGrid row pipeline.
        /// </summary>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void PrepareContainerForItemOverride(DataGridRow element, object item)
        {
            element.DataContext = item;
            element.IsPlaceholder = ReferenceEquals(item, DataGridCollectionView.NewItemPlaceholder);
            element.IsValid = true;
            element.ValidationSeverity = DataGridValidationSeverity.None;
            element.ClearDragDropState();
            RestoreRowValidationState(element, item);
        }

        /// <summary>
        /// Invoked when clearing a row container for reuse or removal.
        /// </summary>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void ClearContainerForItemOverride(DataGridRow element, object item)
        {
            ClearContainerState(element, clearDataContext: true);
        }

        private void ClearContainerState(DataGridRow element, bool clearDataContext)
        {
            var previousSuppress = _suppressSelectionUpdatesFromRows;
            _suppressSelectionUpdatesFromRows = true;
            try
            {
                element.IsSelected = false;
                element.IsPlaceholder = false;
                element.ClearDragDropState();
                ClearRowValidation(element);
                if (clearDataContext)
                {
                    element.DataContext = null;
                }
                element.ClearPointerOverState();
            }
            finally
            {
                _suppressSelectionUpdatesFromRows = previousSuppress;
            }
        }

        /// <summary>
        /// Determines whether the provided item is already a DataGridRow container.
        /// </summary>
        protected virtual bool IsItemItsOwnContainerOverride(object item) => item is DataGridRow;

        /// <summary>
        /// Invoked when a row container is being virtualized/recycled.
        /// </summary>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void OnCleanUpVirtualizedItem(DataGridRow element)
        {
        }

        internal void NotifyRowRecycling(DataGridRow row)
        {
            DataGridDiagnostics.RecordRowRecycled();
            row.RecycledDataContext ??= row.DataContext;
            row.RecycledIsPlaceholder = row.IsPlaceholder;

            // The default virtual surface has no retained display cells and its base cleanup hook
            // is empty. Keep the old item assigned until the recycled row receives its next item,
            // avoiding an otherwise redundant item -> null -> item binding transition. Derived grids
            // and custom containers retain the complete virtual cleanup contract below.
            if (UsesDefaultVirtualRowPipeline &&
                row.GetType() == typeof(DataGridRow))
            {
                // A LoadingRow observer must see freshly prepared row state. Handler-free
                // surface rows can defer these assignments until LoadRowVisualsForDisplay.
                if (HasLoadingRowHandlers())
                {
                    ClearContainerState(row, clearDataContext: false);
                }
                return;
            }

            row.PreserveRecycledRootDataContext();
            OnCleanUpVirtualizedItem(row);
            ClearContainerForItemOverride(row, row.DataContext);
        }

        internal void NotifyRowPrepared(DataGridRow row, object item)
        {
            PrepareRowForItem(row, item);
            NotifyPreparedRowCells(row);
        }

        private void PrepareRowForItem(DataGridRow row, object item)
        {
            DataGridDiagnostics.RecordRowPrepared();
            PrepareContainerForItemOverride(row, item);
        }

        private void PrepareDefaultVirtualSurfaceRow(
            DataGridRow row,
            object item,
            bool recordDiagnostics = true)
        {
            if (recordDiagnostics)
            {
                DataGridDiagnostics.RecordRowPrepared();
            }

            // Default surface rows have no cell containers. Recycling retains their previous
            // item until this bind, so only reset row-level validation here; selection and other
            // visual state are overwritten by LoadRowVisualsForDisplay before the row is shown.
            if (!row.IsValid)
            {
                row.IsValid = true;
            }
            if (row.ValidationSeverity != DataGridValidationSeverity.None)
            {
                row.ValidationSeverity = DataGridValidationSeverity.None;
            }
            if (item is INotifyDataErrorInfo)
            {
                RestoreRowValidationState(row, item);
            }
        }

        private void NotifyPreparedRowCells(DataGridRow row)
        {
            if (UsesFlatVisualLayout)
            {
                row.UpdateFlatCellDataContexts();
            }
            NotifyCellsPrepared(row);
        }

        /// <summary>
        /// Called when the rows presenter viewport changes (virtualization hook).
        /// </summary>
        /// <param name="oldViewport">Previous viewport size.</param>
        /// <param name="newViewport">New viewport size.</param>
        protected internal virtual void OnRowsPresenterViewportChanged(Size oldViewport, Size newViewport)
        {
            using var _ = DataGridDiagnostics.BeginRowsPresenterViewportChanged();

            if (!UseLogicalScrollable || _rowsPresenter == null)
            {
                return;
            }

            var effectiveHeight = newViewport.Height;
            if (!double.IsNaN(Height) && !double.IsInfinity(Height) && Height > 0)
            {
                var headerHeight = 0.0;
                if (AreColumnHeadersVisible)
                {
                    if (_columnHeadersPresenter != null && _columnHeadersPresenter.Bounds.Height > 0)
                    {
                        headerHeight = _columnHeadersPresenter.Bounds.Height;
                    }
                    else if (!double.IsNaN(ColumnHeaderHeight))
                    {
                        headerHeight = ColumnHeaderHeight;
                    }
                }

                var constrainedHeight = Math.Max(0, Height - headerHeight);
                if (constrainedHeight > 0 && constrainedHeight < effectiveHeight)
                {
                    effectiveHeight = constrainedHeight;
                }
            }

            if (MathUtilities.AreClose(oldViewport.Height, effectiveHeight) &&
                !(MathUtilities.LessThanOrClose(effectiveHeight, 0) && DisplayData.FirstScrollingSlot != -1))
            {
                return;
            }

            if (MathUtilities.LessThanOrClose(effectiveHeight, 0))
            {
                ResetDisplayedRows();
                return;
            }

            if (SlotCount == 0 || ColumnsItemsInternal.Count == 0)
            {
                return;
            }

            if (DisplayData.FirstScrollingSlot == -1)
            {
                int firstVisibleSlot = FirstVisibleSlot;
                if (firstVisibleSlot == -1)
                {
                    return;
                }

                NegVerticalOffset = 0;
                UpdateDisplayedRows(firstVisibleSlot, effectiveHeight);
                return;
            }

            UpdateDisplayedRows(DisplayData.FirstScrollingSlot, effectiveHeight);
        }

        private INotifyCollectionChanged _topLevelGroup;

        private Visual _bottomRightCorner;
        private DataGridColumnHeadersPresenter _columnHeadersPresenter;
        private DataGridRowsPresenter _rowsPresenter;
        private ScrollViewer _scrollViewer;
        private Canvas _selectionOverlay;
        private Border _selectionOutline;
        private Border _fillHandle;

        private ContentControl _topLeftCornerHeader;
        private ContentControl _topRightCornerHeader;
        private Control _frozenColumnScrollBarSpacer;
        private Control _frozenColumnScrollBarSpacerRight;

        // the sum of the widths in pixels of the scrolling columns preceding
        // the first displayed scrolling column
        private double _horizontalOffset;

        // the number of pixels of the firstDisplayedScrollingCol which are not displayed
        private double _negHorizontalOffset;
        private byte _autoGeneratingColumnOperationCount;
        private bool _areHandlersSuspended;
        private bool _autoSizingColumns;
        private IndexToValueTable<bool> _collapsedSlotsTable;
        private readonly DataGridScrollHeightIndex _scrollHeightIndex = new();
        private bool _scrollHeightIndexDirty = true;
        private bool _scrollHeightIndexEstimatorDirty;
        private readonly IDataGridScrollStateManager _scrollStateManager;
        private int _ownerThreadId;
        private int _isAttachedToVisualTreeForThreadAccess;

        // used to store the current column during a Reset

        // this is a workaround only for the scenarios where we need it, it is not all encompassing nor always updated
        private Avalonia.Controls.DataGridSorting.ISortingModel _sortingModel;
        private Avalonia.Controls.DataGridSorting.DataGridSortingAdapter _sortingAdapter;
        private Avalonia.Controls.DataGridSorting.IDataGridSortingModelFactory _sortingModelFactory;
        private Avalonia.Controls.DataGridSorting.IDataGridSortingAdapterFactory _sortingAdapterFactory;
        private bool _syncingColumnSortDirection;
        private Avalonia.Controls.DataGridFiltering.IFilteringModel _filteringModel;
        private Avalonia.Controls.DataGridFiltering.DataGridFilteringAdapter _filteringAdapter;
        private Avalonia.Controls.DataGridFiltering.IDataGridFilteringModelFactory _filteringModelFactory;
        private Avalonia.Controls.DataGridFiltering.IDataGridFilteringAdapterFactory _filteringAdapterFactory;
        private Avalonia.Controls.DataGridFiltering.IFilteringModelInteraction _filteringModelInteraction;
        private Avalonia.Controls.DataGridSearching.ISearchModel _searchModel;
        private Avalonia.Controls.DataGridSearching.DataGridSearchAdapter _searchAdapter;
        private Avalonia.Controls.DataGridSearching.IDataGridSearchModelFactory _searchModelFactory;
        private Avalonia.Controls.DataGridSearching.IDataGridSearchAdapterFactory _searchAdapterFactory;
        private DataGridFastPathOptions _fastPathOptions;
        private Avalonia.Controls.DataGridConditionalFormatting.IConditionalFormattingModel _conditionalFormattingModel;
        private Avalonia.Controls.DataGridConditionalFormatting.DataGridConditionalFormattingAdapter _conditionalFormattingAdapter;
        private Avalonia.Controls.DataGridConditionalFormatting.IDataGridConditionalFormattingModelFactory _conditionalFormattingModelFactory;
        private Avalonia.Controls.DataGridConditionalFormatting.IDataGridConditionalFormattingAdapterFactory _conditionalFormattingAdapterFactory;
        private Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel _formulaModel;
        private Avalonia.Controls.DataGridFilling.IDataGridFillModel _fillModel;
        private Avalonia.Controls.DataGridFilling.IDataGridFillModelFactory _fillModelFactory;
        private Avalonia.Controls.DataGridInteractions.IDataGridRangeInteractionModel _rangeInteractionModel;
        private Avalonia.Controls.DataGridInteractions.IDataGridRangeInteractionModelFactory _rangeInteractionModelFactory;
        private Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModel _clipboardImportModel;
        private Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModelFactory _clipboardImportModelFactory;
        private Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModel _editingInteractionModel;
        private Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModelFactory _editingInteractionModelFactory;
        private readonly Dictionary<SearchCellKey, SearchResult> _searchResultsMap = new();
        private readonly HashSet<int> _searchRowMatches = new();
        private SearchCellKey? _currentSearchCell;
        private Avalonia.Controls.DataGridHierarchical.IHierarchicalModel _hierarchicalModel;
        private Avalonia.Controls.DataGridHierarchical.DataGridHierarchicalAdapter _hierarchicalAdapter;
        private Avalonia.Controls.DataGridHierarchical.IDataGridHierarchicalModelFactory _hierarchicalModelFactory;
        private Avalonia.Controls.DataGridHierarchical.IDataGridHierarchicalAdapterFactory _hierarchicalAdapterFactory;
        private bool _hierarchicalRowsEnabled;
        private int _hierarchicalRefreshSuppressionCount;
        private bool _pendingHierarchicalRefresh;
        private HierarchicalAnchorHint? _pendingHierarchicalAnchorHint;
        private double? _pendingHierarchicalScrollOffset;
        private bool _pendingHierarchicalIndentationRefresh;
        private bool _pendingGroupingIndentationRefresh;
        private bool _groupingIndentationRefreshQueued;
        private bool _pendingGroupingIndentationReset;
        private IEnumerable _hierarchicalItemsSource;
        private bool _ownsHierarchicalItemsSource;
        private IDataGridRowDropHandler _rowDropHandler;
        private IDataGridRowDragDropController _rowDragDropController;
        private IDataGridRowDragDropControllerFactory _rowDragDropControllerFactory;
        private DataGridRowDragDropOptions _rowDragDropOptions;
#nullable enable
        private DataGridRowDragSession? _activeRowDragSession;
#nullable restore
        private IList<DataGridColumn> _boundColumns;
        private IList<DataGridColumn> _boundColumnsList;
        private bool _pendingBoundColumnsApply;
        private INotifyCollectionChanged _boundColumnsNotifications;
        private bool _syncingBoundColumns;
        private bool _syncingInternalColumns;
        private bool _twoWayColumnsAvailable;
        private int? _boundColumnsThreadId;
        private IList<DataGridColumnDefinition> _columnDefinitionsSource;
        private INotifyCollectionChanged _columnDefinitionsNotifications;
        private bool _syncingColumnDefinitions;
        private bool _pendingColumnDefinitionsApply;
        private readonly Dictionary<DataGridColumnDefinition, DataGridColumn> _columnDefinitionMap = new();
        private readonly HashSet<DataGridColumn> _definitionColumns = new();
        private int? _columnDefinitionsThreadId;

        // Nth row of rows 0..N that make up the RowHeightEstimate
        private int _lastEstimatedRow;
        private List<DataGridRow> _loadedRows;

        // prevents reentry into the VerticalScroll event handler
        private int? _mouseOverRowIndex;    // -1 is used for the 'new row'
        private Point? _lastPointerPosition;
        private Visual? _lastPointerActivityVisual;
        private bool _pendingPointerOverRefresh;
        private double[] _rowGroupHeightsByLevel;
        private double _rowHeaderDesiredWidth;
        private Size? _rowsPresenterAvailableSize;
        private bool _scrollingByHeight;
        private IndexToValueTable<bool> _showDetailsTable;
        private DataGridSelectedItemsCollection _selectedItems;
        private IList _selectedItemsBinding;
        private int _columnHeaderAnchorIndex = -1;
        private int _rowHeaderAnchorIndex = -1;
        private INotifyCollectionChanged _selectedItemsBindingNotifications;
        private IList<DataGridCellInfo> _selectedCellsBinding;
        private INotifyCollectionChanged _selectedCellsBindingNotifications;
        private ISelectionModel _selectionModel;
        private bool _selectionModelExplicitlySet;
        private DataGridSelectionModelAdapter _selectionModelAdapter;
        private ISelectionModel _selectionModelProxy;
        private DataGridSelection.DataGridPagedSelectionSource _pagedSelectionSource;
        private DataGridCollectionView _pagedSelectionSourceView;
        private List<object> _selectionModelSnapshot;
        private List<object> _filteringSelectionSnapshot;
        private DataGridSelectionMode? _detachedSelectionMode;
        private bool? _detachedSelectionModelSingleSelect;
        private bool _detachedSelectionChanged;
        private bool _columnsChangedWhileDetached;
        private DetachedSelectionMonitor _detachedSelectionMonitor;
        private IReadOnlyList<object> _pendingHierarchicalSelectionSnapshot;
        private IReadOnlyList<int> _pendingHierarchicalSelectionIndexes;
        private bool _suppressSelectionSnapshotUpdates;
        private bool _syncingSelectionModel;
        private bool _suppressSelectionUpdatesFromRows;
        internal bool IsSelectionUpdateFromRowSuppressed => _suppressSelectionUpdatesFromRows;
        private bool _syncingSelectedItems;
        private bool _syncingSelectedCells;
        private readonly Dictionary<CellRowKey, HashSet<int>> _selectedCells = new();
        private bool _trackSelectedCellsByItem;
        private bool _selectedCellColumnsStale;
        private readonly DataGridSelectedCellsCollection _selectedCellsView = new();
        private IList<DataGridColumn> _selectedColumnsBinding;
        private INotifyCollectionChanged _selectedColumnsBindingNotifications;
        private bool _syncingSelectedColumns;
        private readonly Dictionary<int, int> _selectedColumnCounts = new();
        private readonly HashSet<int> _selectedColumnIndices = new();
        private readonly HashSet<CellRowKey> _selectedRowHeaderIndices = new();
        private readonly HashSet<int> _selectedColumnHeaderIndices = new();
        private readonly DataGridSelectedColumnsCollection _selectedColumnsView = new();
        private DataGridCellCoordinates _cellAnchor = new DataGridCellCoordinates(-1, -1);
        private int _preferredSelectionIndex = -1;
        private IDataGridSelectionModelFactory _selectionModelFactory;
        private bool _autoScrollPending;
        private int _autoScrollRequestToken;
        private bool _autoExpandingSelection;
        private bool _externalSubscriptionsDetached;
        // Defer rows presenter cleanup to avoid visual-tree mutations during detach.
        private bool _deferRecycledChildrenRemoval;
        private bool _recycledChildrenCleanupPending;
        private bool _hasRowGroupSpacerCellTheme;
        private bool _isCellMergingActive;
        private int _recycledChildrenCleanupToken;

        // An approximation of the sum of the heights in pixels of the scrolling rows preceding
        // the first displayed scrolling row.  Since the scrolled off rows are discarded, the grid
        // does not know their actual height. The heights used for the approximation are the ones
        // set as the rows were scrolled off.
        private double _verticalOffset;
        private int _suppressVerticalOffsetAdjustments;

        /// <summary>
        /// Identifies the <see cref="HorizontalScroll"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridScrollEventArgs> HorizontalScrollEvent =
            RoutedEvent.Register<DataGrid, DataGridScrollEventArgs>(nameof(HorizontalScroll), RoutingStrategies.Bubble);

        /// <summary>
        /// Identifies the <see cref="VerticalScroll"/> routed event.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        static readonly RoutedEvent<DataGridScrollEventArgs> VerticalScrollEvent =
            RoutedEvent.Register<DataGrid, DataGridScrollEventArgs>(nameof(VerticalScroll), RoutingStrategies.Bubble);

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridScrollEventArgs> HorizontalScroll
        {
            add => AddHandler(HorizontalScrollEvent, value);
            remove => RemoveHandler(HorizontalScrollEvent, value);
        }

#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridScrollEventArgs> VerticalScroll
        {
            add => AddHandler(VerticalScrollEvent, value);
            remove => RemoveHandler(VerticalScrollEvent, value);
        }

        /// <summary>
        /// Raises the <see cref="HorizontalScroll"/> event.
        /// </summary>
        /// <param name="e">Scroll event data.</param>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void OnHorizontalScroll(DataGridScrollEventArgs e)
        {
            e.RoutedEvent ??= HorizontalScrollEvent;
            e.Source ??= this;
            RaiseEvent(e);
        }

        /// <summary>
        /// Raises the <see cref="VerticalScroll"/> event.
        /// </summary>
        /// <param name="e">Scroll event data.</param>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual void OnVerticalScroll(DataGridScrollEventArgs e)
        {
            e.RoutedEvent ??= VerticalScrollEvent;
            e.Source ??= this;
            RaiseEvent(e);
        }

        static DataGrid()
        {
            AffectsMeasure<DataGrid>(
                ColumnHeaderHeightProperty,
                HorizontalScrollBarVisibilityProperty,
                VerticalScrollBarVisibilityProperty);

            ItemsSourceProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnItemsSourcePropertyChanged(e));
            CanUserResizeColumnsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCanUserResizeColumnsChanged(e));
            ColumnWidthProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnWidthChanged(e));
            ColumnWidthSharingScopeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnWidthSharingScopeChanged(e));
            VisualLayoutModeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnVisualLayoutModeChanged(e));
            CellThemeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.RefreshVirtualCellBackendIfEligibilityChanged());
            FrozenColumnCountProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnFrozenColumnCountChanged(e));
            FrozenColumnCountRightProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnFrozenColumnCountRightChanged(e));
            GridLinesVisibilityProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnGridLinesVisibilityChanged(e));
            HeadersVisibilityProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnHeadersVisibilityChanged(e));
            HorizontalGridLinesBrushProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnHorizontalGridLinesBrushChanged(e));
            IsReadOnlyProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnIsReadOnlyChanged(e));
            MaxColumnWidthProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnMaxColumnWidthChanged(e));
            MinColumnWidthProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnMinColumnWidthChanged(e));
            CanUserAddRowsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCanUserAddRowsChanged(e));
            CanUserDeleteRowsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCanUserDeleteRowsChanged(e));
            RowHeightProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowHeightChanged(e));
            RowHeaderWidthProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowHeaderWidthChanged(e));
            ShowRowNumbersProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnShowRowNumbersChanged(e));
            SelectionModeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnSelectionModeChanged(e));
            SelectionUnitProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnSelectionUnitChanged(e));
            TrackSelectedCellsByItemProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnTrackSelectedCellsByItemChanged(e));
            VerticalGridLinesBrushProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnVerticalGridLinesBrushChanged(e));
            SelectedIndexProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnSelectedIndexChanged(e));
            SelectedItemProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnSelectedItemChanged(e));
            AutoScrollToSelectedItemProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnAutoScrollToSelectedItemChanged(e));
            AutoExpandSelectedItemProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnAutoExpandSelectedItemChanged(e));
            IsEnabledProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.DataGrid_IsEnabledChanged(e));
            Visual.IsVisibleProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnIsVisibleChanged(e));
            AreRowGroupHeadersFrozenProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnAreRowGroupHeadersFrozenChanged(e));
            RowGroupSublevelIndentProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowGroupSublevelIndentChanged(e));
            RowGroupSpacerCellThemeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowGroupSpacerCellThemeChanged(e));
            CellMergeModeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCellMergeModeChanged(e));
            CellMergeDirectionProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCellMergeDirectionChanged(e));
            CellMergeComparerProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCellMergeComparerChanged(e));
            RowDetailsTemplateProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowDetailsTemplateChanged(e));
            RowDetailsVisibilityModeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowDetailsVisibilityModeChanged(e));
            AutoGenerateColumnsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnAutoGenerateColumnsChanged(e));
            RowHeightEstimatorProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowHeightEstimatorChanged(e));
            ColumnHeaderThemeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnHeaderThemeChanged(e));
            ColumnHeaderContextMenuProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnHeaderContextMenuChanged(e));
            ColumnsSynchronizationModeProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnsSynchronizationModeChanged(e));
            ColumnsSourceResetBehaviorProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnsSourceResetBehaviorChanged(e));
            AutoGeneratedColumnsPlacementProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnAutoGeneratedColumnsPlacementChanged(e));
            ColumnsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnsPropertyChanged(e));
            ColumnDefinitionsSourceProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnDefinitionsSourceChanged(e));
            ColumnDisplayIndexChangedEvent.AddClassHandler<DataGrid>((x, e) => x.OnColumnDisplayIndexChangedBinding(e));
            CanUserReorderColumnsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCanUserReorderColumnsChanged(e));
            CanUserReorderRowsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnCanUserReorderRowsChanged(e));
            ColumnDragHandleProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnDragHandleChanged(e));
            ColumnDragHandleVisibleProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnColumnDragHandleVisibleChanged(e));
            RowDragHandleProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowDragHandleChanged(e));
            RowDragHandleVisibleProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowDragHandleVisibleChanged(e));
            RowDropHandlerProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowDropHandlerChanged(e));
            RowDragDropControllerFactoryProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowDragDropControllerFactoryChanged(e));
            RowDragDropOptionsProperty.Changed.AddClassHandler<DataGrid>((x, e) => x.OnRowDragDropOptionsChanged(e));

            FocusableProperty.OverrideDefaultValue<DataGrid>(true);

            if (DataGridReflectionFeature.IsEnabled)
            {
                DataGridTypeDescriptorPlugin.EnsureRegistered();
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="T:Avalonia.Controls.DataGrid" /> class.
        /// </summary>
        public DataGrid()
        {
            Volatile.Write(ref _ownerThreadId, Environment.CurrentManagedThreadId);
            //TODO: Check if override works
            GotFocus += DataGrid_GotFocus;
            LostFocus += DataGrid_LostFocus;
            AddHandler(InputElement.PointerMovedEvent, DataGrid_PointerActivity, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerPressedEvent, DataGrid_PointerActivity, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerReleasedEvent, DataGrid_PointerActivity, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerExitedEvent, DataGrid_PointerExited, handledEventsToo: true);
            AddHandler(InputElement.PointerMovedEvent, DataGrid_DragSelectionPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerReleasedEvent, DataGrid_DragSelectionPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerCaptureLostEvent, DataGrid_DragSelectionPointerCaptureLost, handledEventsToo: true);
            AddHandler(InputElement.PointerPressedEvent, DataGrid_FillHandlePointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerMovedEvent, DataGrid_FillHandlePointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerReleasedEvent, DataGrid_FillHandlePointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(InputElement.PointerCaptureLostEvent, DataGrid_FillHandlePointerCaptureLost, RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(DataGridColumnHeader.HeaderPointerPressedEvent, DataGrid_ColumnHeaderPointerPressed, handledEventsToo: true);
            AddHandler(InputElement.LostFocusEvent, DataGrid_DescendantLostFocus, RoutingStrategies.Bubble, handledEventsToo: true);

            _loadedRows = new List<DataGridRow>();
            _lostFocusActions = new Queue<Action>();
            _selectedItems = new DataGridSelectedItemsCollection(this);
            _selectedItems.CollectionChanged += OnSelectedItemsCollectionChanged;
            _selectedCellsView.CollectionChanged += OnSelectedCellsCollectionChanged;
            _selectedColumnsView.CollectionChanged += OnSelectedColumnsCollectionChanged;
            RowGroupHeadersTable = new IndexToValueTable<DataGridRowGroupInfo>();
            RowGroupFootersTable = new IndexToValueTable<DataGridRowGroupInfo>();
            _bindingValidationErrors = new List<Exception>();

            DisplayData = new DataGridDisplayData(this);
            ColumnsInternal = CreateColumnsInstance();
            ColumnsInternal.CollectionChanged += ColumnsInternal_CollectionChanged;

            RowHeightEstimate = DATAGRID_defaultRowHeight;
            RowDetailsHeightEstimate = 0;
            _rowHeaderDesiredWidth = 0;

            DataConnection = new DataGridDataConnection(this);
            _showDetailsTable = new IndexToValueTable<bool>();
            _collapsedSlotsTable = new IndexToValueTable<bool>();
            _rowDragDropOptions = new DataGridRowDragDropOptions();
            _rowDropHandler = new DataGridRowReorderHandler();
            _scrollStateManager = new ScrollStateManager(this);

            SetSortingModel(CreateSortingModel(), initializing: true);
            SetFilteringModel(CreateFilteringModel(), initializing: true);
            SetSearchModel(CreateSearchModel(), initializing: true);
            SetConditionalFormattingModel(CreateConditionalFormattingModel(), initializing: true);
            SetFormulaModel(CreateFormulaModel(), initializing: true);
            SetFillModel(CreateFillModel());
            SetRangeInteractionModel(CreateRangeInteractionModel());
            SetClipboardImportModel(CreateClipboardImportModel());
            SetEditingInteractionModel(CreateEditingInteractionModel());

            AnchorSlot = -1;
            _lastEstimatedRow = -1;
            _editingColumnIndex = -1;
            _mouseOverRowIndex = null;
            CurrentCellCoordinates = new DataGridCellCoordinates(-1, -1);

            SetSelectionModel(CreateSelectionModel(), initializing: true);

            RowGroupHeaderHeightEstimate = DATAGRID_defaultRowHeight;

            // Initialize summary service
            InitializeSummaryService();

            UpdatePseudoClasses();
        }

        private void SetValueNoCallback<T>(AvaloniaProperty<T> property, T value, BindingPriority priority = BindingPriority.LocalValue)
        {
            if (_itemsSourceMutationDeferralDepth > 0)
            {
                if (ReferenceEquals(property, SelectedItemProperty))
                {
                    _selectedItem = value;
                    return;
                }
                if (ReferenceEquals(property, SelectedIndexProperty))
                {
                    _selectedIndex = (int)(object)value;
                    return;
                }
            }

            _areHandlersSuspended = true;
            try
            {
                SetValue(property, value, priority);
            }
            finally
            {
                _areHandlersSuspended = false;
            }
        }

        internal void UpdatePseudoClasses()
        {
            PseudoClassesHelper.Set(PseudoClasses, ":empty-columns", !ColumnsInternal.GetVisibleColumns().Any());
            PseudoClassesHelper.Set(PseudoClasses, ":empty-rows", !DataConnection.Any());
            PseudoClassesHelper.Set(PseudoClasses, ":column-drag-enabled", CanUserReorderColumns);
            PseudoClassesHelper.Set(
                PseudoClasses,
                ":column-drag-handle-visible",
                CanUserReorderColumns && ColumnDragHandle == DataGridColumnDragHandle.DragHandle && ColumnDragHandleVisible);
            PseudoClassesHelper.Set(PseudoClasses, ":row-drag-enabled", CanUserReorderRows);
            var rowDragHandleVisible = CanUserReorderRows &&
                                       RowDragHandleVisible &&
                                       (RowDragHandle == DataGridDragDrop.DataGridRowDragHandle.RowHeader ||
                                        RowDragHandle == DataGridDragDrop.DataGridRowDragHandle.RowHeaderAndRow);
            PseudoClassesHelper.Set(PseudoClasses, ":row-drag-handle-visible", rowDragHandleVisible);
            PseudoClassesHelper.Set(PseudoClasses, ":summary-top", _totalSummaryPosition == DataGridSummaryRowPosition.Top);
            PseudoClassesHelper.Set(PseudoClasses, ":summary-bottom", _totalSummaryPosition == DataGridSummaryRowPosition.Bottom);
        }

        private void OnCanUserAddRowsChanged(AvaloniaPropertyChangedEventArgs e)
        {
            if (_areHandlersSuspended)
            {
                return;
            }

            RefreshRowsAndColumns(clearRows: false);
            UpdatePseudoClasses();
        }

        private void OnCanUserDeleteRowsChanged(AvaloniaPropertyChangedEventArgs e)
        {
            if (_areHandlersSuspended)
            {
                return;
            }

            UpdatePseudoClasses();
        }

        /// <summary>
        /// Gets or sets the bound columns source (IList + INotifyCollectionChanged enables TwoWay sync).
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IList<DataGridColumn> Columns
        {
            get => _boundColumns ?? ColumnsInternal;
            set => SetColumnsBindingValue(value);
        }

        /// <summary>
        /// Gets or sets the bound column definitions source. Definitions may be shared by multiple grids;
        /// each grid materializes its own column instances. IList + INotifyCollectionChanged enables live updates.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IList<DataGridColumnDefinition> ColumnDefinitionsSource
        {
            get => _columnDefinitionsSource;
            set => SetColumnDefinitionsSource(value);
        }

        /// <summary>
        /// Gets the columns collection used for inline or programmatic column definitions.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IReadOnlyList<DataGridColumn> ColumnDefinitions => ColumnsInternal;

        /// <summary>
        /// Gets a list that contains the data items corresponding to the selected rows.
        /// </summary>
        public IList SelectedItems
        {
            get
            {
                if (UseCachedSelectedItemsDuringSourceMutation)
                {
                    return _selectedItems;
                }

                if (_selectedItemsBinding != null)
                {
                    return _selectedItemsBinding;
                }

                if (_selectionModelAdapter != null)
                {
                    return _selectionModelAdapter.SelectedItemsView;
                }

                return _selectedItems;
            }
            set => SetSelectedItemsCollection(value);
        }

        /// <summary>
        /// Gets or sets the collection of selected cells.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IList<DataGridCellInfo> SelectedCells
        {
            get
            {
                if (_selectedCellsBinding != null)
                {
                    return _selectedCellsBinding;
                }

                return _selectedCellsView;
            }
            set => SetSelectedCellsCollection(value);
        }

        /// <summary>
        /// Raised when the set of selected cells changes.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridSelectedCellsChangedEventArgs> SelectedCellsChanged;

        /// <summary>
        /// Gets or sets the collection of selected columns.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IList<DataGridColumn> SelectedColumns
        {
            get
            {
                if (_selectedColumnsBinding != null)
                {
                    return _selectedColumnsBinding;
                }

                return _selectedColumnsView;
            }
            set => SetSelectedColumnsCollection(value);
        }

        /// <summary>
        /// Raised when the set of selected columns changes.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        event EventHandler<DataGridSelectedColumnsChangedEventArgs> SelectedColumnsChanged;

        /// <summary>
        /// Gets or sets the selection model that drives row selection.
        /// </summary>
        public ISelectionModel Selection
        {
            get => _selectionModelProxy ?? _selectionModel;
            set => SetSelectionModel(value);
        }

        internal DataGridColumnCollection ColumnsInternal
        {
            get;
        }

        internal double ActualRowHeaderWidth
        {
            get
            {
                if (!AreRowHeadersVisible)
                {
                    return 0;
                }
                else
                {
                    return !double.IsNaN(RowHeaderWidth) ? RowHeaderWidth : RowHeadersDesiredWidth;
                }
            }
        }

        internal double ActualRowsPresenterHeight
        {
            get
            {
                if (_rowsPresenter != null)
                {
                    var arrangedHeight = _rowsPresenter.LastArrangeHeight;
                    if (!double.IsNaN(arrangedHeight) && arrangedHeight > 0)
                    {
                        return arrangedHeight;
                    }

                    return _rowsPresenter.Bounds.Height;
                }
                return 0;
            }
        }

        internal bool AreColumnHeadersVisible
        {
            get
            {
                return (HeadersVisibility & DataGridHeadersVisibility.Column) == DataGridHeadersVisibility.Column;
            }
        }

        internal bool AreRowHeadersVisible
        {
            get
            {
                return (HeadersVisibility & DataGridHeadersVisibility.Row) == DataGridHeadersVisibility.Row;
            }
        }

        /// <summary>
        /// Indicates whether or not at least one auto-sizing column is waiting for all the rows
        /// to be measured before its final width is determined.
        /// </summary>
        internal bool AutoSizingColumns
        {
            get
            {
                return _autoSizingColumns;
            }
            set
            {
                if (_autoSizingColumns && !value && ColumnsInternal != null)
                {
                    double adjustment = CellsWidth - ColumnsInternal.VisibleEdgedColumnsWidth;
                    AdjustColumnWidths(0, adjustment, false);
                    foreach (DataGridColumn column in ColumnsInternal.GetVisibleColumns())
                    {
                        column.IsInitialDesiredWidthDetermined = true;
                    }
                    ColumnsInternal.EnsureVisibleEdgedColumnsWidth();
                    ComputeScrollBarsLayout();
                    InvalidateColumnHeadersMeasure();
                    InvalidateRowsMeasure(true);
                }
                _autoSizingColumns = value;
            }
        }

        internal double AvailableSlotElementRoom
        {
            get;
            set;
        }

        internal double CellsEstimatedHeight
        {
            get
            {
                if (!IsAttachedToVisualTree || !IsVisible)
                {
                    return 0;
                }

                var presenterHeight = ActualRowsPresenterHeight;
                if (RowsPresenterAvailableSize is { } measuredSize)
                {
                    if (double.IsPositiveInfinity(measuredSize.Height))
                    {
                        return double.PositiveInfinity;
                    }

                    if (!double.IsNaN(measuredSize.Height) && !double.IsInfinity(measuredSize.Height))
                    {
                        var measuredHeight = Math.Max(0, measuredSize.Height);
                        if (MathUtilities.GreaterThan(presenterHeight, 0) &&
                            MathUtilities.LessThan(presenterHeight, measuredHeight))
                        {
                            if (!IsArrangeValid || (_rowsPresenter != null && !_rowsPresenter.IsArrangeValid))
                            {
                                return measuredHeight;
                            }

                            var threshold = Math.Max(RowHeightEstimate, 1);
                            if (VisualRoot is TopLevel rootLevel &&
                                !double.IsNaN(rootLevel.Height) &&
                                rootLevel.Height > 0 &&
                                Math.Abs(rootLevel.Height - rootLevel.Bounds.Height) > threshold &&
                                Math.Abs(Bounds.Height - rootLevel.Bounds.Height) <= threshold)
                            {
                                return measuredHeight;
                            }

                            return presenterHeight;
                        }

                        return measuredHeight;
                    }
                }

                if (MathUtilities.GreaterThan(presenterHeight, 0))
                {
                    return presenterHeight;
                }

                if (_scrollStateManager.PendingRestore)
                {
                    var gridHeight = Bounds.Height;
                    if (MathUtilities.GreaterThan(gridHeight, 0))
                    {
                        var headerHeight = 0.0;
                        if (AreColumnHeadersVisible)
                        {
                            if (_columnHeadersPresenter != null)
                            {
                                headerHeight = _columnHeadersPresenter.Bounds.Height;
                            }
                            else if (!double.IsNaN(ColumnHeaderHeight))
                            {
                                headerHeight = ColumnHeaderHeight;
                            }
                        }

                        return Math.Max(0, gridHeight - headerHeight);
                    }
                }

                return 0;
            }
        }

        // Width currently available for cells this value is smaller.  This width is reduced by the existence of RowHeaders
        // or a vertical scrollbar.  Layout is asynchronous so changes to the RowHeaders or the vertical scrollbar are
        // not reflected immediately
        internal double CellsWidth
        {
            get
            {
                double rowsWidth = double.PositiveInfinity;
                if (RowsPresenterAvailableSize.HasValue)
                {
                    rowsWidth = Math.Max(0, RowsPresenterAvailableSize.Value.Width - ActualRowHeaderWidth);
                }
                return double.IsPositiveInfinity(rowsWidth) ? ColumnsInternal.VisibleEdgedColumnsWidth : rowsWidth;
            }
        }

        internal DataGridColumnHeadersPresenter ColumnHeaders => _columnHeadersPresenter;

        internal List<DataGridColumn> ColumnsItemsInternal => ColumnsInternal.ItemsInternal;

        internal DataGridDataConnection DataConnection
        {
            get;
            private set;
        }

        internal DataGridDisplayData DisplayData
        {
            get;
            private set;
        }

        internal double FirstDisplayedScrollingColumnHiddenWidth => _negHorizontalOffset;

        // When the RowsPresenter's width increases, the HorizontalOffset will be incorrect until
        // the scrollbar's layout is recalculated, which doesn't occur until after the cells are measured.
        // This property exists to account for this scenario, and avoid collapsing the incorrect cells.
        internal double HorizontalAdjustment
        {
            get;
            private set;
        }

        internal static double HorizontalGridLinesThickness => DATAGRID_horizontalGridLinesThickness;

        /// <summary>
        /// Gets the current horizontal scroll offset in device-independent pixels.
        /// </summary>
        public double HorizontalOffset
        {
            get
            {
                return _horizontalOffset;
            }
            internal set
            {
                if (value < 0)
                {
                    value = 0;
                }
                double widthNotVisible = Math.Max(0, ColumnsInternal.VisibleEdgedColumnsWidth - CellsWidth);
                if (value > widthNotVisible)
                {
                    value = widthNotVisible;
                }
                if (value == _horizontalOffset)
                {
                    return;
                }

                SyncHorizontalScrollBarValue(value);
                _horizontalOffset = value;

                DisplayData.FirstDisplayedScrollingCol = ComputeFirstVisibleScrollingColumn();
                // update the lastTotallyDisplayedScrollingCol
                ComputeDisplayedColumns();
            }
        }

        internal IndexToValueTable<DataGridRowGroupInfo> RowGroupHeadersTable
        {
            get;
            private set;
        }

        internal IndexToValueTable<DataGridRowGroupInfo> RowGroupFootersTable
        {
            get;
            private set;
        }

        internal bool LoadingOrUnloadingRow
        {
            get;
            private set;
        }

        internal bool InDisplayIndexAdjustments
        {
            get;
            set;
        }

        internal int? MouseOverRowIndex
        {
            get
            {
                return _mouseOverRowIndex;
            }
            set
            {
                if (_mouseOverRowIndex != value)
                {
                    DataGridRow oldMouseOverRow = null;
                    if (_mouseOverRowIndex.HasValue)
                    {
                        oldMouseOverRow = GetDisplayedRowForIndex(_mouseOverRowIndex.Value);
                    }

                    _mouseOverRowIndex = value;

                    // State for the old row needs to be applied after setting the new value
                    if (oldMouseOverRow != null)
                    {
                        oldMouseOverRow.ApplyState();
                    }

                    if (_mouseOverRowIndex.HasValue)
                    {
                        DataGridRow newMouseOverRow = GetDisplayedRowForIndex(_mouseOverRowIndex.Value);
                        newMouseOverRow?.ApplyState();
                    }
                }
            }
        }

        private void DataGrid_PointerActivity(object? sender, PointerEventArgs e)
        {
            if (e.Handled)
            {
                return;
            }

            _lastPointerActivityVisual = e.Source as Visual;
            _lastPointerPosition = e.GetPosition(this);
        }

        private void DataGrid_PointerExited(object? sender, PointerEventArgs e)
        {
            if (VisualRoot is IInputRoot inputRoot && inputRoot.PointerOverElement is Visual visual)
            {
                for (var current = visual; current != null; current = current.VisualParent)
                {
                    if (ReferenceEquals(current, this))
                    {
                        _lastPointerActivityVisual = visual;
                        _lastPointerPosition = e.GetPosition(this);
                        RequestPointerOverRefresh();
                        return;
                    }
                }
            }

            _lastPointerActivityVisual = null;
            _lastPointerPosition = null;
            RequestPointerOverRefresh();
        }

        private void RequestPointerOverRefresh()
        {
            if (_pendingPointerOverRefresh)
            {
                return;
            }

            if (_lastPointerPosition == null && _mouseOverRowIndex == null)
            {
                return;
            }

            _pendingPointerOverRefresh = true;
            LayoutUpdated += DataGrid_LayoutUpdatedPointerOverRefresh;
            Dispatcher.UIThread.Post(() =>
            {
                if (!_pendingPointerOverRefresh)
                {
                    return;
                }

                LayoutUpdated -= DataGrid_LayoutUpdatedPointerOverRefresh;
                _pendingPointerOverRefresh = false;
                RefreshPointerOverRow();
            }, DispatcherPriority.Background);
        }

        internal void RequestPointerOverRefreshFromRow()
        {
            RequestPointerOverRefresh();
        }

        internal void ClearPointerOverRowForRecycle(DataGridRow row)
        {
            if (_mouseOverRowIndex != row.Index)
            {
                return;
            }

            MouseOverRowIndex = null;
            RequestPointerOverRefresh();
        }

        private void RequestHierarchicalIndentationRefresh()
        {
            if (_pendingHierarchicalIndentationRefresh)
            {
                return;
            }

            if (!_hierarchicalRowsEnabled || DisplayData == null)
            {
                return;
            }

            _pendingHierarchicalIndentationRefresh = true;
            LayoutUpdated += DataGrid_LayoutUpdatedHierarchicalIndentationRefresh;
            Dispatcher.UIThread.Post(() =>
            {
                if (!_pendingHierarchicalIndentationRefresh)
                {
                    return;
                }

                LayoutUpdated -= DataGrid_LayoutUpdatedHierarchicalIndentationRefresh;
                _pendingHierarchicalIndentationRefresh = false;
                RefreshHierarchicalIndentation();
            }, DispatcherPriority.Background);
        }

        private void RequestGroupingIndentationRefresh()
        {
            if (_pendingGroupingIndentationRefresh)
            {
                _groupingIndentationRefreshQueued = true;
                return;
            }

            if (DisplayData == null)
            {
                return;
            }

            _pendingGroupingIndentationRefresh = true;
            LayoutUpdated += DataGrid_LayoutUpdatedGroupingIndentationRefresh;

            if (DisplayData.FirstScrollingSlot < 0 || DisplayData.LastScrollingSlot < 0)
            {
                return;
            }

            Dispatcher.UIThread.Post(() =>
            {
                if (!_pendingGroupingIndentationRefresh)
                {
                    return;
                }

                LayoutUpdated -= DataGrid_LayoutUpdatedGroupingIndentationRefresh;
                CompleteGroupingIndentationRefresh();
            }, DispatcherPriority.Background);
        }

        private void DataGrid_LayoutUpdatedHierarchicalIndentationRefresh(object? sender, EventArgs e)
        {
            LayoutUpdated -= DataGrid_LayoutUpdatedHierarchicalIndentationRefresh;
            if (!_pendingHierarchicalIndentationRefresh)
            {
                return;
            }

            _pendingHierarchicalIndentationRefresh = false;
            RefreshHierarchicalIndentation();
        }

        private void DataGrid_LayoutUpdatedGroupingIndentationRefresh(object? sender, EventArgs e)
        {
            LayoutUpdated -= DataGrid_LayoutUpdatedGroupingIndentationRefresh;
            if (!_pendingGroupingIndentationRefresh)
            {
                return;
            }

            CompleteGroupingIndentationRefresh();
        }

        private void CompleteGroupingIndentationRefresh()
        {
            _pendingGroupingIndentationRefresh = false;
            UpdateGroupingIndentation();

            if (_groupingIndentationRefreshQueued)
            {
                _groupingIndentationRefreshQueued = false;
                RequestGroupingIndentationRefresh();
            }
        }

        private void DataGrid_LayoutUpdatedPointerOverRefresh(object? sender, EventArgs e)
        {
            LayoutUpdated -= DataGrid_LayoutUpdatedPointerOverRefresh;
            if (!_pendingPointerOverRefresh)
            {
                return;
            }

            _pendingPointerOverRefresh = false;
            RefreshPointerOverRow();
        }

        private void RefreshPointerOverRow()
        {
            int? newRowIndex = null;
            var isPointerOverGrid = IsPointerOverSelfOrDescendant();
            var isPointerOverGroupSlot =
                IsPointerOverGroupHeaderOrFooter() ||
                IsVisualInGroupHeaderOrFooter(_lastPointerActivityVisual) ||
                (_lastPointerPosition != null && IsPointOverGroupHeaderOrFooter(_lastPointerPosition.Value));
            if (isPointerOverGrid && isPointerOverGroupSlot)
            {
                newRowIndex = null;
            }
            else if (isPointerOverGrid && DisplayData.FirstScrollingSlot < 0 && _mouseOverRowIndex.HasValue && SlotCount > 0)
            {
                newRowIndex = _mouseOverRowIndex;
            }
            else if (isPointerOverGrid && _lastPointerPosition != null)
            {
                if (TryGetRowFromPoint(_lastPointerPosition.Value, out var row))
                {
                    newRowIndex = row.Index;
                }
                else if (_mouseOverRowIndex.HasValue &&
                    IsPointWithinDisplayedRows(_lastPointerPosition.Value) &&
                    !isPointerOverGroupSlot &&
                    !IsPointOverGroupHeaderOrFooter(_lastPointerPosition.Value))
                {
                    newRowIndex = _mouseOverRowIndex;
                }
            }
            else if (isPointerOverGrid && _mouseOverRowIndex.HasValue && DisplayData.FirstScrollingSlot >= 0)
            {
                newRowIndex = _mouseOverRowIndex;
            }

            if (_mouseOverRowIndex != newRowIndex)
            {
                MouseOverRowIndex = newRowIndex;
            }

            RefreshPointerOverRowStates();
        }

        private bool IsPointerOverGroupHeaderOrFooter()
        {
            if (VisualRoot is not IInputRoot inputRoot || inputRoot.PointerOverElement is not Visual visual)
            {
                return false;
            }

            return IsVisualInGroupHeaderOrFooter(visual);
        }

        private bool IsVisualInGroupHeaderOrFooter(Visual? visual)
        {
            if (visual?.VisualRoot == null)
            {
                return false;
            }

            for (var current = visual; current != null; current = current.VisualParent)
            {
                if (current is DataGridRowGroupHeader or DataGridRowGroupFooter)
                {
                    return true;
                }

                if (ReferenceEquals(current, this))
                {
                    break;
                }
            }

            return false;
        }

        private bool IsPointOverGroupHeaderOrFooter(Point point)
        {
            var visual = this.GetVisualAt(point) as Visual;
            for (var current = visual; current != null; current = current.VisualParent)
            {
                if (current is DataGridRowGroupHeader or DataGridRowGroupFooter)
                {
                    return true;
                }

                if (ReferenceEquals(current, this))
                {
                    break;
                }
            }

            if (_rowsPresenter == null || DisplayData == null)
            {
                return false;
            }

            var presenterPoint = this.TranslatePoint(point, _rowsPresenter) ?? point;
            foreach (var element in DisplayData.GetScrollingRows())
            {
                if (!element.IsVisible)
                {
                    continue;
                }

                if (element is not DataGridRowGroupHeader && element is not DataGridRowGroupFooter)
                {
                    continue;
                }

                if (element.Bounds.Contains(presenterPoint))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsPointerOverSelfOrDescendant()
        {
            if (IsPointerOver)
            {
                return true;
            }

            if (VisualRoot is IInputRoot inputRoot && inputRoot.PointerOverElement is Visual visual)
            {
                if (visual.VisualRoot != null)
                {
                    for (var current = visual; current != null; current = current.VisualParent)
                    {
                        if (ReferenceEquals(current, this))
                        {
                            return true;
                        }
                    }

                    return false;
                }
            }

            return _lastPointerPosition != null && Bounds.Contains(_lastPointerPosition.Value);
        }

        private bool IsPointWithinDisplayedRows(Point point)
        {
            if (_rowsPresenter == null || DisplayData.FirstScrollingSlot < 0)
            {
                return false;
            }

            var presenterPoint = this.TranslatePoint(point, _rowsPresenter);
            if (presenterPoint == null)
            {
                return false;
            }

            double minY = double.PositiveInfinity;
            double maxY = double.NegativeInfinity;
            foreach (var row in DisplayData.GetScrollingRows())
            {
                if (!row.IsVisible)
                {
                    continue;
                }

                minY = Math.Min(minY, row.Bounds.Top);
                maxY = Math.Max(maxY, row.Bounds.Bottom);
            }

            if (double.IsInfinity(minY) || double.IsInfinity(maxY))
            {
                return IsPointWithinEstimatedRows(presenterPoint.Value.Y);
            }

            var y = presenterPoint.Value.Y;
            if (y >= minY && y <= maxY)
            {
                return true;
            }

            return IsPointWithinEstimatedRows(y);
        }

        private bool IsPointWithinEstimatedRows(double y)
        {
            if (DisplayData.FirstScrollingSlot < 0 || DisplayData.LastScrollingSlot < DisplayData.FirstScrollingSlot)
            {
                return false;
            }

            var estimatedHeight = GetHeightEstimate(DisplayData.FirstScrollingSlot, DisplayData.LastScrollingSlot);
            var top = -NegVerticalOffset;
            var bottom = top + estimatedHeight;
            return y >= top && y <= bottom;
        }

        private void RefreshPointerOverRowStates()
        {
            if (_rowsPresenter == null)
            {
                return;
            }

            // ApplyState raises property changes that can add rows to the presenter,
            // so iterate over a snapshot of the children.
            foreach (var row in _rowsPresenter.Children.OfType<DataGridRow>().ToArray())
            {
                row.ApplyState();
            }
        }

        private bool TryGetRowFromPoint(Point point, out DataGridRow? row)
        {
            row = null;

            var visual = this.GetVisualAt(point);
            if (visual is Visual hit)
            {
                row = hit.GetSelfAndVisualAncestors()
                    .OfType<DataGridRow>()
                    .FirstOrDefault(r => r.OwningGrid == this && r.IsVisible);

                if (row != null)
                {
                    var rowOrigin = row.TranslatePoint(new Point(0, 0), this);
                    if (rowOrigin == null ||
                        !new Rect(rowOrigin.Value, row.Bounds.Size).Contains(point))
                    {
                        row = null;
                    }
                }
            }

            if (row == null && _rowsPresenter != null)
            {
                var presenterPoint = this.TranslatePoint(point, _rowsPresenter) ?? point;
                foreach (var candidate in _rowsPresenter.Children.OfType<DataGridRow>())
                {
                    if (!candidate.IsVisible)
                    {
                        continue;
                    }

                    if (!candidate.Bounds.Contains(presenterPoint))
                    {
                        continue;
                    }

                    row = candidate;
                    break;
                }
            }

            if (row == null ||
                row.Index < 0 ||
                ReferenceEquals(row.DataContext, DataGridCollectionView.NewItemPlaceholder))
            {
                row = null;
                return false;
            }

            return true;
        }

        private DataGridRow GetDisplayedRowForIndex(int rowIndex)
        {
            if (rowIndex < 0)
            {
                return null;
            }

            int slot = SlotFromRowIndex(rowIndex);
            if (IsSlotVisible(slot))
            {
                if (DisplayData.GetDisplayedElement(slot) is DataGridRow row)
                {
                    return row;
                }
            }

            foreach (Control element in DisplayData.GetScrollingRows())
            {
                if (element is DataGridRow row && row.Index == rowIndex)
                {
                    return row;
                }
            }

            return null;
        }

        internal double NegVerticalOffset
        {
            get;
            private set;
        }

        internal double RowHeadersDesiredWidth
        {
            get
            {
                return _rowHeaderDesiredWidth;
            }
            set
            {
                // We only auto grow
                if (_rowHeaderDesiredWidth < value)
                {
                    double oldActualRowHeaderWidth = ActualRowHeaderWidth;
                    _rowHeaderDesiredWidth = value;
                    if (oldActualRowHeaderWidth != ActualRowHeaderWidth)
                    {
                        EnsureRowHeaderWidth();
                    }
                }
            }
        }

        internal double RowGroupHeaderHeightEstimate
        {
            get;
            private set;
        }

        internal double RowHeightEstimate
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the effective row height estimator, creating the grid's own default one on first use.
        /// </summary>
        internal IDataGridRowHeightEstimator EffectiveRowHeightEstimator
        {
            get
            {
                var estimator = RowHeightEstimator;
                return ReferenceEquals(estimator, SharedDefaultRowHeightEstimator) ? CreateOwnRowHeightEstimator() : estimator;
            }
        }

        private IDataGridRowHeightEstimator CreateOwnRowHeightEstimator()
        {
            var estimator = new AdvancedRowHeightEstimator();
            SetCurrentValue(RowHeightEstimatorProperty, estimator);
            return estimator;
        }

        /// <summary>
        /// Called when the RowHeightEstimator property changes.
        /// </summary>
        private void OnRowHeightEstimatorChanged(AvaloniaPropertyChangedEventArgs e)
        {
            _scrollHeightIndexDirty = true;
            var oldEstimator = e.OldValue as IDataGridRowHeightEstimator;
            var newEstimator = e.NewValue as IDataGridRowHeightEstimator;

            if (newEstimator != null && !ReferenceEquals(newEstimator, SharedDefaultRowHeightEstimator))
            {
                // Initialize the new estimator with current state
                newEstimator.DefaultRowHeight = DATAGRID_defaultRowHeight;
                newEstimator.OnDataSourceChanged(SlotCount);
                
                // Sync current estimates
                if (RowHeightEstimate != DATAGRID_defaultRowHeight)
                {
                    // Transfer our current estimate to the new estimator if we've measured any rows
                }
            }

            // No grid uses the shared default, so replacing it changes nothing a pending restore depends on.
            if (!ReferenceEquals(oldEstimator, newEstimator) &&
                !ReferenceEquals(oldEstimator, SharedDefaultRowHeightEstimator) &&
                _scrollStateManager.PendingRestore)
            {
                _scrollStateManager.Clear();
            }

            // Force refresh of displayed rows
            InvalidateMeasure();
        }

        /// <summary>
        /// Re-applies the grid-level column header theme to realized headers that do not override it.
        /// </summary>
        private void OnColumnHeaderThemeChanged(AvaloniaPropertyChangedEventArgs e)
        {
            if (ColumnsInternal == null)
            {
                return;
            }

            foreach (var column in ColumnsInternal.GetVisibleColumns())
            {
                if (column.HeaderTheme != null || !column.HasHeaderCell)
                {
                    continue;
                }

                column.ApplyHeaderTheme(column.HeaderCell);
            }
        }

        /// <summary>
        /// Re-applies the grid-level column header context menu to realized headers that do not override it.
        /// </summary>
        private void OnColumnHeaderContextMenuChanged(AvaloniaPropertyChangedEventArgs e)
        {
            if (ColumnsInternal == null)
            {
                return;
            }

            foreach (var column in ColumnsInternal.GetVisibleColumns())
            {
                if (column.HeaderContextMenu != null || !column.HasHeaderCell)
                {
                    continue;
                }

                column.ApplyHeaderContextMenu(column.HeaderCell);
            }
        }

        /// <summary>
        /// Gets the calculated total height of all rows (actual and estimated) for scroll extent.
        /// </summary>
        internal double GetEdgedRowsHeight()
        {
            return EdgedRowsHeightCalculated;
        }

        /// <summary>
        /// Gets the current vertical scroll offset.
        /// </summary>
        internal double GetVerticalOffset()
        {
            return _verticalOffset;
        }

        /// <summary>
        /// Gets the total width of all visible frozen columns.
        /// </summary>
        internal double GetVisibleFrozenColumnsWidth()
        {
            return ColumnsInternal.GetVisibleFrozenEdgedColumnsWidth();
        }

        internal double GetVisibleFrozenColumnsWidthLeft()
        {
            return ColumnsInternal.GetVisibleFrozenLeftEdgedColumnsWidth();
        }

        internal double GetVisibleFrozenColumnsWidthRight()
        {
            return ColumnsInternal.GetVisibleFrozenRightEdgedColumnsWidth();
        }

        /// <summary>
        /// Gets the total width of all visible scrolling (non-frozen) columns.
        /// </summary>
        internal double GetVisibleScrollingColumnsWidth()
        {
            return ColumnsInternal.VisibleEdgedColumnsWidth - ColumnsInternal.GetVisibleFrozenEdgedColumnsWidth();
        }

        internal Size? RowsPresenterAvailableSize
        {
            get
            {
                return _rowsPresenterAvailableSize;
            }
            set
            {
                if (_rowsPresenterAvailableSize.HasValue && value.HasValue && value.Value.Width > RowsPresenterAvailableSize.Value.Width)
                {
                    // When the available cells width increases, the horizontal offset can be incorrect.
                    // Store away an adjustment to use during the CellsPresenter's measure, so that the
                    // ShouldDisplayCell method correctly determines if a cell will be in view.
                    //
                    //     |   h. offset   |       new available cells width          |
                    //     |-------------->|----------------------------------------->|
                    //      __________________________________________________        |
                    //     |           |           |             |            |       |
                    //     |  column0  |  column1  |   column2   |  column3   |<----->|
                    //     |           |           |             |            |  adj. |
                    //
                    double adjustment = (_horizontalOffset + value.Value.Width) - ColumnsInternal.VisibleEdgedColumnsWidth;
                    HorizontalAdjustment = Math.Min(HorizontalOffset, Math.Max(0, adjustment));
                }
                else
                {
                    HorizontalAdjustment = 0;
                }
                _rowsPresenterAvailableSize = value;
            }
        }

        internal double[] RowGroupSublevelIndents
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets the total number of slots in the grid, including data rows, row group headers, and row group footers.
        /// </summary>
        public int SlotCount
        {
            get;
            private set;
        }

        /// <summary>
        /// Indicates whether or not to use star-sizing logic.  If the DataGrid has infinite available space,
        /// then star sizing doesn't make sense.  In this case, all star columns grow to a predefined size of
        /// 10,000 pixels in order to show the developer that star columns shouldn't be used.
        /// </summary>
        internal bool UsesStarSizing
        {
            get
            {
                if (ColumnsInternal != null)
                {
                    return ColumnsInternal.VisibleStarColumnCount > 0 &&
                        (!RowsPresenterAvailableSize.HasValue || !double.IsPositiveInfinity(RowsPresenterAvailableSize.Value.Width));
                }
                return false;
            }
        }

        /// <summary>
        /// Gets the ScrollViewer used in v2 themes (when UseLogicalScrollable is true).
        /// </summary>
        /// <remarks>
        /// This ScrollViewer wraps the DataGridRowsPresenter and handles scrolling via
        /// ILogicalScrollable. Only available when using v2 theme templates.
        /// </remarks>
        internal ScrollViewer ScrollViewer => _scrollViewer;

        /// <summary>
        /// Gets the number of non-collapsed slots currently in the grid.
        /// </summary>
        public int VisibleSlotCount
        {
            get;
            internal set;
        }

        private int FirstDisplayedNonFillerColumnIndex
        {
            get
            {
                DataGridColumn column = ColumnsInternal.FirstVisibleNonFillerColumn;
                if (column != null)
                {
                    if (column.IsFrozen)
                    {
                        return column.Index;
                    }
                    else
                    {
                        if (DisplayData.FirstDisplayedScrollingCol >= column.Index)
                        {
                            return DisplayData.FirstDisplayedScrollingCol;
                        }
                        else
                        {
                            return column.Index;
                        }
                    }
                }
                return -1;
            }
        }

        /// <inheritdoc/>
        protected override void OnDataContextBeginUpdate()
        {
            base.OnDataContextBeginUpdate();

            NotifyDataContextPropertyForAllRowCells(GetAllRows(), true);
        }

        /// <inheritdoc/>
        protected override void OnDataContextEndUpdate()
        {
            base.OnDataContextEndUpdate();

            NotifyDataContextPropertyForAllRowCells(GetAllRows(), false);
        }

        /// <summary>
        /// Raises the LoadingRow event for row preparation.
        /// </summary>

        /// <summary>
        /// Raises the UnloadingRow event for row recycling.
        /// </summary>

        /// <summary>
        /// Comparator class so we can sort list by the display index
        /// </summary>
        #if !DATAGRID_INTERNAL
        public
        #else
        internal
        #endif
        class DisplayIndexComparer : IComparer<DataGridColumn>
        {
            int IComparer<DataGridColumn>.Compare(DataGridColumn x, DataGridColumn y)
            {
                return (x.DisplayIndexWithFiller < y.DisplayIndexWithFiller) ? -1 : 1;
            }
        }

        internal static DataGridCell GetOwningCell(Control element)
        {
            Debug.Assert(element != null);
            DataGridCell cell = element as DataGridCell;
            while (element != null && cell == null)
            {
                element = element.Parent as Control;
                cell = element as DataGridCell;
            }
            return cell;
        }

        internal bool IsDoubleClickRecordsClickOnCall(Control element)
        {
            if (_clickedElement == element)
            {
                _clickedElement = null;
                return true;
            }
            else
            {
                _clickedElement = element;
                return false;
            }
        }

        private static void NotifyDataContextPropertyForAllRowCells(IEnumerable<DataGridRow> rowSource, bool arg2)
        {
            foreach (DataGridRow row in rowSource)
            {
                foreach (DataGridCell cell in row.Cells)
                {
                    if (cell.Content is StyledElement cellContent)
                    {
                        DataContextProperty.Notifying?.Invoke(cellContent, arg2);
                    }
                }
            }
        }

        private bool IsColumnOutOfBounds(int columnIndex)
        {
            return columnIndex >= ColumnsItemsInternal.Count || columnIndex < 0;
        }

        private bool IsInnerCellOutOfBounds(int columnIndex, int slot)
        {
            return IsColumnOutOfBounds(columnIndex) || IsSlotOutOfBounds(slot);
        }

        private bool IsInnerCellOutOfSelectionBounds(int columnIndex, int slot)
        {
            return IsColumnOutOfBounds(columnIndex) || IsSlotOutOfSelectionBounds(slot);
        }

        private bool IsSlotOutOfBounds(int slot)
        {
            return slot >= SlotCount || slot < -1 || _collapsedSlotsTable.Contains(slot);
        }

        private bool IsSlotOutOfSelectionBounds(int slot)
        {
            if (IsGroupSlot(slot))
            {
                Debug.Assert(slot >= 0 && slot < SlotCount);
                return false;
            }
            else
            {
                int rowIndex = RowIndexFromSlot(slot);
                return rowIndex < 0 || rowIndex >= DataConnection.Count;
            }
        }

        /// <summary>
        /// Creates the default selection model for the grid. Override to supply a custom model or
        /// set <see cref="SelectionModelFactory"/> before construction completes.
        /// </summary>
        protected virtual ISelectionModel CreateSelectionModel()
        {
            return _selectionModelFactory?.Create() ?? new SelectionModel<object?>();
        }

        /// <summary>
        /// Optional factory used when creating the default selection model.
        /// </summary>
        public IDataGridSelectionModelFactory SelectionModelFactory
        {
            get => _selectionModelFactory;
            set => _selectionModelFactory = value;
        }

        /// <summary>
        /// Optional hook used to resolve an item index for reference-based selection lookups.
        /// Return a value greater than or equal to zero to use the resolved index, or a negative value to fall back
        /// to built-in lookup strategies.
        /// </summary>
        public Func<IList, object, int> ReferenceIndexResolver { get; set; }

        /// <summary>
        /// Creates the default sorting model for the grid. Override or set <see cref="SortingModelFactory"/>
        /// before construction completes to supply a custom implementation.
        /// </summary>
        protected virtual ISortingModel CreateSortingModel()
        {
            return _sortingModelFactory?.Create() ?? new SortingModel();
        }

        protected virtual Avalonia.Controls.DataGridHierarchical.IHierarchicalModel CreateHierarchicalModel()
        {
            var created = _hierarchicalModelFactory?.Create();
            if (created != null)
            {
                return created;
            }

            return new Avalonia.Controls.DataGridHierarchical.HierarchicalModel();
        }

        protected virtual Avalonia.Controls.DataGridFiltering.IFilteringModel CreateFilteringModel()
        {
            return _filteringModelFactory?.Create() ?? new Avalonia.Controls.DataGridFiltering.FilteringModel();
        }

        protected virtual ISearchModel CreateSearchModel()
        {
            return _searchModelFactory?.Create() ?? new SearchModel();
        }

        protected virtual Avalonia.Controls.DataGridConditionalFormatting.IConditionalFormattingModel CreateConditionalFormattingModel()
        {
            return _conditionalFormattingModelFactory?.Create() ?? new Avalonia.Controls.DataGridConditionalFormatting.ConditionalFormattingModel();
        }

        protected virtual Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel CreateFormulaModel()
        {
            return new Avalonia.Controls.DataGridFormulas.DataGridFormulaModel();
        }

        /// <summary>
        /// Creates the default fill model for the grid. Override or set <see cref="FillModelFactory"/>
        /// before construction completes to supply a custom implementation.
        /// </summary>
        protected virtual IDataGridFillModel CreateFillModel()
        {
            return _fillModelFactory?.Create() ?? new DataGridFillModel();
        }

        /// <summary>
        /// Creates the default range interaction model for the grid. Override or set
        /// <see cref="RangeInteractionModelFactory"/> before construction completes to supply a custom implementation.
        /// </summary>
        protected virtual IDataGridRangeInteractionModel CreateRangeInteractionModel()
        {
            return _rangeInteractionModelFactory?.Create() ?? new DataGridRangeInteractionModel();
        }

        /// <summary>
        /// Creates the default clipboard import model for the grid. Override or set
        /// <see cref="ClipboardImportModelFactory"/> before construction completes to supply a custom implementation.
        /// </summary>
        protected virtual Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModel CreateClipboardImportModel()
        {
            return _clipboardImportModelFactory?.Create() ?? new Avalonia.Controls.DataGridClipboard.DataGridClipboardImportModel();
        }

        /// <summary>
        /// Creates the default editing interaction model for the grid. Override or set
        /// <see cref="EditingInteractionModelFactory"/> before construction completes to supply a custom implementation.
        /// </summary>
        protected virtual Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModel CreateEditingInteractionModel()
        {
            return _editingInteractionModelFactory?.Create() ?? new Avalonia.Controls.DataGridEditing.DataGridEditingInteractionModel();
        }

        /// <summary>
        /// Optional factory used when creating the default sorting model.
        /// </summary>
        public IDataGridSortingModelFactory SortingModelFactory
        {
            get => _sortingModelFactory;
            set => _sortingModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default filtering model.
        /// </summary>
        public Avalonia.Controls.DataGridFiltering.IDataGridFilteringModelFactory FilteringModelFactory
        {
            get => _filteringModelFactory;
            set => _filteringModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default search model.
        /// </summary>
        public IDataGridSearchModelFactory SearchModelFactory
        {
            get => _searchModelFactory;
            set => _searchModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default conditional formatting model.
        /// </summary>
        public Avalonia.Controls.DataGridConditionalFormatting.IDataGridConditionalFormattingModelFactory ConditionalFormattingModelFactory
        {
            get => _conditionalFormattingModelFactory;
            set => _conditionalFormattingModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default fill model.
        /// </summary>
        public IDataGridFillModelFactory FillModelFactory
        {
            get => _fillModelFactory;
            set => _fillModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default range interaction model.
        /// </summary>
        public IDataGridRangeInteractionModelFactory RangeInteractionModelFactory
        {
            get => _rangeInteractionModelFactory;
            set => _rangeInteractionModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default clipboard import model.
        /// </summary>
        public Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModelFactory ClipboardImportModelFactory
        {
            get => _clipboardImportModelFactory;
            set => _clipboardImportModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default editing interaction model.
        /// </summary>
        public Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModelFactory EditingInteractionModelFactory
        {
            get => _editingInteractionModelFactory;
            set => _editingInteractionModelFactory = value;
        }

        /// <summary>
        /// Optional factory used when creating the default hierarchical model.
        /// </summary>
        public Avalonia.Controls.DataGridHierarchical.IDataGridHierarchicalModelFactory HierarchicalModelFactory
        {
            get => _hierarchicalModelFactory;
            set => _hierarchicalModelFactory = value;
        }

        /// <summary>
        /// Optional factory for creating the hierarchical adapter.
        /// </summary>
        public Avalonia.Controls.DataGridHierarchical.IDataGridHierarchicalAdapterFactory HierarchicalAdapterFactory
        {
            get => _hierarchicalAdapterFactory;
            set => _hierarchicalAdapterFactory = value;
        }

        /// <summary>
        /// Enables hierarchical row rendering through <see cref="HierarchicalModel"/>.
        /// </summary>
        public bool HierarchicalRowsEnabled
        {
            get => _hierarchicalRowsEnabled;
            set
            {
                if (_hierarchicalRowsEnabled == value)
                {
                    return;
                }

                _hierarchicalRowsEnabled = value;
                if (_hierarchicalRowsEnabled)
                {
                    EnsureHierarchicalItemsSource();
                }
                else
                {
                    DetachHierarchicalItemsSource();
                }
                UpdateSelectionProxy();
                var descriptorSnapshot = _sortingModel?.Descriptors?.ToList();
                var ownsViewSorts = _sortingModel?.OwnsViewSorts ?? true;
                RecreateSortingAdapter(descriptorSnapshot, ownsViewSorts);
            }
        }

        /// <summary>
        /// Optional factory for creating the sorting adapter. Use this to plug in a custom adapter
        /// (e.g., DynamicData/server-side sorting) without subclassing <see cref="DataGrid"/>.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IDataGridSortingAdapterFactory SortingAdapterFactory
        {
            get => _sortingAdapterFactory;
            set
            {
                if (_sortingAdapterFactory == value)
                {
                    return;
                }

                _sortingAdapterFactory = value;

                if (_sortingModel != null)
                {
                    _sortingAdapter?.Dispose();
                    _sortingAdapter = CreateSortingAdapter(_sortingModel);
                    UpdateSortingAdapterView();
                }
            }
        }

        /// <summary>
        /// Optional factory for creating the filtering adapter. Use this to plug in a custom adapter
        /// (e.g., DynamicData/server-side filtering) without subclassing <see cref="DataGrid"/>.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        Avalonia.Controls.DataGridFiltering.IDataGridFilteringAdapterFactory FilteringAdapterFactory
        {
            get => _filteringAdapterFactory;
            set
            {
                if (ReferenceEquals(_filteringAdapterFactory, value))
                {
                    return;
                }

                _filteringAdapterFactory = value;
                if (_filteringModel != null)
                {
                    _filteringAdapter?.Dispose();
                    _filteringAdapter = CreateFilteringAdapter(_filteringModel);
                    UpdateFilteringAdapterView();
                }
            }
        }

        /// <summary>
        /// Optional factory for creating the search adapter. Use this to plug in a custom adapter
        /// (e.g., DynamicData/server-side search) without subclassing <see cref="DataGrid"/>.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        IDataGridSearchAdapterFactory SearchAdapterFactory
        {
            get => _searchAdapterFactory;
            set
            {
                if (_searchAdapterFactory == value)
                {
                    return;
                }

                _searchAdapterFactory = value;

                if (_searchModel != null)
                {
                    _searchAdapter?.Dispose();
                    _searchAdapter = CreateSearchAdapter(_searchModel);
                    UpdateSearchAdapterView();
                }
            }
        }

        /// <summary>
        /// Options for enabling accessor-only fast paths in sorting, filtering, and searching.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        DataGridFastPathOptions FastPathOptions
        {
            get => _fastPathOptions;
            set
            {
                if (ReferenceEquals(_fastPathOptions, value))
                {
                    return;
                }

                if (_fastPathOptions != null)
                {
                    WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                        _fastPathOptions,
                        nameof(INotifyPropertyChanged.PropertyChanged),
                        FastPathOptions_PropertyChanged);
                }

                DataGridFastPathOptions oldValue = _fastPathOptions;
                _fastPathOptions = value;

                if (_fastPathOptions != null)
                {
                    WeakEventHandlerManager.Subscribe<DataGridFastPathOptions, PropertyChangedEventArgs, DataGrid>(
                        _fastPathOptions,
                        nameof(INotifyPropertyChanged.PropertyChanged),
                        FastPathOptions_PropertyChanged);
                }

                RefreshFastPathAdapters();
                RaisePropertyChanged(FastPathOptionsProperty, oldValue, value);
            }
        }

        /// <summary>
        /// Optional factory for creating the conditional formatting adapter. Use this to plug in a custom
        /// adapter without subclassing <see cref="DataGrid"/>.
        /// </summary>
#if !DATAGRID_INTERNAL
        public
#else
        internal
#endif
        Avalonia.Controls.DataGridConditionalFormatting.IDataGridConditionalFormattingAdapterFactory ConditionalFormattingAdapterFactory
        {
            get => _conditionalFormattingAdapterFactory;
            set
            {
                if (_conditionalFormattingAdapterFactory == value)
                {
                    return;
                }

                _conditionalFormattingAdapterFactory = value;

                if (_conditionalFormattingModel != null)
                {
                    if (_conditionalFormattingAdapter != null)
                    {
                        _conditionalFormattingAdapter.FormattingChanged -= ConditionalFormattingAdapter_FormattingChanged;
                        _conditionalFormattingAdapter.Dispose();
                    }
                    _conditionalFormattingAdapter = CreateConditionalFormattingAdapter(_conditionalFormattingModel);
                    _conditionalFormattingAdapter.FormattingChanged += ConditionalFormattingAdapter_FormattingChanged;
                    UpdateConditionalFormattingAdapterView();
                }
            }
        }

        /// <summary>
        /// Enables or disables multi-column sorting (Shift + click).
        /// </summary>
        public bool IsMultiSortEnabled
        {
            get => _sortingModel?.MultiSort ?? true;
            set
            {
                if (_sortingModel != null)
                {
                    _sortingModel.MultiSort = value;
                }
            }
        }

        /// <summary>
        /// Controls the sort direction cycle (two-state or three-state).
        /// </summary>
        public SortCycleMode SortCycleMode
        {
            get => _sortingModel?.CycleMode ?? SortCycleMode.AscendingDescendingNone;
            set
            {
                if (_sortingModel != null)
                {
                    _sortingModel.CycleMode = value;
                }
            }
        }

        /// <summary>
        /// When true the sorting model overwrites the view's SortDescriptions; when false it observes external changes.
        /// </summary>
        public bool OwnsSortDescriptions
        {
            get => _sortingModel?.OwnsViewSorts ?? true;
            set
            {
                if (_sortingModel != null)
                {
                    _sortingModel.OwnsViewSorts = value;
                    _sortingAdapter?.RefreshOwnership();
                }
            }
        }

        /// <summary>
        /// Gets or sets the sorting model that drives column sorting.
        /// </summary>
        public ISortingModel SortingModel
        {
            get => _sortingModel;
            set => SetSortingModel(value);
        }

        /// <summary>
        /// Gets or sets the filtering model that drives column filtering.
        /// </summary>
        public Avalonia.Controls.DataGridFiltering.IFilteringModel FilteringModel
        {
            get => _filteringModel;
            set => SetFilteringModel(value);
        }

        /// <summary>
        /// Gets or sets the search model that drives global search.
        /// </summary>
        public ISearchModel SearchModel
        {
            get => _searchModel;
            set => SetSearchModel(value);
        }

        /// <summary>
        /// Gets or sets the conditional formatting model that drives cell and row styling.
        /// </summary>
        public Avalonia.Controls.DataGridConditionalFormatting.IConditionalFormattingModel ConditionalFormattingModel
        {
            get => _conditionalFormattingModel;
            set => SetConditionalFormattingModel(value);
        }

        public Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel FormulaModel
        {
            get => _formulaModel;
            set => SetFormulaModel(value);
        }

        /// <summary>
        /// Gets or sets the fill model that drives the fill handle behavior.
        /// </summary>
        public IDataGridFillModel FillModel
        {
            get => _fillModel;
            set => SetFillModel(value);
        }

        /// <summary>
        /// Gets or sets the range interaction model that drives selection drag and fill handle ranges.
        /// </summary>
        public IDataGridRangeInteractionModel RangeInteractionModel
        {
            get => _rangeInteractionModel;
            set => SetRangeInteractionModel(value);
        }

        /// <summary>
        /// Gets or sets the clipboard import model that drives paste behavior.
        /// </summary>
        public Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModel ClipboardImportModel
        {
            get => _clipboardImportModel;
            set => SetClipboardImportModel(value);
        }

        /// <summary>
        /// Gets or sets the editing interaction model that drives edit triggers and text input behavior.
        /// </summary>
        public Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModel EditingInteractionModel
        {
            get => _editingInteractionModel;
            set => SetEditingInteractionModel(value);
        }

        /// <summary>
        /// Gets or sets the hierarchical model that drives tree-like rows.
        /// </summary>
        public Avalonia.Controls.DataGridHierarchical.IHierarchicalModel HierarchicalModel
        {
            get => _hierarchicalModel ?? EnsureHierarchicalModel();
            set => SetHierarchicalModel(value);
        }

        private Avalonia.Controls.DataGridHierarchical.IHierarchicalModel EnsureHierarchicalModel()
        {
            if (_hierarchicalModel == null)
            {
                SetHierarchicalModel(null, initializing: true);
            }

            return _hierarchicalModel!;
        }

        /// <summary>
        /// Creates the adapter that connects the sorting model to the grid.
        /// </summary>
        /// <param name="model">Sorting model instance.</param>
        /// <returns>Adapter that will bridge the model to the collection view and grid.</returns>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual DataGridSortingAdapter CreateSortingAdapter(ISortingModel model)
        {
            var adapter = _sortingAdapterFactory?.Create(this, model);

            if (adapter == null)
            {
                if (_hierarchicalRowsEnabled && _hierarchicalModel != null)
                {
                    adapter = new Avalonia.Controls.DataGridHierarchical.HierarchicalSortingAdapter(
                        _hierarchicalModel,
                        model,
                        () => ColumnsItemsInternal,
                        _fastPathOptions,
                        _hierarchicalModel.Options.SiblingComparer,
                        OnSortingAdapterApplying,
                        OnSortingAdapterApplied);
                }
                else
                {
                    adapter = new DataGridSortingAdapter(
                        model,
                        () => ColumnsItemsInternal,
                        _fastPathOptions,
                        OnSortingAdapterApplying,
                        OnSortingAdapterApplied);
                }
            }

            if (adapter == null)
            {
                throw new InvalidOperationException("Sorting adapter factory returned null.");
            }

            adapter.AttachLifecycle(OnSortingAdapterApplying, OnSortingAdapterApplied);
            return adapter;
        }

        /// <summary>
        /// Creates the adapter that connects the filtering model to the grid.
        /// </summary>
        /// <param name="model">Filtering model instance.</param>
        /// <returns>Adapter that will bridge the model to the collection view and grid.</returns>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual Avalonia.Controls.DataGridFiltering.DataGridFilteringAdapter CreateFilteringAdapter(Avalonia.Controls.DataGridFiltering.IFilteringModel model)
        {
            var adapter = _filteringAdapterFactory?.Create(this, model)
                ?? (_fastPathOptions?.UseAccessorsOnly == true
                    ? new Avalonia.Controls.DataGridFiltering.DataGridAccessorFilteringAdapter(
                        model,
                        () => ColumnsItemsInternal,
                        _fastPathOptions,
                        OnFilteringAdapterApplying,
                        OnFilteringAdapterApplied)
                    : new Avalonia.Controls.DataGridFiltering.DataGridFilteringAdapter(
                        model,
                        () => ColumnsItemsInternal,
                        OnFilteringAdapterApplying,
                        OnFilteringAdapterApplied));

            if (adapter == null)
            {
                throw new InvalidOperationException("Filtering adapter factory returned null.");
            }

            adapter.AttachLifecycle(OnFilteringAdapterApplying, OnFilteringAdapterApplied);
            return adapter;
        }

        /// <summary>
        /// Creates the adapter that connects the search model to the grid.
        /// </summary>
        /// <param name="model">Search model instance.</param>
        /// <returns>Adapter that will compute search results for the view.</returns>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual DataGridSearchAdapter CreateSearchAdapter(ISearchModel model)
        {
            var adapter = _searchAdapterFactory?.Create(this, model)
                ?? (_fastPathOptions?.UseAccessorsOnly == true
                    ? new DataGridAccessorSearchAdapter(
                        model,
                        () => ColumnsItemsInternal,
                        _fastPathOptions)
                    : new DataGridSearchAdapter(
                        model,
                        () => ColumnsItemsInternal));

            if (adapter == null)
            {
                throw new InvalidOperationException("Search adapter factory returned null.");
            }

            return adapter;
        }

        private void FastPathOptions_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName) ||
                e.PropertyName == nameof(DataGridFastPathOptions.UseAccessorsOnly) ||
                e.PropertyName == nameof(DataGridFastPathOptions.ThrowOnMissingAccessor) ||
                e.PropertyName == nameof(DataGridFastPathOptions.EnableHighPerformanceSearching) ||
                e.PropertyName == nameof(DataGridFastPathOptions.HighPerformanceSearchTrackItemChanges))
            {
                RefreshFastPathAdapters();
            }
        }

        private void RefreshFastPathAdapters()
        {
            if (_sortingModel != null)
            {
                RecreateSortingAdapter();
            }

            if (_filteringModel != null)
            {
                _filteringAdapter?.Dispose();
                _filteringAdapter = CreateFilteringAdapter(_filteringModel);
                UpdateFilteringAdapterView();
            }

            if (_searchModel != null)
            {
                _searchAdapter?.Dispose();
                _searchAdapter = CreateSearchAdapter(_searchModel);
                UpdateSearchAdapterView();
            }
        }

        /// <summary>
        /// Creates the adapter that connects the conditional formatting model to the grid.
        /// </summary>
        /// <param name="model">Conditional formatting model instance.</param>
        /// <returns>Adapter that will compute formatting matches for the view.</returns>
#if !DATAGRID_INTERNAL
        protected
#else
        internal
#endif
        virtual Avalonia.Controls.DataGridConditionalFormatting.DataGridConditionalFormattingAdapter CreateConditionalFormattingAdapter(
            Avalonia.Controls.DataGridConditionalFormatting.IConditionalFormattingModel model)
        {
            var adapter = _conditionalFormattingAdapterFactory?.Create(this, model)
                ?? new Avalonia.Controls.DataGridConditionalFormatting.DataGridConditionalFormattingAdapter(
                    model,
                    () => ColumnsItemsInternal);

            if (adapter == null)
            {
                throw new InvalidOperationException("Conditional formatting adapter factory returned null.");
            }

            return adapter;
        }

        /// <summary>
        /// Creates the adapter that connects the hierarchical model to the grid.
        /// </summary>
        /// <param name="model">Hierarchical model instance.</param>
        /// <returns>Adapter bridging flattened hierarchy to grid gestures.</returns>
        protected virtual Avalonia.Controls.DataGridHierarchical.DataGridHierarchicalAdapter CreateHierarchicalAdapter(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel model)
        {
            var adapter = TryCreateTypedHierarchicalAdapter(model)
                ?? _hierarchicalAdapterFactory?.Create(this, model)
                ?? new Avalonia.Controls.DataGridHierarchical.DataGridHierarchicalAdapter(model);

            if (adapter == null)
            {
                throw new InvalidOperationException("Hierarchical adapter factory returned null.");
            }

            return adapter;
        }

        private Avalonia.Controls.DataGridHierarchical.DataGridHierarchicalAdapter? TryCreateTypedHierarchicalAdapter(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel model)
        {
            if (_hierarchicalAdapterFactory == null)
            {
                return null;
            }

            if (model is Avalonia.Controls.DataGridHierarchical.IDataGridTypedHierarchicalAdapterSource typedSource)
            {
                return typedSource.TryCreateTypedAdapter(this, _hierarchicalAdapterFactory);
            }

            return DataGridReflectionFeature.IsEnabled
                ? TryCreateTypedHierarchicalAdapterWithReflection(model)
                : null;
        }

        [RequiresUnreferencedCode("Matching a custom typed hierarchical model to its adapter factory uses reflection.")]
        private Avalonia.Controls.DataGridHierarchical.DataGridHierarchicalAdapter? TryCreateTypedHierarchicalAdapterWithReflection(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel model)
        {
            var modelType = model.GetType();
            var typedModelInterface = modelType.GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel<>));
            if (typedModelInterface == null)
            {
                return null;
            }

            var typeArg = typedModelInterface.GenericTypeArguments[0];
            var factoryInterface = _hierarchicalAdapterFactory.GetType().GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(Avalonia.Controls.DataGridHierarchical.IDataGridHierarchicalAdapterFactory<>)
                    && i.GenericTypeArguments[0].IsAssignableFrom(typeArg));

            if (factoryInterface == null)
            {
                return null;
            }

            var createMethod = factoryInterface.GetMethod("Create", new[] { typeof(DataGrid), typedModelInterface });
            if (createMethod == null)
            {
                return null;
            }

            var typedAdapter = createMethod.Invoke(_hierarchicalAdapterFactory, new object[] { this, model });
            if (typedAdapter == null)
            {
                return null;
            }

            var innerProperty = typedAdapter.GetType().GetProperty("InnerAdapter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (innerProperty?.GetValue(typedAdapter) is Avalonia.Controls.DataGridHierarchical.DataGridHierarchicalAdapter inner)
            {
                return inner;
            }

            return typedAdapter as Avalonia.Controls.DataGridHierarchical.DataGridHierarchicalAdapter;
        }

        private void SetSelectionModel(ISelectionModel model, bool initializing = false)
        {
            if (!initializing)
            {
                _selectionModelExplicitlySet = model != null;
            }

            var newModel = model ?? CreateSelectionModel();
            var oldAdapter = _selectionModelAdapter;
            var oldModel = _selectionModel;

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            if (newModel.Source != null &&
                DataConnection?.CollectionView != null &&
                !ReferenceEquals(newModel.Source, DataConnection.CollectionView))
            {
                // Allow reusing a SelectionModel across DataGrid instances by retargeting its Source
                // to the new grid's view; selection indexes will remap when Source is reassigned.
                newModel.Source = null;
            }

            var removedItems = oldModel?.SelectedItems?.ToArray() ?? Array.Empty<object>();

            DetachSelectionModel();
            _selectionModel = newModel;

            _syncingSelectionModel = true;
            try
            {
                _selectionModelAdapter = CreateSelectionModelAdapter(_selectionModel);
                _selectionModelAdapter.Model.SingleSelect = SelectionMode == DataGridSelectionMode.Single;
                WeakEventHandlerManager.Unsubscribe<SelectionModelSelectionChangedEventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.SelectionChanged),
                    SelectionModel_SelectionChanged);
                WeakEventHandlerManager.Subscribe<ISelectionModel, SelectionModelSelectionChangedEventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.SelectionChanged),
                    SelectionModel_SelectionChanged);
                WeakEventHandlerManager.Unsubscribe<EventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.LostSelection),
                    SelectionModel_LostSelection);
                WeakEventHandlerManager.Subscribe<ISelectionModel, EventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.LostSelection),
                    SelectionModel_LostSelection);
                WeakEventHandlerManager.Unsubscribe<SelectionModelIndexesChangedEventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.IndexesChanged),
                    SelectionModel_IndexesChanged);
                WeakEventHandlerManager.Subscribe<ISelectionModel, SelectionModelIndexesChangedEventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.IndexesChanged),
                    SelectionModel_IndexesChanged);
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    SelectionModel_PropertyChanged);
                WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGrid>(
                    (INotifyPropertyChanged)_selectionModelAdapter.Model,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    SelectionModel_PropertyChanged);
                WeakEventHandlerManager.Unsubscribe<EventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.SourceReset),
                    SelectionModel_SourceReset);
                WeakEventHandlerManager.Subscribe<ISelectionModel, EventArgs, DataGrid>(
                    _selectionModelAdapter.Model,
                    nameof(ISelectionModel.SourceReset),
                    SelectionModel_SourceReset);

                UpdateSelectionModelSource();
            }
            finally
            {
                _syncingSelectionModel = false;
            }

            UpdateSelectionProxy();

            RaisePropertyChanged(SelectionProperty, oldModel, _selectionModel);
            RaisePropertyChanged(
                SelectedItemsProperty,
                GetSelectedItemsViewOrBinding(oldAdapter),
                SelectedItems);

            ApplySelectionFromSelectionModel();

            if (!initializing && removedItems.Length > 0)
            {
                var args = new SelectionChangedEventArgs(
                    SelectionChangedEvent,
                    removedItems,
                    Array.Empty<object>());
                OnSelectionChanged(args);
            }
        }

        private void SortingModel_SortingChanged(object sender, SortingChangedEventArgs e)
        {
            SyncColumnSortDirectionsFromModel();
            RefreshColumnSortStates();
        }

        private void FilteringModel_FilteringChanged(object sender, Avalonia.Controls.DataGridFiltering.FilteringChangedEventArgs e)
        {
            RefreshColumnFilterStates();
        }

        private void SearchModel_ResultsChanged(object sender, SearchResultsChangedEventArgs e)
        {
            RefreshVirtualCellBackendAfterColumnsChanged();
            UpdateSearchResults(e.NewResults);
            TryRestorePendingSearchCurrent();
        }

        private void SearchModel_CurrentChanged(object sender, SearchCurrentChangedEventArgs e)
        {
            UpdateCurrentSearchResult(e.NewResult);
        }

        private void SearchModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ISearchModel.HighlightMode)
                || e.PropertyName == nameof(ISearchModel.HighlightCurrent))
            {
                RefreshVirtualCellBackendAfterColumnsChanged();
                RefreshSearchStates();
            }
        }

        private void OnSortingAdapterApplying()
        {
            UpdateSelectionSnapshot();
        }

        private void OnSortingAdapterApplied()
        {
            if (DataConnection?.CollectionView != null)
            {
                RefreshRowsAndColumns(clearRows: false);
                RestoreSelectionFromSnapshot();
                RefreshSelectionFromModel();
                RefreshColumnSortStates();
                OnSortingChangedForSummaries();

                // Some custom adapters (e.g., DynamicData) push sort changes upstream and the
                // resulting collection mutations can arrive asynchronously after this callback.
                // Re-run selection restoration on the UI thread to keep selection stable if the
                // view reorders after the initial restore above.
                Dispatcher.UIThread.Post(() =>
                {
                    if (DataConnection?.CollectionView != null)
                    {
                        RestoreSelectionFromSnapshot();
                        RefreshSelectionFromModel();
                    }
                }, DispatcherPriority.Background);

                TryRestorePendingScrollStateAfterViewRefresh();
                if (DataConnection.UsesHierarchicalItemsSource &&
                    _sortingModel?.Descriptors.Count > 0)
                {
                    RaiseAutomationStructureChanged();
                }
            }
        }

        private void OnFilteringAdapterApplying()
        {
            _filteringSelectionSnapshot = CaptureSelectionSnapshot() ?? new List<object>();
            UpdateSelectionSnapshot();
        }

        private void OnFilteringAdapterApplied()
        {
            if (DataConnection?.CollectionView != null)
            {
                RefreshRowsAndColumns(clearRows: false);
                _hierarchicalAdapter?.FilteredViewChanges?.Clear();
                List<object> snapshot = _filteringSelectionSnapshot;
                _filteringSelectionSnapshot = null;
                if (snapshot != null)
                {
                    RestoreSelectionFromSnapshot(snapshot);
                }
                else
                {
                    RestoreSelectionFromSnapshot();
                }
                RefreshSelectionFromModel();
                UpdateSelectionSnapshot();
                RefreshColumnSortStates();
                RefreshColumnFilterStates();
                OnFilterChangedForSummaries();
                TryRestorePendingScrollStateAfterViewRefresh();
                if (DataConnection.UsesHierarchicalItemsSource)
                {
                    RaiseAutomationStructureChanged();
                }
            }
        }

        private void HierarchicalAdapter_FlattenedChanged(object sender, FlattenedChangedEventArgs e)
        {
            if (!HasModelCallbackThreadAccess())
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (ReferenceEquals(sender, _hierarchicalModel))
                    {
                        HandleHierarchicalFlattenedChanged(e);
                    }
                });
                return;
            }

            if (ReferenceEquals(sender, _hierarchicalModel))
            {
                HandleHierarchicalFlattenedChanged(e);
            }
        }

        internal bool HasModelCallbackThreadAccess()
        {
            // Once attached, Avalonia's dispatcher is the durable affinity contract. Detached
            // headless controls need the captured owner as a fallback because an unbound
            // headless dispatcher can report access from a worker thread.
            return Volatile.Read(ref _isAttachedToVisualTreeForThreadAccess) != 0
                ? Dispatcher.UIThread.CheckAccess()
                : Environment.CurrentManagedThreadId == Volatile.Read(ref _ownerThreadId);
        }

        private void HandleHierarchicalFlattenedChanged(FlattenedChangedEventArgs e)
        {
            using var activity = DataGridDiagnostics.HierarchicalFlattenedChanged();
            if (!_hierarchicalRowsEnabled)
            {
                return;
            }

            if (_hierarchicalRefreshSuppressionCount > 0)
            {
                _pendingHierarchicalRefresh = true;
                return;
            }

            if (!IsHierarchicalItemsSourceCompatible())
            {
                return;
            }

            if (FlushPendingScrollForHierarchyChange())
            {
                _pendingHierarchicalAnchorHint = null;
            }

            // The flattened indexes count the nodes a filter hides, so a filtered view applies the
            // row changes it reported itself instead.
            var isFilteredView = DataConnection?.CollectionView is IDataGridCollectionView { Filter: not null, IsGrouping: false };
            var canApplyChanges = isFilteredView
                ? TryGetFilteredHierarchicalViewChanges(ref e) && (e.Changes.Count == 0 || CanApplyHierarchicalFlattenedChanges(e))
                : CanApplyHierarchicalFlattenedChanges(e);
            var requiresBulkRefresh = canApplyChanges && RequiresHierarchicalBulkRefresh(e.Changes);
            var canApplyBulkSplice = requiresBulkRefresh && CanApplyHierarchicalBulkSplice(e.Changes, e.IndexMap);
            canApplyChanges = canApplyChanges && !requiresBulkRefresh;
            var hasAnchor = false;
            HierarchicalAnchor anchor = default;

            hasAnchor = TryGetHierarchicalAnchorHint(e, out anchor);
            if (!hasAnchor)
            {
                hasAnchor = TryGetHierarchicalAnchor(e, out anchor);
            }

            if (!canApplyChanges)
            {
                UpdateRowHeightEstimatorForHierarchicalChange(e.Changes);
                if (hasAnchor && TryGetHierarchicalScrollOffset(e.Changes, anchor, out var pendingOffset))
                {
                    _pendingHierarchicalScrollOffset = pendingOffset;
                }
                else
                {
                    _pendingHierarchicalScrollOffset = null;
                }
            }
            else
            {
                _pendingHierarchicalScrollOffset = null;
            }
            var indexMap = e.IndexMap;
            using (_hierarchicalModel?.BeginVirtualizationGuard())
            using (_rowsPresenter?.BeginVirtualizationGuard())
            {
                using (DataGridDiagnostics.HierarchicalSelectionRemap())
                {
                    RemapSelectionForHierarchyChange(indexMap);
                }
                if (canApplyChanges || canApplyBulkSplice)
                {
                    var suppressOffsetAdjustments = hasAnchor;
                    if (suppressOffsetAdjustments)
                    {
                        _suppressVerticalOffsetAdjustments++;
                    }
                    try
                    {
                        if (canApplyBulkSplice)
                        {
                            ApplyHierarchicalBulkSplice(e.Changes[0], e.IndexMap);
                        }
                        else
                        {
                            ApplyHierarchicalFlattenedChanges(e.Changes);
                        }
                    }
                    finally
                    {
                        if (suppressOffsetAdjustments)
                        {
                            _suppressVerticalOffsetAdjustments = Math.Max(0, _suppressVerticalOffsetAdjustments - 1);
                        }
                    }
                    if (suppressOffsetAdjustments &&
                        TryGetHierarchicalScrollOffset(e.Changes, anchor, out var anchorOffset))
                    {
                        ApplyHierarchicalScrollOffset(anchorOffset);
                    }
                    RefreshHierarchicalIndentation();
                    EnsureDisplayedRowsInRange();
                    InvalidateMeasure();
                }
                else
                {
                    RefreshRowsAndColumns(clearRows: false, recycleDisplayedRows: true);
                }
                if (CurrentColumnIndex > -1 && (CurrentSlot < 0 || CurrentSlot >= SlotCount))
                {
                    CurrentColumnIndex = -1;
                    CurrentSlot = -1;
                }
                RefreshSelectionFromModel();
                if (!canApplyBulkSplice)
                {
                    // Bulk splice realizes and rebinds the final displayed range synchronously,
                    // and RefreshHierarchicalIndentation above has already updated those rows.
                    // Repeating it from LayoutUpdated can schedule another render interval.
                    RequestHierarchicalIndentationRefresh();
                }
            }

            if (isFilteredView)
            {
                _hierarchicalAdapter?.FilteredViewChanges?.Clear();
            }

            OnCollectionChangedForSummaries(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            RaiseAutomationStructureChanged();
        }

        internal void RecordFilteredHierarchicalViewChange(NotifyCollectionChangedEventArgs e)
        {
            var adapter = _hierarchicalAdapter;
            if (adapter == null)
            {
                return;
            }

            var viewChanges = adapter.FilteredViewChanges ??= new DataGridHierarchicalViewChanges();
            if (HasModelCallbackThreadAccess())
            {
                viewChanges.Record(e);
            }
            else
            {
                viewChanges.MarkRefreshRequired();
            }
        }

        private bool TryGetFilteredHierarchicalViewChanges(ref FlattenedChangedEventArgs e)
        {
            if (_hierarchicalAdapter == null || e?.Changes == null || e.IndexMap == null)
            {
                return false;
            }

            var rowCount = DataConnection.Count;
            var viewChanges = _hierarchicalAdapter.FilteredViewChanges;
            // While the view shows every flattened node, flattened indexes are row indexes.
            var showsEveryNode = SlotCount == e.IndexMap.OldCount && rowCount == e.IndexMap.NewCount;
            if (viewChanges?.RequiresRefresh == true)
            {
                return showsEveryNode;
            }

            if (showsEveryNode && viewChanges?.Matches(e.Changes) == true)
            {
                return true;
            }

            var rowChanges = new FlattenedChangedEventArgs(
                viewChanges?.ToChanges() ?? Array.Empty<FlattenedChange>(),
                e.Version,
                rowCount);
            if (rowChanges.IndexMap.OldCount != SlotCount)
            {
                return false;
            }

            e = rowChanges;
            return true;
        }

        private bool FlushPendingScrollForHierarchyChange()
        {
            if (DisplayData == null ||
                IsScrollStateRestoreActive ||
                _scrollingByHeight ||
                MathUtilities.IsZero(DisplayData.PendingVerticalScrollHeight))
            {
                return false;
            }

            if (DisplayData.FirstScrollingSlot < 0 || SlotCount == 0 || ColumnsItemsInternal.Count == 0)
            {
                DisplayData.PendingVerticalScrollHeight = 0;
                return false;
            }

            var pendingHeight = DisplayData.PendingVerticalScrollHeight;
            DisplayData.PendingVerticalScrollHeight = 0;
            _restoredScrollSlot = null;
            ScrollSlotsByHeight(pendingHeight);
            SyncLogicalScrollableOffset();
            return true;
        }

        private bool IsHierarchicalItemsSourceCompatible()
        {
            if (!_hierarchicalRowsEnabled || _hierarchicalModel == null)
            {
                return false;
            }

            var itemsSource = ItemsSource;
            if (itemsSource == null)
            {
                return false;
            }

            if (ReferenceEquals(itemsSource, _hierarchicalItemsSource) ||
                ReferenceEquals(itemsSource, _hierarchicalModel.Flattened) ||
                ReferenceEquals(itemsSource, _hierarchicalModel.ObservableFlattened))
            {
                return true;
            }

            if (itemsSource is IDataGridCollectionView view)
            {
                var source = view.SourceCollection;
                return ReferenceEquals(source, _hierarchicalItemsSource) ||
                       ReferenceEquals(source, _hierarchicalModel.Flattened) ||
                       ReferenceEquals(source, _hierarchicalModel.ObservableFlattened);
            }

            return false;
        }

        private bool CanApplyHierarchicalFlattenedChanges(FlattenedChangedEventArgs e)
        {
            if (e?.Changes == null || e.Changes.Count == 0)
            {
                return false;
            }

            if (DataConnection?.CollectionView is IDataGridCollectionView view && view.IsGrouping)
            {
                return false;
            }

            if (_selectionModelAdapter == null || ColumnsItemsInternal.Count == 0)
            {
                return false;
            }

            var hasChanges = false;
            var count = e.IndexMap?.OldCount ?? SlotCount;
            if (count < 0)
            {
                count = SlotCount;
            }

            foreach (var change in e.Changes)
            {
                if (change.Index < 0 || change.Index > count)
                {
                    return false;
                }

                if (change.OldCount < 0 || change.NewCount < 0)
                {
                    return false;
                }

                if (change.OldCount > count - change.Index)
                {
                    return false;
                }

                var slot = SlotFromRowIndex(change.Index);
                if (slot < 0 || slot > SlotCount)
                {
                    return false;
                }

                if (change.OldCount > 0 && slot >= SlotCount)
                {
                    return false;
                }

                if (change.OldCount > 0 || change.NewCount > 0)
                {
                    hasChanges = true;
                }

                count += change.NewCount - change.OldCount;
                if (count < 0)
                {
                    return false;
                }
            }

            return hasChanges;
        }

        private static bool RequiresHierarchicalBulkRefresh(IReadOnlyList<FlattenedChange> changes)
        {
            const int incrementalChangeLimit = 256;
            var changedRows = 0L;

            foreach (var change in changes)
            {
                changedRows += (long)change.OldCount + change.NewCount;
                if (changedRows > incrementalChangeLimit)
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanApplyHierarchicalBulkSplice(
            IReadOnlyList<FlattenedChange> changes,
            Avalonia.Controls.DataGridHierarchical.FlattenedIndexMap indexMap)
        {
            if (changes == null ||
                changes.Count != 1 ||
                DisplayData == null ||
                DisplayData.LastScrollingSlot < 0 ||
                EditingRow != null)
            {
                return false;
            }

            var change = changes[0];
            if (change.NewCount <= 0)
            {
                return false;
            }

            if (CanApplyHierarchicalWholeRangeReplacement(change, indexMap))
            {
                return true;
            }

            if (change.OldCount != 0)
            {
                return false;
            }

            var insertionSlot = SlotFromRowIndex(change.Index);
            if (insertionSlot <= DisplayData.LastScrollingSlot || insertionSlot > SlotCount)
            {
                return false;
            }

            if (CurrentSlot >= insertionSlot ||
                (_focusedRow != null && _focusedRow.Slot >= insertionSlot))
            {
                return false;
            }

            foreach (var row in _loadedRows)
            {
                if (row.Slot >= insertionSlot)
                {
                    return false;
                }
            }

            return true;
        }

        private bool CanApplyHierarchicalWholeRangeReplacement(
            FlattenedChange change,
            Avalonia.Controls.DataGridHierarchical.FlattenedIndexMap indexMap)
        {
            if (indexMap == null ||
                change.Index != 0 ||
                change.OldCount != SlotCount ||
                change.NewCount != DataConnection.Count ||
                DisplayData.FirstScrollingSlot != 0 ||
                CurrentSlot > 0 ||
                (_focusedRow != null && _focusedRow.Slot > 0) ||
                RowGroupHeadersTable.RangeCount != 0 ||
                RowGroupFootersTable.RangeCount != 0 ||
                !_showDetailsTable.IsEmpty ||
                !_collapsedSlotsTable.IsEmpty)
            {
                return false;
            }

            // A retained first row gives the existing current-cell and viewport anchor logic a
            // stable target while the remainder of the flattened hierarchy is replaced.
            return indexMap.MapOldIndexToNew(0) == 0;
        }

        private void ApplyHierarchicalBulkSplice(
            FlattenedChange change,
            Avalonia.Controls.DataGridHierarchical.FlattenedIndexMap indexMap)
        {
            using var activity = DataGridDiagnostics.HierarchicalBulkSplice();
            if (CanApplyHierarchicalWholeRangeReplacement(change, indexMap))
            {
                ApplyHierarchicalWholeRangeReplacement(change, activity);
                return;
            }

            var insertionSlot = SlotFromRowIndex(change.Index);
            var insertedCount = change.NewCount;
            activity?.SetTag(DataGridDiagnostics.Tags.Rows, insertedCount);
            activity?.SetTag(DataGridDiagnostics.Tags.SlotCount, SlotCount);

            _scrollHeightIndexDirty = true;
            _showDetailsTable.InsertIndexes(insertionSlot, insertedCount);
            RowGroupHeadersTable.InsertIndexes(insertionSlot, insertedCount);
            RowGroupFootersTable.InsertIndexes(insertionSlot, insertedCount);
            _collapsedSlotsTable.InsertIndexes(insertionSlot, insertedCount);

            SlotCount += insertedCount;
            VisibleSlotCount += insertedCount;
            if (_lastEstimatedRow >= insertionSlot)
            {
                _lastEstimatedRow += insertedCount;
            }

            ComputeScrollBarsLayout();
            InvalidateRowsArrange();
            OnElementsChanged(grew: true);
            RequestPointerOverRefresh();
        }

        private void ApplyHierarchicalWholeRangeReplacement(FlattenedChange change, Activity activity)
        {
            activity?.SetTag(DataGridDiagnostics.Tags.Rows, change.NewCount);
            activity?.SetTag(DataGridDiagnostics.Tags.SlotCount, SlotCount);

            _scrollHeightIndexDirty = true;
            bool replacedLightweightVirtualRange = DisplayData.HasVirtualScrollingElements;
            using (DisplayData.BeginDeferredRecycleScope())
            {
                if (replacedLightweightVirtualRange)
                {
                    // A lightweight virtual range has no retained controls to remove.
                    // Clear the projection before publishing the replacement range.
                    ResetDisplayedRows();
                }
                else
                {
                    // The first flattened row is identity-mapped to slot zero. Keep its realized
                    // container and recycle only the rows whose item mapping changed.
                    while (DisplayData.LastScrollingSlot > 0)
                    {
                        RemoveDisplayedElement(
                            DisplayData.LastScrollingSlot,
                            wasDeleted: false,
                            updateSlotInformation: true);
                    }
                }

                SlotCount = change.NewCount;
                VisibleSlotCount = change.NewCount;
                _lastEstimatedRow = Math.Min(_lastEstimatedRow, SlotCount - 1);

                var displayHeight = CellsEstimatedHeight;
                if (ColumnsItemsInternal.Count > 0 && MathUtilities.GreaterThan(displayHeight, 0))
                {
                    NegVerticalOffset = 0;
                    UpdateDisplayedRows(0, displayHeight);
                }
            }

            ComputeScrollBarsLayout();
            InvalidateRowsArrange();
            OnElementsChanged(grew: change.NewCount > change.OldCount);
            if (replacedLightweightVirtualRange && DisplayData.HasVirtualScrollingElements)
            {
                _rowsPresenter?.RequestRetainedRowsCleanupForLightweightLayout();
            }
            RequestPointerOverRefresh();
        }

        private void ApplyHierarchicalFlattenedChanges(IReadOnlyList<FlattenedChange> changes)
        {
            if (changes == null || changes.Count == 0)
            {
                return;
            }

            int lightweightFirstSlot = -1;
            if (UsesLightweightVirtualRows && DisplayData.HasVirtualScrollingElements)
            {
                // Lightweight ranges intentionally have no Control for GetDisplayedElement.
                // RemoveRowAt follows the retained-container lifecycle, so clear the projected
                // visible range before applying incremental hierarchy mutations and rebuild it
                // once from the updated flattened model.
                lightweightFirstSlot = DisplayData.FirstScrollingSlot;
                ResetDisplayedRows();
            }

            foreach (var change in changes)
            {
                for (var i = 0; i < change.OldCount; i++)
                {
                    RemoveRowAt(change.Index, null);
                }

                if (change.NewCount > 0)
                {
                    InsertRowsAt(change.Index, change.NewCount);
                }
            }

            if (lightweightFirstSlot >= 0 &&
                SlotCount > 0 &&
                ColumnsItemsInternal.Count > 0 &&
                MathUtilities.GreaterThan(CellsEstimatedHeight, 0))
            {
                int firstSlot = Math.Min(lightweightFirstSlot, LastVisibleSlot);
                UpdateDisplayedRows(firstSlot, CellsEstimatedHeight);
            }
        }

        private void EnsureDisplayedRowsInRange()
        {
            using var activity = DataGridDiagnostics.HierarchicalDisplayedRowsRange();
            if (DisplayData == null || DisplayData.FirstScrollingSlot < 0)
            {
                return;
            }

            if (SlotCount == 0 || ColumnsItemsInternal.Count == 0)
            {
                ResetDisplayedRows();
                return;
            }

            var lastVisibleSlot = LastVisibleSlot;
            if (lastVisibleSlot < 0)
            {
                ResetDisplayedRows();
                return;
            }

            if (DisplayData.FirstScrollingSlot > lastVisibleSlot ||
                DisplayData.LastScrollingSlot > lastVisibleSlot)
            {
                var firstSlot = Math.Min(DisplayData.FirstScrollingSlot, lastVisibleSlot);
                if (firstSlot < 0)
                {
                    ResetDisplayedRows();
                    return;
                }

                var displayHeight = CellsEstimatedHeight;
                if (!MathUtilities.GreaterThan(displayHeight, 0))
                {
                    ResetDisplayedRows();
                    return;
                }

                UpdateDisplayedRows(firstSlot, displayHeight);
            }
        }

        private bool TryGetHierarchicalAnchorHint(FlattenedChangedEventArgs e, out HierarchicalAnchor anchor)
        {
            anchor = default;
            if (!_pendingHierarchicalAnchorHint.HasValue)
            {
                return false;
            }

            var hint = _pendingHierarchicalAnchorHint.Value;
            _pendingHierarchicalAnchorHint = null;

            if (!TryMapAnchorIndex(e, hint.OldRowIndex, out var newRowIndex))
            {
                return false;
            }

            anchor = new HierarchicalAnchor(
                hint.OldRowIndex,
                newRowIndex,
                hint.ViewportOffset,
                hint.ContentOffset,
                hint.EstimatedOldBaseOffset);

            return true;
        }

        private bool TryGetHierarchicalScrollOffset(IReadOnlyList<FlattenedChange> changes, HierarchicalAnchor anchor, out double offset)
        {
            offset = 0;
            var newSlot = SlotFromRowIndex(anchor.NewRowIndex);
            if (newSlot < 0)
            {
                return false;
            }

            var estimator = EffectiveRowHeightEstimator;
            var estimatedNewBaseOffset = estimator != null
                ? EstimateOffsetToVisibleSlot(newSlot, estimator)
                : newSlot * RowHeightEstimate;
            var delta = estimatedNewBaseOffset - anchor.EstimatedOldBaseOffset;
            if (!ChangesAffectAnchor(changes, anchor.OldRowIndex))
            {
                delta = 0;
            }

            offset = Math.Max(0, anchor.ContentOffset + delta - anchor.ViewportOffset);
            return true;
        }

        private void ApplyHierarchicalScrollOffset(double offset)
        {
            _pendingHierarchicalScrollOffset = null;

            if (!UseLogicalScrollable)
            {
                return;
            }

            if (_scrollViewer != null)
            {
                var current = _scrollViewer.Offset;
                if (!MathUtilities.AreClose(current.Y, offset))
                {
                    _scrollViewer.Offset = new Vector(current.X, offset);
                }
                return;
            }

            if (_rowsPresenter != null)
            {
                var current = _rowsPresenter.Offset;
                if (!MathUtilities.AreClose(current.Y, offset))
                {
                    _rowsPresenter.Offset = new Vector(current.X, offset);
                }
                return;
            }

            _pendingHierarchicalScrollOffset = offset;
        }

        private bool TryGetHierarchicalAnchor(FlattenedChangedEventArgs e, out HierarchicalAnchor anchor)
        {
            anchor = default;

            if (!UseLogicalScrollable || DisplayData.FirstScrollingSlot < 0 || e == null)
            {
                return false;
            }

            if (!TryGetVisibleAnchorFromChanges(e, out var anchorRowIndex, out var anchorViewportOffset) &&
                !TryGetVisibleAnchorFromFirstRow(out anchorRowIndex, out anchorViewportOffset))
            {
                return false;
            }

            if (!TryMapAnchorIndex(e, anchorRowIndex, out var newRowIndex))
            {
                return false;
            }

            var oldSlot = SlotFromRowIndex(anchorRowIndex);
            if (oldSlot < 0)
            {
                return false;
            }

            var estimator = EffectiveRowHeightEstimator;
            var estimatedOldBaseOffset = estimator != null
                ? EstimateOffsetToVisibleSlot(oldSlot, estimator)
                : oldSlot * RowHeightEstimate;
            var currentVerticalOffset = GetEffectiveVerticalOffset();
            var contentOffset = currentVerticalOffset + anchorViewportOffset;

            anchor = new HierarchicalAnchor(anchorRowIndex, newRowIndex, anchorViewportOffset, contentOffset, estimatedOldBaseOffset);
            return true;
        }

        private double GetEffectiveVerticalOffset()
        {
            if (UseLogicalScrollable &&
                _rowsPresenter != null &&
                DisplayData != null &&
                !_scrollingByHeight &&
                MathUtilities.IsZero(DisplayData.PendingVerticalScrollHeight))
            {
                var offset = _rowsPresenter.Offset.Y;
                if (!double.IsNaN(offset) && !double.IsInfinity(offset))
                {
                    return offset;
                }
            }

            return _verticalOffset;
        }

        internal void PrepareHierarchicalAnchor(int slot)
        {
            if (!UseLogicalScrollable || slot < 0 || DisplayData.FirstScrollingSlot < 0)
            {
                return;
            }

            if (IsGroupSlot(slot))
            {
                return;
            }

            if (slot < DisplayData.FirstScrollingSlot || slot > DisplayData.LastScrollingSlot)
            {
                return;
            }

            var rowIndex = RowIndexFromSlot(slot);
            if (rowIndex < 0)
            {
                return;
            }

            if (!TryGetAnchorViewportOffset(slot, out var viewportOffset))
            {
                viewportOffset = -NegVerticalOffset;
            }

            var estimator = EffectiveRowHeightEstimator;
            var estimatedOldBaseOffset = estimator != null
                ? EstimateOffsetToVisibleSlot(slot, estimator)
                : slot * RowHeightEstimate;
            var contentOffset = GetEffectiveVerticalOffset() + viewportOffset;

            _pendingHierarchicalAnchorHint = new HierarchicalAnchorHint(
                rowIndex,
                viewportOffset,
                contentOffset,
                estimatedOldBaseOffset);

            Dispatcher.UIThread.Post(() => _pendingHierarchicalAnchorHint = null, DispatcherPriority.Background);
        }

        private readonly struct HierarchicalAnchor
        {
            public HierarchicalAnchor(
                int oldRowIndex,
                int newRowIndex,
                double viewportOffset,
                double contentOffset,
                double estimatedOldBaseOffset)
            {
                OldRowIndex = oldRowIndex;
                NewRowIndex = newRowIndex;
                ViewportOffset = viewportOffset;
                ContentOffset = contentOffset;
                EstimatedOldBaseOffset = estimatedOldBaseOffset;
            }

            public int OldRowIndex { get; }

            public int NewRowIndex { get; }

            public double ViewportOffset { get; }

            public double ContentOffset { get; }

            public double EstimatedOldBaseOffset { get; }
        }

        private readonly struct HierarchicalAnchorHint
        {
            public HierarchicalAnchorHint(
                int oldRowIndex,
                double viewportOffset,
                double contentOffset,
                double estimatedOldBaseOffset)
            {
                OldRowIndex = oldRowIndex;
                ViewportOffset = viewportOffset;
                ContentOffset = contentOffset;
                EstimatedOldBaseOffset = estimatedOldBaseOffset;
            }

            public int OldRowIndex { get; }

            public double ViewportOffset { get; }

            public double ContentOffset { get; }

            public double EstimatedOldBaseOffset { get; }
        }

        private bool TryGetVisibleAnchorFromChanges(FlattenedChangedEventArgs e, out int anchorRowIndex, out double anchorViewportOffset)
        {
            anchorRowIndex = -1;
            anchorViewportOffset = 0;

            if (e?.Changes == null || e.Changes.Count == 0)
            {
                return false;
            }

            foreach (var change in e.Changes)
            {
                if (change.OldCount == change.NewCount)
                {
                    continue;
                }

                var candidateRowIndex = change.Index - 1;
                if (candidateRowIndex < 0)
                {
                    continue;
                }

                var candidateSlot = SlotFromRowIndex(candidateRowIndex);
                if (candidateSlot < DisplayData.FirstScrollingSlot || candidateSlot > DisplayData.LastScrollingSlot)
                {
                    continue;
                }

                if (IsGroupSlot(candidateSlot))
                {
                    continue;
                }

                if (!IsHierarchicalAnchorCandidate(candidateSlot, change.NewCount > change.OldCount))
                {
                    continue;
                }

                if (TryGetAnchorViewportOffset(candidateSlot, out anchorViewportOffset))
                {
                    anchorRowIndex = candidateRowIndex;
                    return true;
                }
            }

            return false;
        }

        private bool IsHierarchicalAnchorCandidate(int slot, bool isExpanding)
        {
            var row = DisplayData.GetDisplayedElement(slot) as DataGridRow;
            if (row?.DataContext is not HierarchicalNode node)
            {
                return true;
            }

            return isExpanding ? node.IsExpanded : !node.IsExpanded;
        }

        private bool TryGetVisibleAnchorFromFirstRow(out int anchorRowIndex, out double anchorViewportOffset)
        {
            anchorRowIndex = -1;
            anchorViewportOffset = 0;

            var slot = DisplayData.FirstScrollingSlot;
            if (slot < 0)
            {
                return false;
            }

            while (slot >= 0 && slot <= DisplayData.LastScrollingSlot)
            {
                if (!IsGroupSlot(slot))
                {
                    var rowIndex = RowIndexFromSlot(slot);
                    if (rowIndex >= 0 && TryGetAnchorViewportOffset(slot, out anchorViewportOffset))
                    {
                        anchorRowIndex = rowIndex;
                        return true;
                    }
                }

                slot = GetNextVisibleSlot(slot);
            }

            return false;
        }

        private bool TryGetAnchorViewportOffset(int slot, out double anchorViewportOffset)
        {
            anchorViewportOffset = 0;
            var element = DisplayData.GetDisplayedElement(slot);
            if (element is Control control)
            {
                var offset = control.Bounds.Y;
                if (!double.IsNaN(offset) && !double.IsInfinity(offset))
                {
                    if (!IsAnchorVisible(offset, control.Bounds.Height))
                    {
                        return false;
                    }

                    anchorViewportOffset = offset;
                    return true;
                }
            }

            var currentSlot = DisplayData.FirstScrollingSlot;
            var y = -NegVerticalOffset;
            while (currentSlot >= 0 && currentSlot <= DisplayData.LastScrollingSlot)
            {
                var currentElement = DisplayData.GetDisplayedElement(currentSlot);
                if (currentElement == null)
                {
                    return false;
                }

                if (currentSlot == slot)
                {
                    if (!IsAnchorVisible(y, currentElement.DesiredSize.Height))
                    {
                        return false;
                    }

                    anchorViewportOffset = y;
                    return true;
                }

                y += currentElement.DesiredSize.Height;
                currentSlot = GetNextVisibleSlot(currentSlot);
            }

            return false;
        }

        private bool IsAnchorVisible(double top, double height)
        {
            if (double.IsNaN(top) || double.IsInfinity(top))
            {
                return false;
            }

            if (double.IsNaN(height) || double.IsInfinity(height) || MathUtilities.LessThanOrClose(height, 0))
            {
                height = RowHeightEstimate;
            }

            var viewportHeight = GetAnchorViewportHeight();
            if (!viewportHeight.HasValue || MathUtilities.LessThanOrClose(viewportHeight.Value, 0))
            {
                return true;
            }

            return top + height > 0 && top < viewportHeight.Value;
        }

        private double? GetAnchorViewportHeight()
        {
            if (_rowsPresenter != null && _rowsPresenter.Viewport.Height > 0)
            {
                return _rowsPresenter.Viewport.Height;
            }

            if (RowsPresenterAvailableSize is { Height: > 0 })
            {
                return RowsPresenterAvailableSize.Value.Height;
            }

            if (_rowsPresenter != null && _rowsPresenter.Bounds.Height > 0)
            {
                return _rowsPresenter.Bounds.Height;
            }

            return null;
        }

        private bool TryMapAnchorIndex(FlattenedChangedEventArgs e, int oldRowIndex, out int newRowIndex)
        {
            newRowIndex = e.IndexMap.MapOldIndexToNew(oldRowIndex);
            if (newRowIndex < 0)
            {
                newRowIndex = GetFallbackHierarchicalIndex(oldRowIndex, e.Changes, e.IndexMap.NewCount);
            }

            return newRowIndex >= 0;
        }

        private bool ChangesAffectAnchor(IReadOnlyList<FlattenedChange> changes, int anchorRowIndex)
        {
            if (changes == null || changes.Count == 0)
            {
                return false;
            }

            foreach (var change in changes)
            {
                if (change.Index <= anchorRowIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private int GetFallbackHierarchicalIndex(int oldRowIndex, IReadOnlyList<FlattenedChange> changes, int newCount)
        {
            if (newCount <= 0)
            {
                return -1;
            }

            if (changes != null)
            {
                foreach (var change in changes)
                {
                    if (oldRowIndex < change.Index)
                    {
                        break;
                    }

                    if (oldRowIndex < change.Index + change.OldCount)
                    {
                        var candidate = change.Index > 0 ? change.Index - 1 : 0;
                        return Math.Min(candidate, newCount - 1);
                    }
                }
            }

            return Math.Min(oldRowIndex, newCount - 1);
        }

        private void UpdateRowHeightEstimatorForHierarchicalChange(IReadOnlyList<FlattenedChange> changes)
        {
            if (EffectiveRowHeightEstimator == null || changes == null || changes.Count == 0)
            {
                return;
            }

            foreach (var change in changes)
            {
                if (change.OldCount == 0 && change.NewCount == 0)
                {
                    continue;
                }

                var slot = SlotFromRowIndex(change.Index);
                if (slot < 0)
                {
                    continue;
                }

                if (change.OldCount > 0)
                {
                    EffectiveRowHeightEstimator.OnItemsRemoved(slot, change.OldCount);
                }

                if (change.NewCount > 0)
                {
                    EffectiveRowHeightEstimator.OnItemsInserted(slot, change.NewCount);
                }
            }
        }

        private void EnsureHierarchicalItemsSource()
        {
            if (!_hierarchicalRowsEnabled || _hierarchicalModel?.ObservableFlattened == null)
            {
                DetachHierarchicalItemsSource();
                return;
            }

            var source = _hierarchicalModel.ObservableFlattened;
            var itemsSource = ItemsSource;

            if (!_ownsHierarchicalItemsSource &&
                itemsSource != null &&
                !ReferenceEquals(itemsSource, _hierarchicalItemsSource) &&
                !ReferenceEquals(itemsSource, source) &&
                !ReferenceEquals(itemsSource, _hierarchicalModel.Flattened))
            {
                return;
            }

            _hierarchicalItemsSource = source;
            _ownsHierarchicalItemsSource = true;
            SetCurrentValue(ItemsSourceProperty, source);
        }

        private void DetachHierarchicalItemsSource()
        {
            if (_ownsHierarchicalItemsSource && ReferenceEquals(ItemsSource, _hierarchicalItemsSource))
            {
                SetCurrentValue(ItemsSourceProperty, null);
            }

            _hierarchicalItemsSource = null;
            _ownsHierarchicalItemsSource = false;
        }

        private void RunHierarchicalAction(Action action)
        {
            if (action == null)
            {
                return;
            }

            _hierarchicalRefreshSuppressionCount++;
            try
            {
                action();
            }
            finally
            {
                _hierarchicalRefreshSuppressionCount = Math.Max(0, _hierarchicalRefreshSuppressionCount - 1);
                if (_hierarchicalRefreshSuppressionCount == 0 && _pendingHierarchicalRefresh)
                {
                    _pendingHierarchicalRefresh = false;
                    if (_hierarchicalRowsEnabled)
                    {
                        RefreshRowsAndColumns(clearRows: false);
                        _hierarchicalAdapter?.FilteredViewChanges?.Clear();
                        RefreshSelectionFromModel();
                        RequestHierarchicalIndentationRefresh();
                    }
                }
            }
        }

        private bool RemapSelectionForHierarchyChange(Avalonia.Controls.DataGridHierarchical.FlattenedIndexMap? indexMap)
        {
            if (indexMap == null || _selectionModelAdapter == null)
            {
                return false;
            }

            var model = _selectionModelAdapter.Model;
            var selected = model.SelectedIndexes;
            IReadOnlyList<int>? pendingIndexes = null;
            IReadOnlyList<object>? selectionSnapshot = null;
            if (_pendingHierarchicalSelectionSnapshot == null || _pendingHierarchicalSelectionSnapshot.Count == 0)
            {
                var snapshotForReset = CaptureSelectionSnapshot();
                if (snapshotForReset is { Count: > 0 })
                {
                    _pendingHierarchicalSelectionSnapshot = new List<object>(snapshotForReset);
                }
            }
            if (_pendingHierarchicalSelectionIndexes == null || _pendingHierarchicalSelectionIndexes.Count == 0)
            {
                if (selected is { Count: > 0 })
                {
                    _pendingHierarchicalSelectionIndexes = new List<int>(selected);
                }
            }
            pendingIndexes = _pendingHierarchicalSelectionIndexes;
            if ((pendingIndexes == null || pendingIndexes.Count == 0) &&
                (selected == null || selected.Count == 0))
            {
                selectionSnapshot = _pendingHierarchicalSelectionSnapshot;
                if (selectionSnapshot == null || selectionSnapshot.Count == 0)
                {
                    selectionSnapshot = CaptureSelectionSnapshot();
                }

                if (selectionSnapshot == null || selectionSnapshot.Count == 0)
                {
                    _pendingHierarchicalSelectionSnapshot = null;
                    _pendingHierarchicalSelectionIndexes = null;
                    return false;
                }
            }
            var mapped = new List<int>(pendingIndexes?.Count ?? selected?.Count ?? selectionSnapshot?.Count ?? 0);
            var seen = new HashSet<int>();

            if (pendingIndexes != null && pendingIndexes.Count > 0)
            {
                foreach (var index in pendingIndexes)
                {
                    var mappedIndex = indexMap.MapOldIndexToNew(index);
                    if (mappedIndex >= 0 && seen.Add(mappedIndex))
                    {
                        mapped.Add(mappedIndex);
                    }
                }
            }
            else if (selected != null && selected.Count > 0)
            {
                foreach (var index in selected)
                {
                    var mappedIndex = indexMap.MapOldIndexToNew(index);
                    if (mappedIndex >= 0 && seen.Add(mappedIndex))
                    {
                        mapped.Add(mappedIndex);
                    }
                }
            }
            if (mapped.Count == 0)
            {
                if (selectionSnapshot == null || selectionSnapshot.Count == 0)
                {
                    selectionSnapshot = _pendingHierarchicalSelectionSnapshot;
                    if (selectionSnapshot == null || selectionSnapshot.Count == 0)
                    {
                        selectionSnapshot = CaptureSelectionSnapshot();
                    }
                }

                if (selectionSnapshot != null)
                {
                    foreach (var item in selectionSnapshot)
                    {
                        var mappedIndex = GetSelectionModelIndexOfItem(item);
                        if (mappedIndex >= 0 && seen.Add(mappedIndex))
                        {
                            mapped.Add(mappedIndex);
                        }
                    }
                }
            }
            var preferredMapped = _preferredSelectionIndex >= 0
                ? indexMap.MapOldIndexToNew(_preferredSelectionIndex)
                : -1;

            var previous = PushSelectionSync();
            var source = model.Source;
            var view = DataConnection?.CollectionView;
            try
            {
                if (source != null)
                {
                    model.Source = null;
                }

                using (_selectionModelAdapter.SelectedItemsView.SuppressNotifications())
                using (model.BatchUpdate())
                {
                    model.Clear();
                    foreach (var index in mapped)
                    {
                        model.Select(index);
                    }
                }

                _preferredSelectionIndex = preferredMapped >= 0
                    ? preferredMapped
                    : (mapped.Count > 0 ? mapped[0] : -1);

                if (mapped.Count == 0 && DataConnection?.CollectionView != null)
                {
                    DataConnection.CollectionView.MoveCurrentTo(null);
                }

                UpdateSelectionSnapshot();
            }
            finally
            {
                if (source != null)
                {
                    if (view != null)
                    {
                        NoCurrentCellChangeCount++;
                        try
                        {
                            view.Refresh();
                        }
                        finally
                        {
                            NoCurrentCellChangeCount--;
                        }
                    }

                    if (model.Source != source)
                    {
                        model.Source = source;
                    }

                    // Reassigning the refreshed view can clear SelectionModel's indexes.
                    // Reassert the already-remapped indexes only after the final source is
                    // attached so move/replace projections retain the exact selected nodes.
                    RestoreSelectionModelIndexes(mapped);
                }

                PopSelectionSync(previous);
                ClearPendingHierarchicalSelection();
            }

            return source != null && view != null;
        }

        private void UpdateSelectionProxy()
        {
            if (_selectionModelAdapter?.Model != null &&
                _hierarchicalRowsEnabled &&
                _hierarchicalModel != null)
            {
                _selectionModelProxy = new HierarchicalSelectionProxy(
                    _selectionModelAdapter.Model,
                    ProjectHierarchicalSelectionItem,
                    ResolveHierarchicalIndex);
            }
            else
            {
                _selectionModelProxy = null;
            }
        }

        private object? ProjectHierarchicalSelectionItem(object? item)
        {
            if (item is Avalonia.Controls.DataGridHierarchical.HierarchicalNode node)
            {
                return node.Item;
            }

            return item is Avalonia.Controls.DataGridHierarchical.IHierarchicalNodeItem nodeItem
                ? nodeItem.Item
                : item;
        }

        private object? ProjectSelectionItem(object? item)
        {
            return _hierarchicalRowsEnabled ? ProjectHierarchicalSelectionItem(item) : item;
        }

        private int ResolveHierarchicalIndex(object? item)
        {
            if (item == null || _hierarchicalModel == null)
            {
                return -1;
            }

            if (item is Avalonia.Controls.DataGridHierarchical.HierarchicalNode node)
            {
                return _hierarchicalModel.IndexOf(node);
            }

            if (item is Avalonia.Controls.DataGridHierarchical.IHierarchicalNodeItem nodeItem)
            {
                return _hierarchicalModel.IndexOf(nodeItem.Item);
            }

            return _hierarchicalModel.IndexOf(item);
        }

        private int ResolveSelectionIndex(object? item)
        {
            if (item == null)
            {
                return -1;
            }

            return GetSelectionModelIndexOfItem(item);
        }

        private void UpdateSortingAdapterView()
        {
            _sortingAdapter?.AttachView(DataConnection?.CollectionView);
            SyncColumnSortDirectionsFromModel();
            RefreshColumnSortStates();
        }

        private void RecreateSortingAdapter(
            IReadOnlyList<SortingDescriptor>? descriptorSnapshot = null,
            bool? ownsViewSortsOverride = null)
        {
            if (_sortingModel == null)
            {
                return;
            }

            descriptorSnapshot ??= _sortingModel.Descriptors?.ToList();
            var ownsViewSorts = ownsViewSortsOverride ?? _sortingModel.OwnsViewSorts;

            _sortingAdapter?.Dispose();
            _sortingAdapter = CreateSortingAdapter(_sortingModel);
            UpdateSortingAdapterView();

            var usesHierarchicalAdapter = _sortingAdapter is Avalonia.Controls.DataGridHierarchical.HierarchicalSortingAdapter;
            if (!ownsViewSorts &&
                usesHierarchicalAdapter &&
                descriptorSnapshot is { Count: > 0 } &&
                _sortingModel.Descriptors.Count == 0)
            {
                _sortingModel.Apply(descriptorSnapshot);
            }
        }

        private void UpdateFilteringAdapterView()
        {
            _filteringAdapter?.AttachView(DataConnection?.CollectionView);
        }

        private void UpdateSearchAdapterView()
        {
            _searchAdapter?.AttachView(DataConnection?.CollectionView);
        }

        private void UpdateConditionalFormattingAdapterView()
        {
            _conditionalFormattingAdapter?.AttachView(DataConnection?.CollectionView);
        }

        private void DetachAdapterViews()
        {
            _sortingAdapter?.AttachView(null);
            _filteringAdapter?.AttachView(null);
            _searchAdapter?.AttachView(null);
            _conditionalFormattingAdapter?.AttachView(null);
        }

        private void AttachExternalSubscriptions()
        {
            if (!_externalSubscriptionsDetached)
            {
                return;
            }

            if (_boundColumns != null)
            {
                AttachBoundColumns(_boundColumns);
                if (_autoGeneratingColumnOperationCount > 0)
                {
                    _pendingBoundColumnsApply = true;
                }
                else if (!AreMaterializedBoundColumnsCurrent())
                {
                    ApplyBoundColumnsSnapshot();
                }
                else
                {
                    ApplyBoundDisplayIndexes();
                }
            }

            if (_columnDefinitionsSource != null)
            {
                AttachColumnDefinitionsNotifications();
                if (_autoGeneratingColumnOperationCount > 0)
                {
                    _pendingColumnDefinitionsApply = true;
                }
                else if (!AreMaterializedColumnDefinitionsCurrent())
                {
                    ApplyColumnDefinitionsSnapshot();
                }
                else
                {
                    RefreshMaterializedColumnDefinitions();
                    ApplyDefinitionDisplayIndexes(GetAutoGeneratedColumns(), GetDefinitionColumnsInOrder());
                }
            }

            AttachSelectionModelHandlers();

            if (_selectedItemsBinding != null)
            {
                DetachBoundSelectedItems();
                AttachBoundSelectedItems();
                ApplySelectedItemsFromBinding(_selectedItemsBinding);
            }

            if (_selectedCellsBinding != null)
            {
                DetachBoundSelectedCells();
                AttachBoundSelectedCells();
                ApplySelectedCellsFromBinding(_selectedCellsBinding);
            }

            AttachSortingModelHandlers();
            AttachFilteringModelHandlers();
            AttachSearchModelHandlers();
            AttachConditionalFormattingHandlers();
            AttachHierarchicalModelHandlers();
            AttachFastPathOptionsHandlers();

            _externalSubscriptionsDetached = false;
        }

        private void DetachExternalSubscriptions()
        {
            if (_externalSubscriptionsDetached)
            {
                return;
            }

            _externalSubscriptionsDetached = true;

            if (_boundColumns != null)
            {
                DetachBoundColumns(_boundColumns);
            }

            if (_columnDefinitionsSource != null)
            {
                DetachColumnDefinitionsNotifications();
            }

            DetachBoundSelectedItems();
            DetachBoundSelectedCells();

            DetachSelectionModel(preserveSnapshot: true);
            DetachSortingModelHandlers();
            DetachFilteringModelHandlers();
            DetachSearchModelHandlers();
            DetachConditionalFormattingHandlers();
            DetachHierarchicalModelHandlers();
            DetachFastPathOptionsHandlers();
        }

        private bool AreMaterializedBoundColumnsCurrent()
        {
            if (_boundColumns == null)
            {
                return true;
            }

            List<DataGridColumn> expected;
            try
            {
                expected = _boundColumns.ToList();
            }
            catch
            {
                return false;
            }

            var actual = ColumnsInternal
                .Where(column => column is not DataGridFillerColumn && !column.IsAutoGenerated)
                .ToList();

            if (actual.Count != expected.Count)
            {
                return false;
            }

            for (var i = 0; i < expected.Count; i++)
            {
                if (!ReferenceEquals(actual[i], expected[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private bool AreMaterializedColumnDefinitionsCurrent()
        {
            if (_columnDefinitionsSource == null)
            {
                return true;
            }

            List<DataGridColumnDefinition> definitions;
            try
            {
                definitions = _columnDefinitionsSource.ToList();
            }
            catch
            {
                return false;
            }

            var expectedDefinitions = new HashSet<DataGridColumnDefinition>(definitions.Count);
            var expectedColumns = new List<DataGridColumn>(definitions.Count);
            foreach (var definition in definitions)
            {
                if (definition == null || !_columnDefinitionMap.TryGetValue(definition, out var column) || column == null)
                {
                    return false;
                }

                if (!expectedDefinitions.Add(definition))
                {
                    return false;
                }

                expectedColumns.Add(column);
            }

            if (_columnDefinitionMap.Count != expectedDefinitions.Count)
            {
                return false;
            }

            foreach (var definition in _columnDefinitionMap.Keys)
            {
                if (!expectedDefinitions.Contains(definition))
                {
                    return false;
                }
            }

            var actualColumns = ColumnsInternal
                .Where(column =>
                    column is not DataGridFillerColumn &&
                    !column.IsAutoGenerated &&
                    DataGridColumnMetadata.GetDefinition(column) != null)
                .ToList();

            if (actualColumns.Count != expectedColumns.Count)
            {
                return false;
            }

            var actualSet = new HashSet<DataGridColumn>(actualColumns);
            if (actualSet.Count != actualColumns.Count)
            {
                return false;
            }

            foreach (var expectedColumn in expectedColumns)
            {
                if (!actualSet.Remove(expectedColumn))
                {
                    return false;
                }
            }

            return actualSet.Count == 0;
        }

        private void RefreshMaterializedColumnDefinitions()
        {
            if (_columnDefinitionsSource == null)
            {
                return;
            }

            var context = new DataGridColumnDefinitionContext(this);
            foreach (var definition in _columnDefinitionsSource)
            {
                if (definition == null)
                {
                    throw new ArgumentNullException(nameof(definition));
                }

                if (_columnDefinitionMap.TryGetValue(definition, out var column) && column != null)
                {
                    definition.ApplyToColumn(column, context);
                }
            }
        }

        private void DetachBoundColumnsFromGrid()
        {
            if (_boundColumns == null || ColumnsInternal.Count == 0)
            {
                return;
            }

            var boundColumns = new HashSet<DataGridColumn>(_boundColumns);
            if (boundColumns.Count == 0)
            {
                return;
            }

            for (int i = ColumnsInternal.Count - 1; i >= 0; i--)
            {
                var column = ColumnsInternal[i];
                if (column is DataGridFillerColumn)
                {
                    continue;
                }

                if (boundColumns.Contains(column))
                {
                    ColumnsInternal.RemoveAt(i);
                }
            }
        }

        private void AttachSelectionModelHandlers()
        {
            if (_selectionModel == null)
            {
                return;
            }

            _syncingSelectionModel = true;
            try
            {
                if (_selectionModelAdapter == null)
                {
                    _selectionModelAdapter = CreateSelectionModelAdapter(_selectionModel);
                }

                var model = _selectionModelAdapter.Model;
                DetachDetachedSelectionMonitor();
                SyncSelectionModeOnAttach(model);

                WeakEventHandlerManager.Unsubscribe<SelectionModelSelectionChangedEventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.SelectionChanged),
                    SelectionModel_SelectionChanged);
                WeakEventHandlerManager.Subscribe<ISelectionModel, SelectionModelSelectionChangedEventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.SelectionChanged),
                    SelectionModel_SelectionChanged);
                WeakEventHandlerManager.Unsubscribe<EventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.LostSelection),
                    SelectionModel_LostSelection);
                WeakEventHandlerManager.Subscribe<ISelectionModel, EventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.LostSelection),
                    SelectionModel_LostSelection);
                WeakEventHandlerManager.Unsubscribe<SelectionModelIndexesChangedEventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.IndexesChanged),
                    SelectionModel_IndexesChanged);
                WeakEventHandlerManager.Subscribe<ISelectionModel, SelectionModelIndexesChangedEventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.IndexesChanged),
                    SelectionModel_IndexesChanged);
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    model,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    SelectionModel_PropertyChanged);
                WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGrid>(
                    (INotifyPropertyChanged)model,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    SelectionModel_PropertyChanged);
                WeakEventHandlerManager.Unsubscribe<EventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.SourceReset),
                    SelectionModel_SourceReset);
                WeakEventHandlerManager.Subscribe<ISelectionModel, EventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.SourceReset),
                    SelectionModel_SourceReset);

                UpdateSelectionModelSource();
            }
            finally
            {
                _syncingSelectionModel = false;
            }

            UpdateSelectionProxy();

            if (_selectedItemsBinding == null)
            {
                if (ShouldRestoreSelectionSnapshot(_selectionModelAdapter.Model))
                {
                    RestoreSelectionFromSnapshot();
                }
                ApplySelectionFromSelectionModel();
                UpdateSelectionSnapshot();
            }

            _detachedSelectionChanged = false;
        }

        private void SyncSelectionModeOnAttach(ISelectionModel model)
        {
            if (_detachedSelectionMode.HasValue && _detachedSelectionModelSingleSelect.HasValue)
            {
                var modeChanged = _detachedSelectionMode.Value != SelectionMode;
                var modelChanged = _detachedSelectionModelSingleSelect.Value != model.SingleSelect;

                if (!modeChanged && modelChanged)
                {
                    var targetMode = model.SingleSelect
                        ? DataGridSelectionMode.Single
                        : DataGridSelectionMode.Extended;

                    if (SelectionMode != targetMode)
                    {
                        SetValueNoCallback(SelectionModeProperty, targetMode);
                    }
                }
            }

            model.SingleSelect = SelectionMode == DataGridSelectionMode.Single;
            _detachedSelectionMode = null;
            _detachedSelectionModelSingleSelect = null;
        }

        private void AttachDetachedSelectionMonitor(ISelectionModel model)
        {
            if (model == null)
            {
                return;
            }

            if (_detachedSelectionMonitor != null
                && ReferenceEquals(_detachedSelectionMonitor.Model, model))
            {
                return;
            }

            DetachDetachedSelectionMonitor();
            _detachedSelectionMonitor = new DetachedSelectionMonitor(this, model);
        }

        private void DetachDetachedSelectionMonitor()
        {
            if (_detachedSelectionMonitor == null)
            {
                return;
            }

            _detachedSelectionMonitor.Dispose();
            _detachedSelectionMonitor = null;
        }

        private void DetachedSelectionModel_SelectionChanged(object sender, SelectionModelSelectionChangedEventArgs e)
        {
            MarkDetachedSelectionChanged();
        }

        private void DetachedSelectionModel_IndexesChanged(object sender, SelectionModelIndexesChangedEventArgs e)
        {
            MarkDetachedSelectionChanged();
        }

        private void DetachedSelectionModel_LostSelection(object sender, EventArgs e)
        {
            MarkDetachedSelectionChanged();
        }

        private void MarkDetachedSelectionChanged()
        {
            _detachedSelectionChanged = true;
        }

        private sealed class DetachedSelectionMonitor : IDisposable
        {
            private readonly WeakReference<DataGrid> _owner;
            private ISelectionModel _model;
            private readonly EventHandler<SelectionModelSelectionChangedEventArgs> _selectionChanged;
            private readonly EventHandler<SelectionModelIndexesChangedEventArgs> _indexesChanged;
            private readonly EventHandler _lostSelection;

            public DetachedSelectionMonitor(DataGrid owner, ISelectionModel model)
            {
                _owner = new WeakReference<DataGrid>(owner ?? throw new ArgumentNullException(nameof(owner)));
                _model = model ?? throw new ArgumentNullException(nameof(model));
                _selectionChanged = OnSelectionChanged;
                _indexesChanged = OnIndexesChanged;
                _lostSelection = OnLostSelection;

                _model.SelectionChanged += _selectionChanged;
                _model.IndexesChanged += _indexesChanged;
                _model.LostSelection += _lostSelection;
            }

            public ISelectionModel Model => _model;

            private void OnSelectionChanged(object sender, SelectionModelSelectionChangedEventArgs e)
            {
                if (TryGetOwner(out var owner))
                {
                    owner.MarkDetachedSelectionChanged();
                }
            }

            private void OnIndexesChanged(object sender, SelectionModelIndexesChangedEventArgs e)
            {
                if (TryGetOwner(out var owner))
                {
                    owner.MarkDetachedSelectionChanged();
                }
            }

            private void OnLostSelection(object sender, EventArgs e)
            {
                if (TryGetOwner(out var owner))
                {
                    owner.MarkDetachedSelectionChanged();
                }
            }

            private bool TryGetOwner(out DataGrid owner)
            {
                if (_owner.TryGetTarget(out owner))
                {
                    return true;
                }

                Dispose();
                return false;
            }

            public void Dispose()
            {
                if (_model == null)
                {
                    return;
                }

                _model.SelectionChanged -= _selectionChanged;
                _model.IndexesChanged -= _indexesChanged;
                _model.LostSelection -= _lostSelection;
                _model = null;
            }
        }

        private bool ShouldRestoreSelectionSnapshot(ISelectionModel model)
        {
            if (_selectionModelSnapshot == null || _selectionModelSnapshot.Count == 0)
            {
                return false;
            }

            if (_detachedSelectionChanged)
            {
                return false;
            }

            if (HasInvalidSelectionIndexes(model))
            {
                return true;
            }

            var selected = model.SelectedIndexes;
            if (selected is { Count: > 0 } || model.SelectedIndex >= 0)
            {
                return false;
            }

            return true;
        }

        private void AttachSortingModelHandlers()
        {
            if (_sortingModel == null)
            {
                return;
            }

            WeakEventHandlerManager.Unsubscribe<SortingChangedEventArgs, DataGrid>(
                _sortingModel,
                nameof(ISortingModel.SortingChanged),
                SortingModel_SortingChanged);
            WeakEventHandlerManager.Subscribe<ISortingModel, SortingChangedEventArgs, DataGrid>(
                _sortingModel,
                nameof(ISortingModel.SortingChanged),
                SortingModel_SortingChanged);

            if (_sortingAdapter == null)
            {
                _sortingAdapter = CreateSortingAdapter(_sortingModel);
            }
        }

        private void DetachSortingModelHandlers()
        {
            if (_sortingModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<SortingChangedEventArgs, DataGrid>(
                    _sortingModel,
                    nameof(ISortingModel.SortingChanged),
                    SortingModel_SortingChanged);
            }
        }

        private void AttachFilteringModelHandlers()
        {
            if (_filteringModel == null)
            {
                return;
            }

            WeakEventHandlerManager.Unsubscribe<FilteringChangedEventArgs, DataGrid>(
                _filteringModel,
                nameof(IFilteringModel.FilteringChanged),
                FilteringModel_FilteringChanged);
            WeakEventHandlerManager.Subscribe<IFilteringModel, FilteringChangedEventArgs, DataGrid>(
                _filteringModel,
                nameof(IFilteringModel.FilteringChanged),
                FilteringModel_FilteringChanged);
            WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                _filteringModel,
                nameof(INotifyPropertyChanged.PropertyChanged),
                FilteringModel_PropertyChanged);
            WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGrid>(
                (INotifyPropertyChanged)_filteringModel,
                nameof(INotifyPropertyChanged.PropertyChanged),
                FilteringModel_PropertyChanged);

            if (_filteringAdapter == null)
            {
                _filteringAdapter = CreateFilteringAdapter(_filteringModel);
            }
        }

        private void DetachFilteringModelHandlers()
        {
            if (_filteringModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<FilteringChangedEventArgs, DataGrid>(
                    _filteringModel,
                    nameof(IFilteringModel.FilteringChanged),
                    FilteringModel_FilteringChanged);
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    _filteringModel,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    FilteringModel_PropertyChanged);
            }
        }

        private void AttachSearchModelHandlers()
        {
            if (_searchModel == null)
            {
                return;
            }

            WeakEventHandlerManager.Unsubscribe<SearchResultsChangedEventArgs, DataGrid>(
                _searchModel,
                nameof(ISearchModel.ResultsChanged),
                SearchModel_ResultsChanged);
            WeakEventHandlerManager.Subscribe<ISearchModel, SearchResultsChangedEventArgs, DataGrid>(
                _searchModel,
                nameof(ISearchModel.ResultsChanged),
                SearchModel_ResultsChanged);
            WeakEventHandlerManager.Unsubscribe<SearchCurrentChangedEventArgs, DataGrid>(
                _searchModel,
                nameof(ISearchModel.CurrentChanged),
                SearchModel_CurrentChanged);
            WeakEventHandlerManager.Subscribe<ISearchModel, SearchCurrentChangedEventArgs, DataGrid>(
                _searchModel,
                nameof(ISearchModel.CurrentChanged),
                SearchModel_CurrentChanged);
            WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                _searchModel,
                nameof(INotifyPropertyChanged.PropertyChanged),
                SearchModel_PropertyChanged);
            WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGrid>(
                (INotifyPropertyChanged)_searchModel,
                nameof(INotifyPropertyChanged.PropertyChanged),
                SearchModel_PropertyChanged);

            if (_searchAdapter == null)
            {
                _searchAdapter = CreateSearchAdapter(_searchModel);
            }
        }

        private void DetachSearchModelHandlers()
        {
            if (_searchModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<SearchResultsChangedEventArgs, DataGrid>(
                    _searchModel,
                    nameof(ISearchModel.ResultsChanged),
                    SearchModel_ResultsChanged);
                WeakEventHandlerManager.Unsubscribe<SearchCurrentChangedEventArgs, DataGrid>(
                    _searchModel,
                    nameof(ISearchModel.CurrentChanged),
                    SearchModel_CurrentChanged);
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    _searchModel,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    SearchModel_PropertyChanged);
            }
        }

        private void AttachConditionalFormattingHandlers()
        {
            if (_conditionalFormattingModel == null)
            {
                return;
            }

            if (_conditionalFormattingAdapter == null)
            {
                _conditionalFormattingAdapter = CreateConditionalFormattingAdapter(_conditionalFormattingModel);
            }

            _conditionalFormattingAdapter.FormattingChanged -= ConditionalFormattingAdapter_FormattingChanged;
            _conditionalFormattingAdapter.FormattingChanged += ConditionalFormattingAdapter_FormattingChanged;
        }

        private void DetachConditionalFormattingHandlers()
        {
            if (_conditionalFormattingAdapter != null)
            {
                _conditionalFormattingAdapter.FormattingChanged -= ConditionalFormattingAdapter_FormattingChanged;
            }
        }

        private void AttachHierarchicalModelHandlers()
        {
            if (_hierarchicalModel == null)
            {
                return;
            }

            WeakEventHandlerManager.Unsubscribe<FlattenedChangedEventArgs, DataGrid>(
                _hierarchicalModel,
                nameof(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel.FlattenedChanged),
                HierarchicalAdapter_FlattenedChanged);
            WeakEventHandlerManager.Subscribe<Avalonia.Controls.DataGridHierarchical.IHierarchicalModel, FlattenedChangedEventArgs, DataGrid>(
                _hierarchicalModel,
                nameof(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel.FlattenedChanged),
                HierarchicalAdapter_FlattenedChanged);

            if (_hierarchicalAdapter == null)
            {
                _hierarchicalAdapter = CreateHierarchicalAdapter(_hierarchicalModel);
            }

            EnsureHierarchicalItemsSource();
            UpdateSelectionProxy();
        }

        private void DetachHierarchicalModelHandlers()
        {
            if (_hierarchicalAdapter != null)
            {
                _hierarchicalAdapter.FlattenedChanged -= HierarchicalAdapter_FlattenedChanged;
                _hierarchicalAdapter.Dispose();
                _hierarchicalAdapter = null;
            }

            if (_hierarchicalModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<FlattenedChangedEventArgs, DataGrid>(
                    _hierarchicalModel,
                    nameof(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel.FlattenedChanged),
                    HierarchicalAdapter_FlattenedChanged);
            }
        }

        private void AttachFastPathOptionsHandlers()
        {
            if (_fastPathOptions == null)
            {
                return;
            }

            WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                _fastPathOptions,
                nameof(INotifyPropertyChanged.PropertyChanged),
                FastPathOptions_PropertyChanged);
            WeakEventHandlerManager.Subscribe<DataGridFastPathOptions, PropertyChangedEventArgs, DataGrid>(
                _fastPathOptions,
                nameof(INotifyPropertyChanged.PropertyChanged),
                FastPathOptions_PropertyChanged);
        }

        private void DetachFastPathOptionsHandlers()
        {
            if (_fastPathOptions != null)
            {
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    _fastPathOptions,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    FastPathOptions_PropertyChanged);
            }
        }

        internal void RefreshColumnSortStates()
        {
            if (ColumnsItemsInternal == null)
            {
                return;
            }

            foreach (DataGridColumn column in ColumnsItemsInternal)
            {
                column?.HeaderCell?.UpdatePseudoClasses();
            }
        }

        internal void RefreshColumnFilterStates()
        {
            if (ColumnsItemsInternal == null)
            {
                return;
            }

            foreach (DataGridColumn column in ColumnsItemsInternal)
            {
                column?.HeaderCell?.UpdatePseudoClasses();
            }
        }

        internal bool TryGetSearchCellState(int rowIndex, DataGridColumn column, out bool isMatch, out bool isCurrent)
        {
            isMatch = false;
            isCurrent = false;

            if (_searchModel == null || _searchModel.HighlightMode == SearchHighlightMode.None)
            {
                return false;
            }

            if (rowIndex < 0 || column == null)
            {
                return false;
            }

            var key = new SearchCellKey(rowIndex, column);
            isMatch = _searchResultsMap.ContainsKey(key);

            if (_searchModel.HighlightCurrent && _currentSearchCell.HasValue)
            {
                isCurrent = _currentSearchCell.Value.Equals(key) && isMatch;
            }

            return isMatch || isCurrent;
        }

        private bool TryGetSearchResult(int rowIndex, DataGridColumn column, out SearchResult result)
        {
            if (rowIndex < 0 || column == null)
            {
                result = null;
                return false;
            }

            return _searchResultsMap.TryGetValue(new SearchCellKey(rowIndex, column), out result);
        }

        private void UpdateSearchResults(IReadOnlyList<SearchResult> results)
        {
            _searchResultsMap.Clear();
            _searchRowMatches.Clear();

            if (results != null)
            {
                foreach (var result in results)
                {
                    if (result == null)
                    {
                        continue;
                    }

                    var column = ResolveSearchColumn(result);
                    if (column == null)
                    {
                        continue;
                    }

                    var key = new SearchCellKey(result.RowIndex, column);
                    if (!_searchResultsMap.ContainsKey(key))
                    {
                        _searchResultsMap[key] = result;
                    }

                    _searchRowMatches.Add(result.RowIndex);
                }
            }

            RefreshSearchStates();
        }

        private void UpdateCurrentSearchResult(SearchResult result)
        {
            _currentSearchCell = BuildSearchKey(result);

            if (result == null)
            {
                RefreshSearchStates();
                return;
            }

            var column = ResolveSearchColumn(result);
            if (column == null)
            {
                RefreshSearchStates();
                return;
            }

            if (IsAttachedToVisualTree)
            {
                var slot = SlotFromRowIndex(result.RowIndex);
                if (slot >= 0 && !IsSlotOutOfBounds(slot))
                {
                    if (!_suppressSearchScroll)
                    {
                        ScrollIntoView(result.Item, column);
                    }

                    if (_searchModel?.UpdateSelectionOnNavigate == true)
                    {
                        UpdateSelectionAndCurrency(column.Index, slot, DataGridSelectionAction.SelectCurrent, scrollIntoView: false);
                    }
                }
            }

            RefreshSearchStates();
        }

        private void RefreshSearchStates()
        {
            if (_rowsPresenter == null || _searchModel == null)
            {
                return;
            }

            var highlightMode = _searchModel.HighlightMode;
            bool highlightMatches = highlightMode != SearchHighlightMode.None;
            bool highlightCurrent = highlightMatches && _searchModel.HighlightCurrent;

            foreach (Control element in DisplayData.GetScrollingRows())
            {
                if (element is not DataGridRow row)
                {
                    continue;
                }

                UpdateSearchStatesForRow(row, highlightMode, highlightMatches, highlightCurrent);
            }
        }

        private void UpdateSearchStatesForRow(
            DataGridRow row,
            SearchHighlightMode highlightMode,
            bool highlightMatches,
            bool highlightCurrent)
        {
            if (row == null)
            {
                return;
            }

            var rowIndex = row.Index;
            bool rowHasMatch = highlightMatches && _searchRowMatches.Contains(rowIndex);
            bool rowIsCurrent = highlightCurrent && _currentSearchCell.HasValue
                && _currentSearchCell.Value.RowIndex == rowIndex
                && _searchResultsMap.ContainsKey(_currentSearchCell.Value);

            row.UpdateSearchPseudoClasses(rowHasMatch, rowIsCurrent);

            if (row.Cells == null)
            {
                return;
            }

            foreach (DataGridCell cell in row.Cells)
            {
                if (cell?.OwningColumn == null)
                {
                    continue;
                }

                SearchResult result = null;
                bool cellHasMatch = highlightMatches && TryGetSearchResult(rowIndex, cell.OwningColumn, out result);
                bool cellIsCurrent = highlightCurrent && _currentSearchCell.HasValue
                    && _currentSearchCell.Value.Equals(new SearchCellKey(rowIndex, cell.OwningColumn))
                    && cellHasMatch;

                cell.UpdatePseudoClasses();
                UpdateSearchTextPresenter(cell, result, cellIsCurrent, highlightMode);
            }
        }

        private void UpdateSearchTextPresenter(
            DataGridCell cell,
            SearchResult result,
            bool isCurrent,
            SearchHighlightMode highlightMode)
        {
            if (cell?.Content is not DataGridSearchTextBlock textBlock)
            {
                return;
            }

            textBlock.HighlightMode = highlightMode;

            if (highlightMode == SearchHighlightMode.TextAndCell && result != null && result.Matches.Count > 0)
            {
                textBlock.SearchText = result.Text;
                textBlock.SearchMatches = result.Matches;
                textBlock.IsSearchCurrent = isCurrent;
            }
            else
            {
                textBlock.SearchText = null;
                textBlock.SearchMatches = Array.Empty<SearchMatch>();
                textBlock.IsSearchCurrent = false;
            }
        }

        private SearchCellKey? BuildSearchKey(SearchResult result)
        {
            if (result == null)
            {
                return null;
            }

            var column = ResolveSearchColumn(result);
            if (column == null)
            {
                return null;
            }

            return new SearchCellKey(result.RowIndex, column);
        }

        private DataGridColumn ResolveSearchColumn(SearchResult result)
        {
            if (result == null)
            {
                return null;
            }

            if (result.ColumnId is DataGridColumn column)
            {
                return column;
            }

            if (result.ColumnId is DataGridColumnDefinition definition)
            {
                return FindColumnByDefinition(definition);
            }

            if (result.ColumnId is string path)
            {
                return FindColumnBySearchPath(path);
            }

            if (result.ColumnIndex >= 0 && ColumnsItemsInternal != null && result.ColumnIndex < ColumnsItemsInternal.Count)
            {
                return ColumnsItemsInternal[result.ColumnIndex];
            }

            return null;
        }

        private DataGridColumn FindColumnBySearchPath(string path)
        {
            if (ColumnsItemsInternal == null || string.IsNullOrEmpty(path))
            {
                return null;
            }

            foreach (var column in ColumnsItemsInternal)
            {
                if (column == null)
                {
                    continue;
                }

                var searchPath = DataGridColumnSearch.GetSearchMemberPath(column);
                if (!string.IsNullOrEmpty(searchPath) &&
                    string.Equals(searchPath, path, StringComparison.Ordinal))
                {
                    return column;
                }

                var propertyPath = column.GetSortPropertyName();
                if (!string.IsNullOrEmpty(propertyPath) &&
                    string.Equals(propertyPath, path, StringComparison.Ordinal))
                {
                    return column;
                }
            }

            return null;
        }

        private void SetSortingModel(ISortingModel model, bool initializing = false)
        {
            var oldModel = _sortingModel;
            var newModel = model ?? CreateSortingModel();

            if (ReferenceEquals(_sortingModel, newModel))
            {
                return;
            }

            bool ownsViewSorts = oldModel?.OwnsViewSorts ?? newModel.OwnsViewSorts;
            bool multiSort = oldModel?.MultiSort ?? newModel.MultiSort;
            var cycleMode = oldModel?.CycleMode ?? newModel.CycleMode;

            _sortingAdapter?.Dispose();
            _sortingAdapter = null;

            if (oldModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<SortingChangedEventArgs, DataGrid>(
                    oldModel,
                    nameof(ISortingModel.SortingChanged),
                    SortingModel_SortingChanged);
            }

            _sortingModel = newModel;
            _sortingModel.MultiSort = multiSort;
            _sortingModel.CycleMode = cycleMode;
            _sortingModel.OwnsViewSorts = ownsViewSorts;
            WeakEventHandlerManager.Subscribe<ISortingModel, SortingChangedEventArgs, DataGrid>(
                _sortingModel,
                nameof(ISortingModel.SortingChanged),
                SortingModel_SortingChanged);

            _sortingAdapter = CreateSortingAdapter(_sortingModel);

            if (!initializing)
            {
                UpdateSortingAdapterView();
            }

            SyncColumnSortDirectionsFromModel();
            RaisePropertyChanged(SortingModelProperty, oldModel, _sortingModel);
        }

        private void SetFilteringModel(Avalonia.Controls.DataGridFiltering.IFilteringModel model, bool initializing = false)
        {
            var oldModel = _filteringModel;
            var newModel = model ?? CreateFilteringModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            bool ownsView = model != null
                ? newModel.OwnsViewFilter
                : oldModel?.OwnsViewFilter ?? newModel.OwnsViewFilter;

            _filteringAdapter?.Dispose();
            _filteringAdapter = null;

            if (oldModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<FilteringChangedEventArgs, DataGrid>(
                    oldModel,
                    nameof(IFilteringModel.FilteringChanged),
                    FilteringModel_FilteringChanged);
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    oldModel,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    FilteringModel_PropertyChanged);
            }

            if (_filteringModelInteraction != null)
            {
                WeakEventHandlerManager.Unsubscribe<Avalonia.Controls.DataGridFiltering.FilteringModelInteractionEventArgs, DataGrid>(
                    _filteringModelInteraction,
                    nameof(Avalonia.Controls.DataGridFiltering.IFilteringModelInteraction.ShowFilterFlyoutRequested),
                    FilteringModel_ShowFilterFlyoutRequested);
                _filteringModelInteraction = null;
            }

            _filteringModel = newModel;
            _filteringModel.OwnsViewFilter = ownsView;
            WeakEventHandlerManager.Subscribe<IFilteringModel, FilteringChangedEventArgs, DataGrid>(
                _filteringModel,
                nameof(IFilteringModel.FilteringChanged),
                FilteringModel_FilteringChanged);
            WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGrid>(
                (INotifyPropertyChanged)_filteringModel,
                nameof(INotifyPropertyChanged.PropertyChanged),
                FilteringModel_PropertyChanged);

            if (_filteringModel is Avalonia.Controls.DataGridFiltering.IFilteringModelInteraction interaction)
            {
                _filteringModelInteraction = interaction;
                WeakEventHandlerManager.Subscribe<Avalonia.Controls.DataGridFiltering.IFilteringModelInteraction, Avalonia.Controls.DataGridFiltering.FilteringModelInteractionEventArgs, DataGrid>(
                    _filteringModelInteraction,
                    nameof(Avalonia.Controls.DataGridFiltering.IFilteringModelInteraction.ShowFilterFlyoutRequested),
                    FilteringModel_ShowFilterFlyoutRequested);
            }

            _filteringAdapter = CreateFilteringAdapter(_filteringModel);

            if (!initializing)
            {
                UpdateFilteringAdapterView();
            }

            RaisePropertyChanged(FilteringModelProperty, oldModel, _filteringModel);
        }

        private void FilteringModel_ShowFilterFlyoutRequested(object? sender, Avalonia.Controls.DataGridFiltering.FilteringModelInteractionEventArgs e)
        {
            TryShowFilterFlyout(e.ColumnId);
        }

        private void SetSearchModel(ISearchModel model, bool initializing = false)
        {
            var oldModel = _searchModel;
            var newModel = model ?? CreateSearchModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            var highlightMode = oldModel?.HighlightMode ?? newModel.HighlightMode;
            var highlightCurrent = oldModel?.HighlightCurrent ?? newModel.HighlightCurrent;
            var updateSelection = oldModel?.UpdateSelectionOnNavigate ?? newModel.UpdateSelectionOnNavigate;
            var wrapNavigation = oldModel?.WrapNavigation ?? newModel.WrapNavigation;

            _searchAdapter?.Dispose();
            _searchAdapter = null;

            if (oldModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<SearchResultsChangedEventArgs, DataGrid>(
                    oldModel,
                    nameof(ISearchModel.ResultsChanged),
                    SearchModel_ResultsChanged);
                WeakEventHandlerManager.Unsubscribe<SearchCurrentChangedEventArgs, DataGrid>(
                    oldModel,
                    nameof(ISearchModel.CurrentChanged),
                    SearchModel_CurrentChanged);
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    oldModel,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    SearchModel_PropertyChanged);
            }

            _searchModel = newModel;
            _searchModel.HighlightMode = highlightMode;
            _searchModel.HighlightCurrent = highlightCurrent;
            _searchModel.UpdateSelectionOnNavigate = updateSelection;
            _searchModel.WrapNavigation = wrapNavigation;

            WeakEventHandlerManager.Subscribe<ISearchModel, SearchResultsChangedEventArgs, DataGrid>(
                _searchModel,
                nameof(ISearchModel.ResultsChanged),
                SearchModel_ResultsChanged);
            WeakEventHandlerManager.Subscribe<ISearchModel, SearchCurrentChangedEventArgs, DataGrid>(
                _searchModel,
                nameof(ISearchModel.CurrentChanged),
                SearchModel_CurrentChanged);
            WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, DataGrid>(
                (INotifyPropertyChanged)_searchModel,
                nameof(INotifyPropertyChanged.PropertyChanged),
                SearchModel_PropertyChanged);

            _searchAdapter = CreateSearchAdapter(_searchModel);

            if (!initializing)
            {
                UpdateSearchAdapterView();
            }

            RefreshSearchStates();
            RaisePropertyChanged(SearchModelProperty, oldModel, _searchModel);
        }

        private void SetConditionalFormattingModel(
            Avalonia.Controls.DataGridConditionalFormatting.IConditionalFormattingModel model,
            bool initializing = false)
        {
            var oldModel = _conditionalFormattingModel;
            var newModel = model ?? CreateConditionalFormattingModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            if (_conditionalFormattingAdapter != null)
            {
                _conditionalFormattingAdapter.FormattingChanged -= ConditionalFormattingAdapter_FormattingChanged;
                _conditionalFormattingAdapter.Dispose();
            }
            _conditionalFormattingAdapter = null;

            _conditionalFormattingModel = newModel;

            _conditionalFormattingAdapter = CreateConditionalFormattingAdapter(_conditionalFormattingModel);
            _conditionalFormattingAdapter.FormattingChanged += ConditionalFormattingAdapter_FormattingChanged;

            if (!initializing)
            {
                UpdateConditionalFormattingAdapterView();
            }

            RefreshConditionalFormatting();
            RaisePropertyChanged(ConditionalFormattingModelProperty, oldModel, _conditionalFormattingModel);
        }

        private void SetFormulaModel(
            Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel model,
            bool initializing = false)
        {
            var oldModel = _formulaModel;
            var newModel = model ?? CreateFormulaModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            if (oldModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<Avalonia.Controls.DataGridFormulas.DataGridFormulaInvalidatedEventArgs, DataGrid>(
                    oldModel,
                    nameof(Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel.Invalidated),
                    FormulaModel_Invalidated);
                oldModel.Detach();
            }

            _formulaModel = newModel;

            if (_formulaModel != null)
            {
                _formulaModel.Attach(this);
                WeakEventHandlerManager.Subscribe<Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel, Avalonia.Controls.DataGridFormulas.DataGridFormulaInvalidatedEventArgs, DataGrid>(
                    _formulaModel,
                    nameof(Avalonia.Controls.DataGridFormulas.IDataGridFormulaModel.Invalidated),
                    FormulaModel_Invalidated);
            }

            if (!initializing)
            {
                RefreshRowsAndColumns(clearRows: false);
            }

            RaisePropertyChanged(FormulaModelProperty, oldModel, _formulaModel);
        }

        private void FormulaModel_Invalidated(object sender, Avalonia.Controls.DataGridFormulas.DataGridFormulaInvalidatedEventArgs e)
        {
            if (_formulaModel is Avalonia.Controls.DataGridFormulas.DataGridFormulaModel model && !model.HasFormulas)
            {
                return;
            }

            if (e.RequiresRefresh)
            {
                RefreshRowsAndColumns(clearRows: false);
                return;
            }

            InvalidateRowsMeasure(invalidateIndividualElements: true);
        }

        private void ConditionalFormattingAdapter_FormattingChanged(object sender, EventArgs e)
        {
            RefreshVirtualCellBackendAfterColumnsChanged();
            RefreshConditionalFormatting();
        }

        private void SetFillModel(IDataGridFillModel model)
        {
            var oldModel = _fillModel;
            var newModel = model ?? CreateFillModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            _fillModel = newModel;
            RaisePropertyChanged(FillModelProperty, oldModel, _fillModel);
        }

        private void SetRangeInteractionModel(IDataGridRangeInteractionModel model)
        {
            var oldModel = _rangeInteractionModel;
            var newModel = model ?? CreateRangeInteractionModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            _rangeInteractionModel = newModel;
            RaisePropertyChanged(RangeInteractionModelProperty, oldModel, _rangeInteractionModel);
        }

        private void SetClipboardImportModel(Avalonia.Controls.DataGridClipboard.IDataGridClipboardImportModel model)
        {
            var oldModel = _clipboardImportModel;
            var newModel = model ?? CreateClipboardImportModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            _clipboardImportModel = newModel;
            RaisePropertyChanged(ClipboardImportModelProperty, oldModel, _clipboardImportModel);
        }

        private void SetEditingInteractionModel(Avalonia.Controls.DataGridEditing.IDataGridEditingInteractionModel model)
        {
            var oldModel = _editingInteractionModel;
            var newModel = model ?? CreateEditingInteractionModel();

            if (ReferenceEquals(oldModel, newModel))
            {
                return;
            }

            _editingInteractionModel = newModel;
            RaisePropertyChanged(EditingInteractionModelProperty, oldModel, _editingInteractionModel);
        }

        private void FilteringModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Avalonia.Controls.DataGridFiltering.IFilteringModel.OwnsViewFilter))
            {
                _filteringAdapter?.AttachView(DataConnection?.CollectionView);
            }
        }

        private void SetHierarchicalModel(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel model, bool initializing = false)
        {
            var oldModel = _hierarchicalModel;
            var newModel = model ?? CreateHierarchicalModel();

            if (ReferenceEquals(_hierarchicalModel, newModel))
            {
                return;
            }

            if (_hierarchicalAdapter != null)
            {
                _hierarchicalAdapter.FlattenedChanged -= HierarchicalAdapter_FlattenedChanged;
                _hierarchicalAdapter.Dispose();
                _hierarchicalAdapter = null;
            }

            if (_hierarchicalModel != null)
            {
                WeakEventHandlerManager.Unsubscribe<FlattenedChangedEventArgs, DataGrid>(
                    _hierarchicalModel,
                    nameof(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel.FlattenedChanged),
                    HierarchicalAdapter_FlattenedChanged);
            }

            _hierarchicalModel = newModel;

            if (_hierarchicalModel != null)
            {
                WeakEventHandlerManager.Subscribe<Avalonia.Controls.DataGridHierarchical.IHierarchicalModel, FlattenedChangedEventArgs, DataGrid>(
                    _hierarchicalModel,
                    nameof(Avalonia.Controls.DataGridHierarchical.IHierarchicalModel.FlattenedChanged),
                    HierarchicalAdapter_FlattenedChanged);
                _hierarchicalAdapter = CreateHierarchicalAdapter(_hierarchicalModel);
            }

            var descriptorSnapshot = _sortingModel?.Descriptors?.ToList();
            var ownsViewSorts = _sortingModel?.OwnsViewSorts ?? true;

            EnsureHierarchicalItemsSource();
            UpdateSelectionProxy();
            if (_filteringModel != null)
            {
                _filteringAdapter?.Dispose();
                _filteringAdapter = CreateFilteringAdapter(_filteringModel);
                UpdateFilteringAdapterView();
            }
            RecreateSortingAdapter(descriptorSnapshot, ownsViewSorts);
            RaisePropertyChanged(HierarchicalModelProperty, oldModel, _hierarchicalModel);
        }

        internal SortingDescriptor GetSortingDescriptorForColumn(DataGridColumn column)
        {
            if (column == null || _sortingModel == null)
            {
                return null;
            }

            foreach (var descriptor in _sortingModel.Descriptors)
            {
                if (DataGridColumnMetadata.MatchesColumnId(column, descriptor.ColumnId))
                {
                    return descriptor;
                }

                if (!string.IsNullOrEmpty(descriptor.PropertyPath))
                {
                    var propertyName = column.GetSortPropertyName();
                    if (!string.IsNullOrEmpty(propertyName) &&
                        string.Equals(descriptor.PropertyPath, propertyName, StringComparison.Ordinal))
                    {
                        return descriptor;
                    }
                }
            }

            return null;
        }

        internal ListSortDirection? GetColumnSortDirection(DataGridColumn column)
        {
            return GetSortingDescriptorForColumn(column)?.Direction;
        }

        internal void OnColumnSortDirectionChanged(DataGridColumn column, ListSortDirection? direction)
        {
            if (_sortingModel == null || _syncingColumnSortDirection)
            {
                return;
            }

            if (ColumnsInternal != null &&
                (column == ColumnsInternal.FillerColumn || column == ColumnsInternal.RowGroupSpacerColumn))
            {
                return;
            }

            ApplyColumnSortDirection(column, direction);
        }

        internal void OnColumnCustomSortComparerChanged(DataGridColumn column)
        {
            if (_sortingModel == null || _syncingColumnSortDirection)
            {
                return;
            }

            var direction = GetColumnSortDirection(column);
            if (direction.HasValue || column.SortDirection.HasValue)
            {
                ApplyColumnSortDirection(column, column.SortDirection ?? direction);
                SyncColumnSortDirectionsFromModel();
            }
        }

        internal void InitializeColumnSortDirection(DataGridColumn column)
        {
            if (column == null || _sortingModel == null)
            {
                return;
            }

            var descriptor = GetSortingDescriptorForColumn(column);
            if (descriptor != null)
            {
                SetColumnSortDirectionValue(column, descriptor.Direction);
                return;
            }

            if (column.SortDirection.HasValue)
            {
                ApplyColumnSortDirection(column, column.SortDirection);
            }
            else
            {
                SetColumnSortDirectionValue(column, null);
            }
        }

        private void ApplyColumnSortDirection(DataGridColumn column, ListSortDirection? direction)
        {
            if (column == null || _sortingModel == null)
            {
                return;
            }

            if (ColumnsInternal != null &&
                (column == ColumnsInternal.FillerColumn || column == ColumnsInternal.RowGroupSpacerColumn))
            {
                return;
            }

            if (direction.HasValue)
            {
                var descriptor = CreateSortingDescriptorForColumn(column, direction.Value);
                if (descriptor == null)
                {
                    SetColumnSortDirectionValue(column, null);
                    return;
                }

                _sortingModel.SetOrUpdate(descriptor);
            }
            else
            {
                var existing = GetSortingDescriptorForColumn(column);
                if (existing != null)
                {
                    _sortingModel.Remove(existing.ColumnId);
                }
                else
                {
                    _sortingModel.Remove(column);
                }
            }
        }

        private SortingDescriptor CreateSortingDescriptorForColumn(DataGridColumn column, ListSortDirection direction)
        {
            if (column == null)
            {
                return null;
            }

            var existing = GetSortingDescriptorForColumn(column);
            var viewCulture = (DataConnection?.CollectionView as IDataGridCollectionView)?.Culture;
            var culture = viewCulture ?? existing?.Culture ?? CultureInfo.InvariantCulture;
            var propertyPath = column.GetSortPropertyName();
            var columnId = existing?.ColumnId ?? DataGridColumnMetadata.GetColumnId(column);

            if (string.IsNullOrEmpty(propertyPath))
            {
                propertyPath = existing?.PropertyPath;
            }

            if (column.CustomSortComparer != null)
            {
                return new SortingDescriptor(columnId, direction, propertyPath, column.CustomSortComparer, culture);
            }

            var directionalComparer = GetDirectionalComparer(column, direction);
            if (directionalComparer != null)
            {
                return new SortingDescriptor(columnId, direction, propertyPath, directionalComparer, culture);
            }

            var sortValueComparer = DataGridColumnSort.GetValueComparer(column);
            var sortAccessor = DataGridColumnSort.GetValueAccessor(column);
            if (sortAccessor != null || sortValueComparer != null)
            {
                var resolvedAccessor = sortAccessor ?? DataGridColumnMetadata.ResolveValueAccessor(column, propertyPath);
                if (resolvedAccessor != null)
                {
                    var resolvedComparer = DataGridColumnValueAccessorComparer.Create(resolvedAccessor, culture, sortValueComparer);
                    return new SortingDescriptor(columnId, direction, propertyPath, resolvedComparer, culture);
                }
            }

            var comparer = existing?.Comparer;
            if (comparer == null)
            {
                var accessor = DataGridColumnMetadata.ResolveValueAccessor(column, propertyPath);
                if (accessor != null)
                {
                    comparer = DataGridColumnValueAccessorComparer.Create(accessor, culture);
                }
            }

            if (comparer == null && string.IsNullOrEmpty(propertyPath))
            {
                return null;
            }

            return new SortingDescriptor(columnId, direction, propertyPath, comparer, culture);
        }

        private IComparer GetDirectionalComparer(DataGridColumn column, ListSortDirection direction)
        {
            if (column == null)
            {
                return null;
            }

            if (direction == ListSortDirection.Ascending)
            {
                return DataGridColumnSort.GetAscendingComparer(column);
            }

            if (direction == ListSortDirection.Descending)
            {
                var comparer = DataGridColumnSort.GetDescendingComparer(column);
                if (comparer != null)
                {
                    return new DataGridInvertedComparer(comparer);
                }
            }

            return null;
        }

        private void SetColumnSortDirectionValue(DataGridColumn column, ListSortDirection? direction)
        {
            if (column == null)
            {
                return;
            }

            _syncingColumnSortDirection = true;
            try
            {
                column.SetCurrentValue(DataGridColumn.SortDirectionProperty, direction);
            }
            finally
            {
                _syncingColumnSortDirection = false;
            }
        }

        private void SyncColumnSortDirectionsFromModel()
        {
            if (_sortingModel == null || ColumnsItemsInternal == null)
            {
                return;
            }

            _syncingColumnSortDirection = true;
            try
            {
                foreach (var column in ColumnsItemsInternal)
                {
                    if (column == null ||
                        column == ColumnsInternal.FillerColumn ||
                        column == ColumnsInternal.RowGroupSpacerColumn)
                    {
                        continue;
                    }

                    var descriptor = GetSortingDescriptorForColumn(column);
                    column.SetCurrentValue(DataGridColumn.SortDirectionProperty, descriptor?.Direction);
                }
            }
            finally
            {
                _syncingColumnSortDirection = false;
            }
        }

        internal Avalonia.Controls.DataGridFiltering.FilteringDescriptor GetFilteringDescriptorForColumn(DataGridColumn column)
        {
            if (column == null || _filteringModel == null)
            {
                return null;
            }

            foreach (var descriptor in _filteringModel.Descriptors)
            {
                if (DataGridColumnMetadata.MatchesColumnId(column, descriptor.ColumnId))
                {
                    return descriptor;
                }

                if (!string.IsNullOrEmpty(descriptor.PropertyPath))
                {
                    var propertyName = column.GetSortPropertyName();
                    if (!string.IsNullOrEmpty(propertyName) &&
                        string.Equals(descriptor.PropertyPath, propertyName, StringComparison.Ordinal))
                    {
                        return descriptor;
                    }

                    var sortMemberPath = column.SortMemberPath;
                    if (!string.IsNullOrEmpty(sortMemberPath) &&
                        string.Equals(descriptor.PropertyPath, sortMemberPath, StringComparison.Ordinal))
                    {
                        return descriptor;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Clears the active filter for the provided column.
        /// </summary>
        /// <param name="column">The column whose filter should be cleared.</param>
        /// <returns><c>true</c> if a filter was removed; otherwise <c>false</c>.</returns>
        public bool ClearFilter(DataGridColumn column)
        {
            if (column == null || _filteringModel == null || !ReferenceEquals(column.OwningGrid, this))
            {
                return false;
            }

            var descriptor = GetFilteringDescriptorForColumn(column);
            if (descriptor == null)
            {
                return false;
            }

            return _filteringModel.Remove(descriptor.ColumnId);
        }

        /// <summary>
        /// Clears the active filter for the provided column id.
        /// </summary>
        /// <param name="columnId">The column identifier used by the filtering model.</param>
        /// <returns><c>true</c> if a filter was removed; otherwise <c>false</c>.</returns>
        public bool ClearFilterByColumnId(object columnId)
        {
            if (columnId == null || _filteringModel == null)
            {
                return false;
            }

            return _filteringModel.Remove(columnId);
        }

        /// <summary>
        /// Attempts to display the filter flyout for the provided column id.
        /// </summary>
        /// <param name="columnId">The column identifier used by the filtering model.</param>
        /// <returns><c>true</c> if the flyout was shown; otherwise <c>false</c>.</returns>
        public bool TryShowFilterFlyout(object columnId)
        {
            if (columnId == null)
            {
                return false;
            }

            var column = ResolveColumnById(columnId);
            return column?.TryShowFilterFlyout() == true;
        }

        private DataGridColumn ResolveColumnById(object columnId)
        {
            var columns = ColumnsInternal;
            if (columns == null)
            {
                return null;
            }

            foreach (var column in columns)
            {
                if (column == null)
                {
                    continue;
                }

                if (DataGridColumnMetadata.MatchesColumnId(column, columnId))
                {
                    return column;
                }
            }

            return null;
        }


        internal void ProcessSort(DataGridColumn column, KeyModifiers keyModifiers, ListSortDirection? forcedDirection)
        {
            _sortingAdapter?.HandleHeaderClick(column, keyModifiers, forcedDirection);
        }

        private IList GetSelectedItemsViewOrBinding(DataGridSelectionModelAdapter oldAdapter)
        {
            if (_selectedItemsBinding != null)
            {
                return _selectedItemsBinding;
            }

            if (oldAdapter != null)
            {
                return oldAdapter.SelectedItemsView;
            }

            return _selectedItems;
        }

        private void DetachSelectionModel(bool preserveSnapshot = false)
        {
            if (!preserveSnapshot)
            {
                _detachedSelectionMode = null;
                _detachedSelectionModelSingleSelect = null;
                _detachedSelectionChanged = false;
                DetachDetachedSelectionMonitor();
            }

            if (_selectionModelAdapter != null)
            {
                var model = _selectionModelAdapter.Model;
                if (preserveSnapshot)
                {
                    UpdateSelectionSnapshot();
                    _detachedSelectionMode = SelectionMode;
                    _detachedSelectionModelSingleSelect = model.SingleSelect;
                    _detachedSelectionChanged = false;
                    AttachDetachedSelectionMonitor(model);
                }
                WeakEventHandlerManager.Unsubscribe<SelectionModelSelectionChangedEventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.SelectionChanged),
                    SelectionModel_SelectionChanged);
                WeakEventHandlerManager.Unsubscribe<EventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.LostSelection),
                    SelectionModel_LostSelection);
                WeakEventHandlerManager.Unsubscribe<SelectionModelIndexesChangedEventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.IndexesChanged),
                    SelectionModel_IndexesChanged);
                WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, DataGrid>(
                    model,
                    nameof(INotifyPropertyChanged.PropertyChanged),
                    SelectionModel_PropertyChanged);
                WeakEventHandlerManager.Unsubscribe<EventArgs, DataGrid>(
                    model,
                    nameof(ISelectionModel.SourceReset),
                    SelectionModel_SourceReset);
                _selectionModelAdapter.Dispose();
                _selectionModelAdapter = null;
                if (!preserveSnapshot)
                {
                    model.Source = null;
                }
            }

            if (!preserveSnapshot)
            {
                _pagedSelectionSource?.Dispose();
                _pagedSelectionSource = null;
                _pagedSelectionSourceView = null;
            }
            _selectionModelProxy = null;
            if (!preserveSnapshot)
            {
                _selectionModelSnapshot = null;
            }
        }

        /// <summary>
        /// Creates the adapter that wraps an <see cref="ISelectionModel"/> for this grid. Override
        /// to customize index/slot mapping or SelectedItems projection.
        /// </summary>
        /// <param name="model">The selection model instance to adapt.</param>
        protected virtual DataGridSelectionModelAdapter CreateSelectionModelAdapter(ISelectionModel model)
        {
            return new DataGridSelectionModelAdapter(model, ProjectSelectionItem, ResolveSelectionIndex);
        }

        /// <summary>
        /// Maps a visual slot to a selection-model index. Override to customize mapping for grouped
        /// or hierarchical scenarios.
        /// </summary>
        protected virtual int SelectionIndexFromSlot(int slot)
        {
            if (IsGroupSlot(slot))
            {
                return -1;
            }

            var rowIndex = RowIndexFromSlot(slot);
            if (rowIndex < 0)
            {
                return -1;
            }

            if (TryGetPagingInfo(out var pagedView, out var pageStart))
            {
                return pageStart + rowIndex;
            }

            return rowIndex;
        }

        /// <summary>
        /// Maps a selection-model index back to a visual slot. Override to customize mapping for
        /// grouped or hierarchical scenarios.
        /// </summary>
        protected virtual int SlotFromSelectionIndex(int index)
        {
            if (index < 0 || DataConnection == null)
            {
                return -1;
            }

            if (TryGetPagingInfo(out var pagedView, out var pageStart))
            {
                var localIndex = index - pageStart;
                if (localIndex < 0 || localIndex >= pagedView.Count)
                {
                    return -1;
                }

                return SlotFromRowIndex(localIndex);
            }

            if (index >= DataConnection.Count)
            {
                return -1;
            }

            return SlotFromRowIndex(index);
        }

        private bool TryGetPagingInfo(out DataGridCollectionView view, out int pageStart)
        {
            view = DataConnection?.CollectionView as DataGridCollectionView;
            if (view != null && view.PageSize > 0 && view.PageIndex >= 0)
            {
                pageStart = view.PageIndex * view.PageSize;
                return true;
            }

            pageStart = 0;
            return false;
        }

        private int GetSelectionModelIndexOfItem(object item)
        {
            if (item == null || DataConnection == null)
            {
                return -1;
            }

            if (_hierarchicalRowsEnabled && _hierarchicalModel != null &&
                item is not Avalonia.Controls.DataGridHierarchical.HierarchicalNode)
            {
                Avalonia.Controls.DataGridHierarchical.HierarchicalNode node =
                    _hierarchicalModel.FindNode(item);
                if (node != null)
                {
                    // Selection-model indexes belong to the active view, not the unfiltered
                    // flattened model. A materialized node can therefore exist while being
                    // intentionally unavailable for selection because filtering hid it.
                    return DataConnection.IndexOf(node);
                }

                return -1;
            }

            if (DataConnection.CollectionView is DataGridCollectionView paged && paged.PageSize > 0)
            {
                return paged.GetGlobalIndexOf(item);
            }

            return DataConnection.IndexOf(item);
        }

        private void ClearPendingHierarchicalSelection()
        {
            _pendingHierarchicalSelectionSnapshot = null;
            _pendingHierarchicalSelectionIndexes = null;
        }

        internal void ClearInvalidSelectionIndexes()
        {
            if (_selectionModelAdapter?.Model is not { } model)
            {
                return;
            }

            if (!HasInvalidSelectionIndexes(model))
            {
                return;
            }

            var selected = model.SelectedIndexes;
            if (selected == null || selected.Count == 0)
            {
                return;
            }

            var count = model.Count;
            var valid = new List<int>();
            foreach (var index in selected)
            {
                if (index >= 0 && index < count)
                {
                    valid.Add(index);
                }
            }

            using (model.BatchUpdate())
            {
                model.Clear();
                foreach (var index in valid)
                {
                    model.Select(index);
                }
            }
        }

        internal void RestoreSelectionModelIndexes(IReadOnlyList<int> indexes)
        {
            if (_selectionModelAdapter?.Model is not { } model || indexes == null)
            {
                return;
            }

            bool previousSync = _syncingSelectionModel;
            _syncingSelectionModel = true;
            try
            {
                int sourceCount = model.Source is ICollection collection
                    ? collection.Count
                    : model.Count;
                using (_selectionModelAdapter.SelectedItemsView.SuppressNotifications())
                using (model.BatchUpdate())
                {
                    model.Clear();
                    for (int i = 0; i < indexes.Count; i++)
                    {
                        int index = indexes[i];
                        if (index >= 0 && index < sourceCount)
                        {
                            model.Select(index);
                        }
                    }
                }
            }
            finally
            {
                _syncingSelectionModel = previousSync;
            }
        }

        private static bool HasInvalidSelectionIndexes(ISelectionModel model)
        {
            if (model == null)
            {
                return false;
            }

            if (model.Source == null)
            {
                return false;
            }

            var selected = model.SelectedIndexes;
            if (selected == null || selected.Count == 0)
            {
                return false;
            }

            var count = model.Count;
            foreach (var index in selected)
            {
                if (index < 0 || index >= count)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryGetRowIndexFromItem(object? item, out int rowIndex)
        {
            rowIndex = -1;
            if (item == null || DataConnection == null)
            {
                return false;
            }

            rowIndex = DataConnection.IndexOf(item);
            if (rowIndex >= 0)
            {
                return true;
            }

            if (_hierarchicalRowsEnabled && _hierarchicalModel != null)
            {
                if (item is Avalonia.Controls.DataGridHierarchical.HierarchicalNode node)
                {
                    rowIndex = DataConnection.IndexOf(node);
                }
                else if (_hierarchicalModel.FindNode(item) is { } resolvedNode)
                {
                    rowIndex = DataConnection.IndexOf(resolvedNode);
                }
            }

            return rowIndex >= 0;
        }

        private int GetSelectionIndexFromRowIndex(int rowIndex)
        {
            if (rowIndex < 0)
            {
                return -1;
            }

            if (TryGetPagingInfo(out var pagedView, out var pageStart))
            {
                if (rowIndex >= pagedView.Count)
                {
                    return -1;
                }

                return pageStart + rowIndex;
            }

            return rowIndex;
        }

        internal bool PushSelectionSync()
        {
            var previous = _syncingSelectionModel;
            _syncingSelectionModel = true;
            return previous;
        }

        internal void PopSelectionSync(bool previous)
        {
            _syncingSelectionModel = previous;
        }

        private sealed class HierarchicalSelectionProxy : ISelectionModel
        {
            private readonly ISelectionModel _inner;
            private readonly Func<object?, object?> _itemSelector;
            private readonly Func<object?, int> _indexResolver;
            private EventHandler<SelectionModelIndexesChangedEventArgs>? _indexesChanged;
            private EventHandler<SelectionModelSelectionChangedEventArgs>? _selectionChanged;
            private EventHandler? _lostSelection;
            private EventHandler? _sourceReset;
            private PropertyChangedEventHandler? _propertyChanged;
            private bool _lastSelectionEmpty;

            public HierarchicalSelectionProxy(
                ISelectionModel inner,
                Func<object?, object?> itemSelector,
                Func<object?, int> indexResolver)
            {
                _inner = inner ?? throw new ArgumentNullException(nameof(inner));
                _itemSelector = itemSelector ?? throw new ArgumentNullException(nameof(itemSelector));
                _indexResolver = indexResolver ?? throw new ArgumentNullException(nameof(indexResolver));
                _lastSelectionEmpty = inner.SelectedIndexes.Count == 0;
            }

            public IEnumerable? Source
            {
                get => _inner.Source;
                set => _inner.Source = value;
            }

            public bool SingleSelect
            {
                get => _inner.SingleSelect;
                set => _inner.SingleSelect = value;
            }

            public int SelectedIndex
            {
                get => _inner.SelectedIndex;
                set => _inner.SelectedIndex = value;
            }

            public IReadOnlyList<int> SelectedIndexes => _inner.SelectedIndexes;

            public object? SelectedItem
            {
                get => _itemSelector(_inner.SelectedItem);
                set
                {
                    if (value != null)
                    {
                        var resolved = _indexResolver(value);
                        if (resolved >= 0)
                        {
                            _inner.SelectedIndex = resolved;
                            return;
                        }
                    }

                    _inner.SelectedItem = value;
                }
            }

            public IReadOnlyList<object?> SelectedItems =>
                new ProjectedReadOnlyList(_inner.SelectedItems, _itemSelector);

            public int AnchorIndex
            {
                get => _inner.AnchorIndex;
                set => _inner.AnchorIndex = value;
            }

            public int Count => _inner.Count;

            public event EventHandler<SelectionModelIndexesChangedEventArgs>? IndexesChanged
            {
                add
                {
                    if (_indexesChanged == null)
                    {
                        _inner.IndexesChanged += InnerIndexesChanged;
                    }
                    _indexesChanged += value;
                }
                remove
                {
                    _indexesChanged -= value;
                    if (_indexesChanged == null)
                    {
                        _inner.IndexesChanged -= InnerIndexesChanged;
                    }
                }
            }

            public event EventHandler<SelectionModelSelectionChangedEventArgs>? SelectionChanged
            {
                add
                {
                    if (_selectionChanged == null)
                    {
                        _inner.SelectionChanged += InnerSelectionChanged;
                    }
                    _selectionChanged += value;
                }
                remove
                {
                    _selectionChanged -= value;
                    if (_selectionChanged == null)
                    {
                        _inner.SelectionChanged -= InnerSelectionChanged;
                    }
                }
            }

            public event EventHandler? LostSelection
            {
                add
                {
                    if (_lostSelection == null)
                    {
                        _inner.LostSelection += InnerLostSelection;
                    }
                    _lostSelection += value;
                }
                remove
                {
                    _lostSelection -= value;
                    if (_lostSelection == null)
                    {
                        _inner.LostSelection -= InnerLostSelection;
                    }
                }
            }

            public event EventHandler? SourceReset
            {
                add
                {
                    if (_sourceReset == null)
                    {
                        _inner.SourceReset += InnerSourceReset;
                    }
                    _sourceReset += value;
                }
                remove
                {
                    _sourceReset -= value;
                    if (_sourceReset == null)
                    {
                        _inner.SourceReset -= InnerSourceReset;
                    }
                }
            }

            public event PropertyChangedEventHandler? PropertyChanged
            {
                add
                {
                    if (_propertyChanged == null)
                    {
                        _inner.PropertyChanged += InnerPropertyChanged;
                    }
                    _propertyChanged += value;
                }
                remove
                {
                    _propertyChanged -= value;
                    if (_propertyChanged == null)
                    {
                        _inner.PropertyChanged -= InnerPropertyChanged;
                    }
                }
            }

            public void BeginBatchUpdate() => _inner.BeginBatchUpdate();

            public void EndBatchUpdate() => _inner.EndBatchUpdate();

            public bool IsSelected(int index) => _inner.IsSelected(index);

            public void Select(int index) => _inner.Select(index);

            public void Deselect(int index) => _inner.Deselect(index);

            public void SelectRange(int start, int end) => _inner.SelectRange(start, end);

            public void DeselectRange(int start, int end) => _inner.DeselectRange(start, end);

            public void SelectAll() => _inner.SelectAll();

            public void Clear() => _inner.Clear();

            private void InnerIndexesChanged(object? sender, SelectionModelIndexesChangedEventArgs e)
            {
                _indexesChanged?.Invoke(this, e);
                _lastSelectionEmpty = _inner.SelectedIndexes.Count == 0;
            }

            private void InnerSelectionChanged(object? sender, SelectionModelSelectionChangedEventArgs e)
            {
                if (_selectionChanged != null)
                {
                    var projected = new SelectionModelSelectionChangedEventArgs<object>(
                        e.DeselectedIndexes,
                        e.SelectedIndexes,
                        ProjectSelectionItems(e.DeselectedItems),
                        ProjectSelectionItems(e.SelectedItems));
                    _selectionChanged.Invoke(this, projected);
                }
                _lastSelectionEmpty = _inner.SelectedIndexes.Count == 0;
            }

            private void InnerLostSelection(object? sender, EventArgs e)
            {
                var isEmpty = _inner.SelectedIndexes.Count == 0;
                if (!_lastSelectionEmpty && isEmpty)
                {
                    _lostSelection?.Invoke(this, e);
                }

                _lastSelectionEmpty = isEmpty;
            }

            private void InnerSourceReset(object? sender, EventArgs e)
            {
                _sourceReset?.Invoke(this, e);
                _lastSelectionEmpty = _inner.SelectedIndexes.Count == 0;
            }

            private void InnerPropertyChanged(object? sender, PropertyChangedEventArgs e)
            {
                _propertyChanged?.Invoke(this, e);
            }

            private IReadOnlyList<object?> ProjectSelectionItems(IReadOnlyList<object?> items)
            {
                return items.Count == 0
                    ? Array.Empty<object?>()
                    : new ProjectedReadOnlyList(items, _itemSelector);
            }

            private sealed class ProjectedReadOnlyList : IReadOnlyList<object?>
            {
                private readonly IReadOnlyList<object?> _inner;
                private readonly Func<object?, object?> _selector;

                public ProjectedReadOnlyList(IReadOnlyList<object?> inner, Func<object?, object?> selector)
                {
                    _inner = inner ?? throw new ArgumentNullException(nameof(inner));
                    _selector = selector ?? throw new ArgumentNullException(nameof(selector));
                }

                public object? this[int index] => _selector(_inner[index]);

                public int Count => _inner.Count;

                public IEnumerator<object?> GetEnumerator()
                {
                    foreach (var item in _inner)
                    {
                        yield return _selector(item);
                    }
                }

                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }
        }

        private void RemoveDisplayedColumnHeader(DataGridColumn dataGridColumn)
        {
            if (_columnHeadersPresenter == null)
            {
                return;
            }

            DataGridColumnHeader header = null;
            if (dataGridColumn.HasHeaderCell)
            {
                header = dataGridColumn.HeaderCell;
            }
            else
            {
                foreach (var child in _columnHeadersPresenter.Children)
                {
                    if (child is DataGridColumnHeader columnHeader
                        && ReferenceEquals(columnHeader.OwningColumn, dataGridColumn))
                    {
                        header = columnHeader;
                        break;
                    }
                }
            }

            if (header != null)
            {
                _columnHeadersPresenter.Children.Remove(header);
            }
        }

        private void RemoveDisplayedColumnHeader(DataGridColumn dataGridColumn, DataGridColumnHeader header)
        {
            if (_columnHeadersPresenter == null)
            {
                return;
            }

            if (header != null)
            {
                _columnHeadersPresenter.Children.Remove(header);
                return;
            }

            RemoveDisplayedColumnHeader(dataGridColumn);
        }

        private void RemoveDisplayedColumnHeaders()
        {
            if (_columnHeadersPresenter != null)
            {
                _columnHeadersPresenter.Children.Clear();
            }
            ColumnsInternal.FillerColumn.IsRepresented = false;
        }

        private readonly struct SearchCellKey : IEquatable<SearchCellKey>
        {
            public SearchCellKey(int rowIndex, DataGridColumn column)
            {
                RowIndex = rowIndex;
                Column = column;
            }

            public int RowIndex { get; }

            public DataGridColumn Column { get; }

            public bool Equals(SearchCellKey other)
            {
                return RowIndex == other.RowIndex && ReferenceEquals(Column, other.Column);
            }

            public override bool Equals(object obj)
            {
                return obj is SearchCellKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return (RowIndex * 397) ^ (Column?.GetHashCode() ?? 0);
                }
            }
        }
    }
}
