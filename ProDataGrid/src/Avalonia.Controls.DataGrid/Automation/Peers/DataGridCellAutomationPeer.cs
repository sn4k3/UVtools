using System;
using System.Globalization;
using Avalonia.Automation.Peers;

namespace Avalonia.Controls.Automation.Peers;

#if !DATAGRID_INTERNAL
public
#else
internal
#endif
class DataGridCellAutomationPeer : ContentControlAutomationPeer
{
    public DataGridCellAutomationPeer(DataGridCell owner)
        : base(owner)
    {
    }

    public new DataGridCell Owner => (DataGridCell)base.Owner;

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override bool IsContentElementCore() => !Owner.IsMergedCoveredCell;

    protected override bool IsControlElementCore() => !Owner.IsMergedCoveredCell;

    /// <summary>
    /// Gets the number of rows spanned by the underlying cell (1 when not merged).
    /// </summary>
    public int RowSpan => Owner.RowSpan;

    /// <summary>
    /// Gets the number of columns spanned by the underlying cell (1 when not merged).
    /// </summary>
    public int ColumnSpan => Owner.ColumnSpan;

    /// <summary>
    /// Gets the zero-based anchor data row index of this cell (or its merged span).
    /// </summary>
    public int RowIndex => Owner.MergedAnchorRowIndex;

    /// <summary>
    /// Gets the zero-based anchor user column index of this cell (or its merged span).
    /// </summary>
    public int ColumnIndex => Owner.MergedAnchorColumnIndex;

    protected override string? GetItemStatusCore()
    {
        var status = base.GetItemStatusCore();
        if (!string.IsNullOrEmpty(status))
        {
            return status;
        }

        if (Owner.IsMergedCell)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"RowSpan={Owner.RowSpan}, ColumnSpan={Owner.ColumnSpan}");
        }

        return status;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        var value = Owner switch
        {
            DataGridCustomDrawingCell drawingCell => drawingCell.Value,
            DataGridDirectTextCell directTextCell => directTextCell.Value,
            DataGridDirectHierarchicalCell hierarchicalCell => hierarchicalCell.Value,
            _ => null
        };

        return value != null
            ? Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty
            : string.Empty;
    }
}
