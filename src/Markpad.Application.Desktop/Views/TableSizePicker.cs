namespace Markpad.Application.Desktop.Views;

using System;
using System.Windows.Input;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// The toolbar's table size picker (PRD LIVE-11), opened by its Table button as Word's and Google Docs' are: a grid of
/// cells, where pointing at one marks the table from the top left to it and a click inserts a table that size. The
/// arrow keys move the corner and Enter inserts. The top row of cells is the table's header.
/// </summary>
internal sealed class TableSizePicker : StackPanel
{
    /// <summary>
    /// The size the picker starts at, the size of the table the slash menu and the right-click menu insert.
    /// </summary>
    private static readonly TableSize Start = new TableSize(2, 2);

    /// <summary>
    /// Closes the picker and inserts a table of a size.
    /// </summary>
    private readonly Action<TableSize> _insert;

    /// <summary>
    /// The size marked now.
    /// </summary>
    private TableSize _size = Start;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TableSizePicker"/> class.
    /// </summary>
    /// <param name="insert">Closes the picker and inserts a table of a size.</param>
    private TableSizePicker(Action<TableSize> insert)
    {
        this._insert = insert;
        this.Spacing = 6;
        this.Focusable = true;
        UniformGrid cells = new UniformGrid { Columns = TableSize.Largest, Rows = TableSize.Largest };
        for (int index = 0; index < TableSize.Largest * TableSize.Largest; index++)
        {
            TableSize size = new TableSize((index % TableSize.Largest) + 1, (index / TableSize.Largest) + 1);
            cells.Children.Add(this.Cell(size));
        }

        this.Children.Add(cells);
        this.Children.Add(new TextBlock { HorizontalAlignment = HorizontalAlignment.Center });
        this.KeyDown += this.OnKeyDown;
        this.Mark(Start);
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Shows the picker below a button each time it is clicked, made afresh so it starts at its first size.
    /// </summary>
    /// <param name="button">The button, whose data context is the window's view model.</param>
    /// <param name="closed">Gives the keyboard back to the document once the picker closes, chosen from or not.</param>
    public static void Attach(Button button, Action closed)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(closed);
        button.Click += (_, _) =>
        {
            if (button.DataContext is MainWindowViewModel window)
            {
                Show(button, window.Formatting.InsertTableCommand, closed);
            }
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Shows a new picker in a flyout below a button, with the keyboard in it.
    /// </summary>
    /// <param name="button">The button.</param>
    /// <param name="insert">The command that inserts the table.</param>
    /// <param name="closed">Gives the keyboard back to the document.</param>
    private static void Show(Button button, ICommand insert, Action closed)
    {
        Flyout flyout = new Flyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        TableSizePicker picker = new TableSizePicker(size =>
        {
            flyout.Hide();
            insert.Execute(size);
        });
        flyout.Content = picker;
        flyout.Opened += (_, _) => picker.Focus();

        // Posted, since the flyout gives the focus to its button as it closes.
        flyout.Closed += (_, _) => Dispatcher.UIThread.Post(closed);
        flyout.ShowAt(button);
    }

    /// <summary>
    /// Makes one cell of the grid, which marks its size when pointed at and inserts it when clicked.
    /// </summary>
    /// <param name="size">The size the cell is the corner of.</param>
    /// <returns>The cell.</returns>
    private Border Cell(TableSize size)
    {
        Border cell = new Border { Classes = { "tableCell" } };
        cell.PointerEntered += (_, _) => this.Mark(size);
        cell.PointerReleased += (_, _) => this._insert(size);
        return cell;
    }

    /// <summary>
    /// Marks the cells of a size, and names the size under the grid.
    /// </summary>
    /// <param name="size">The size.</param>
    private void Mark(TableSize size)
    {
        this._size = size;
        UniformGrid cells = (UniformGrid)this.Children[0];
        for (int index = 0; index < cells.Children.Count; index++)
        {
            bool inside = (index % TableSize.Largest) < size.Columns && (index / TableSize.Largest) < size.Rows;
            cells.Children[index].Classes.Set("on", inside);
        }

        string name = $"{size.Columns} × {size.Rows} table";
        ((TextBlock)this.Children[1]).Text = name;
        AutomationProperties.SetName(this, name);
    }

    /// <summary>
    /// Moves the marked corner with the arrow keys, kept inside the grid, and inserts with Enter or Space.
    /// </summary>
    /// <param name="sender">The picker.</param>
    /// <param name="e">The key.</param>
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        (int columns, int rows) = e.Key switch
        {
            Key.Left => (-1, 0),
            Key.Right => (1, 0),
            Key.Up => (0, -1),
            Key.Down => (0, 1),
            _ => (0, 0),
        };
        if (e.Key is Key.Enter or Key.Space)
        {
            this._insert(this._size);
            e.Handled = true;
            return;
        }

        if (columns == 0 && rows == 0)
        {
            return;
        }

        this.Mark(new TableSize(
            Math.Clamp(this._size.Columns + columns, 1, TableSize.Largest),
            Math.Clamp(this._size.Rows + rows, 1, TableSize.Largest)));
        e.Handled = true;
    }

    #endregion Private Methods
}
