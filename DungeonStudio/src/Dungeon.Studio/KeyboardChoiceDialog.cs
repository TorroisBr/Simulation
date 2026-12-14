using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace Dungeon.Studio;

internal sealed class KeyboardChoiceDialog<TChoice> : Window
{
    private readonly (string Label, TChoice Value)[] _choices;
    private readonly Button[] _buttons;
    private readonly Border[] _selectionBorders;
    private readonly bool[] _enabled;
    private readonly int _cancelIndex;
    private int _selectedIndex;

    internal int SelectedIndex => _selectedIndex;
    internal TChoice? SelectedChoice { get; private set; }
    internal IReadOnlyList<Button> ChoiceButtons => _buttons;
    internal IReadOnlyList<Border> SelectionBorders => _selectionBorders;
    internal StackPanel ContentPanel { get; }
    internal TextBlock MessageText { get; }
    internal Grid ChoicePanel { get; }

    internal KeyboardChoiceDialog(string title, string message,
        IReadOnlyList<(string Label, TChoice Value)> choices, int cancelIndex, int initialIndex = 0,
        IReadOnlyList<bool>? enabled = null)
    {
        if (choices.Count == 0) throw new ArgumentException("At least one choice is required.", nameof(choices));
        if (cancelIndex < 0 || cancelIndex >= choices.Count) throw new ArgumentOutOfRangeException(nameof(cancelIndex));
        if (initialIndex < 0 || initialIndex >= choices.Count) throw new ArgumentOutOfRangeException(nameof(initialIndex));
        if (enabled != null && enabled.Count != choices.Count) throw new ArgumentException("Choice enabled-state count must match choices.", nameof(enabled));

        _choices = choices.ToArray();
        _buttons = new Button[_choices.Length];
        _selectionBorders = new Border[_choices.Length];
        _enabled = enabled?.ToArray() ?? Enumerable.Repeat(true, choices.Count).ToArray();
        if (!_enabled[cancelIndex]) throw new ArgumentException("The cancel choice must remain available.", nameof(enabled));
        if (!_enabled.Any(value => value)) throw new ArgumentException("At least one choice must remain available.", nameof(enabled));
        _cancelIndex = cancelIndex;
        _selectedIndex = _enabled[initialIndex] ? initialIndex : NextEnabled(initialIndex, 1);
        Title = title;
        var choicePanelWidth = _choices.Length * 120 + (_choices.Length - 1) * 8;
        var windowWidth = Math.Max(430, choicePanelWidth + 80);
        Width = windowWidth;
        MinWidth = windowWidth;
        MaxWidth = windowWidth;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        Focusable = true;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.Brush(UiTheme.PanelBackground);

        var contentWidth = windowWidth - 40;
        var panel = new StackPanel
        {
            Width = contentWidth,
            Margin = new Avalonia.Thickness(20),
            Spacing = 14
        };
        var messageText = new TextBlock
        {
            Text = message,
            Width = contentWidth,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        };
        var buttons = new Grid
        {
            Width = choicePanelWidth,
            Height = 40,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        for (var index = 0; index < _choices.Length; index++)
            buttons.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(index == 0 ? 120 : 128)));
        for (var index = 0; index < _choices.Length; index++)
        {
            var choiceIndex = index;
            var button = UiTheme.CreateDialogButton(_choices[index].Label);
            button.IsEnabled = _enabled[index];
            button.Click += (_, _) => Choose(choiceIndex);
            button.GotFocus += (_, _) => SetSelectedIndex(choiceIndex);
            _buttons[index] = button;
            var selectionBorder = new Border
            {
                Width = 120,
                Height = 40,
                Margin = index == 0 ? new Avalonia.Thickness(0) : new Avalonia.Thickness(8, 0, 0, 0),
                BorderThickness = new Avalonia.Thickness(2),
                BorderBrush = UiTheme.Brush(UiTheme.PanelBackground),
                Child = button
            };
            _selectionBorders[index] = selectionBorder;
            Grid.SetColumn(selectionBorder, index);
            buttons.Children.Add(selectionBorder);
        }
        ContentPanel = panel;
        MessageText = messageText;
        ChoicePanel = buttons;
        panel.Children.Add(messageText);
        panel.Children.Add(buttons);
        Content = panel;
        UpdateSelectionVisuals();
        Opened += (_, _) => Dispatcher.UIThread.Post(FocusSelectedChoice);
        AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (!HandleNavigationKey(e.Key, e.KeyModifiers)) return;
            e.Handled = true;
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    internal Task<TChoice> ShowForAsync(Window owner) => ShowDialog<TChoice>(owner);

    internal bool HandleNavigationKey(Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        if (key == Key.Tab)
        {
            var direction = (modifiers & KeyModifiers.Shift) != 0 ? -1 : 1;
            SetSelectedIndex(NextEnabled(_selectedIndex, direction));
            FocusSelectedChoice();
            return true;
        }
        if (key is Key.Up or Key.Left)
        {
            SetSelectedIndex(NextEnabled(_selectedIndex, -1));
            FocusSelectedChoice();
            return true;
        }
        if (key is Key.Down or Key.Right)
        {
            SetSelectedIndex(NextEnabled(_selectedIndex, 1));
            FocusSelectedChoice();
            return true;
        }
        if (key == Key.Enter)
        {
            Choose(_selectedIndex);
            return true;
        }
        if (key == Key.Escape)
        {
            Choose(_cancelIndex);
            return true;
        }
        return false;
    }

    private void Choose(int index)
    {
        if (index < 0 || index >= _choices.Length || !_enabled[index] || !_buttons[index].IsEnabled) return;
        _selectedIndex = index;
        UpdateSelectionVisuals();
        SelectedChoice = _choices[index].Value;
        if (IsVisible) Close(_choices[index].Value);
    }

    private int NextEnabled(int from, int direction)
    {
        var index = from;
        for (var step = 0; step < _choices.Length; step++)
        {
            index = (index + direction + _choices.Length) % _choices.Length;
            if (_enabled[index] && _buttons[index]?.IsEnabled != false) return index;
        }
        return from;
    }

    private void SetSelectedIndex(int index)
    {
        if (index < 0 || index >= _choices.Length || !_enabled[index] || !_buttons[index].IsEnabled) return;
        _selectedIndex = index;
        UpdateSelectionVisuals();
    }

    private void FocusSelectedChoice()
    {
        if (!IsVisible || _selectedIndex < 0 || _selectedIndex >= _buttons.Length) return;
        _buttons[_selectedIndex].Focus();
    }

    private void UpdateSelectionVisuals()
    {
        for (var index = 0; index < _selectionBorders.Length; index++)
        {
            var selected = index == _selectedIndex;
            _selectionBorders[index].BorderBrush = UiTheme.Brush(selected ? UiTheme.FocusAccent : UiTheme.PanelBackground);
            _selectionBorders[index].Background = selected ? UiTheme.Brush(UiTheme.ButtonHover) : Brushes.Transparent;
        }
    }
}
