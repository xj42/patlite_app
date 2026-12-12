using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Patlite.Avalonia;

public partial class MainWindow : Window
{
    private enum Page { Editor, Console, Settings }
    private Page _controllerPage = Page.Editor;
    private readonly TextBlock[] _tierLabels;
    private readonly ComboBox[] _colours;

    public MainWindow()
    {
        InitializeComponent();
        _tierLabels = [TierLabel1, TierLabel2, TierLabel3, TierLabel4, TierLabel5];
        _colours = [Colour1, Colour2, Colour3, Colour4, Colour5];
        ShowPage(Page.Editor);
        HighlightTier(0);
    }

    private void ShowPage(Page page)
    {
        if (page != Page.Settings)
            _controllerPage = page;

        Editor.IsVisible = page == Page.Editor;
        ConsolePage.IsVisible = page == Page.Console;
        SettingsPage.IsVisible = page == Page.Settings;
        Actions.IsVisible = page != Page.Settings;
        LogArea.IsVisible = Actions.IsVisible;
        MinWidth = page switch { Page.Editor => 286, Page.Console => 275, _ => 352 };
        Width = MinWidth;
        EditorTab.BorderBrush = page == Page.Editor ? Brushes.Goldenrod : Brushes.Gray;
        ConsoleTab.BorderBrush = page == Page.Console ? Brushes.Goldenrod : Brushes.Gray;
    }

    private void OpenEditor(object? sender, RoutedEventArgs e) => ShowPage(Page.Editor);
    private void OpenConsole(object? sender, RoutedEventArgs e) => ShowPage(Page.Console);
    private void OpenSettings(object? sender, RoutedEventArgs e) => ShowPage(Page.Settings);
    private void CloseSettings(object? sender, RoutedEventArgs e) => ShowPage(_controllerPage);

    private void LensClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out int tier))
        {
            _colours[tier - 1].Focus();
            HighlightTier(tier - 1);
        }
    }

    private void LensFocused(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out int tier))
            HighlightTier(tier - 1);
    }

    private void ColourFocused(object? sender, RoutedEventArgs e)
    {
        if (sender is ComboBox colour)
            HighlightTier(Array.IndexOf(_colours, colour));
    }

    private void HighlightTier(int selected)
    {
        for (int i = 0; i < _tierLabels.Length; i++)
            _tierLabels[i].Foreground = i == selected ? Brushes.Goldenrod : Brushes.WhiteSmoke;
    }
}
