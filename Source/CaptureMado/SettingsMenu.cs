using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Windows.UI.Text;

namespace CaptureMado;

public sealed partial class MainWindow
{
    Button Item(string icon, string label, string? value, Action action)
    {
        var grid = new Grid { ColumnSpacing = 10 };
        foreach (double n in new double[] { 20, -1, 0, 14 }) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = n < 0 ? new GridLength(1, GridUnitType.Star) : n == 0 ? GridLength.Auto : new GridLength(n) });
        void Cell(FrameworkElement e, int i) { e.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(e, i); grid.Children.Add(e); }
        if (icon != "") Cell(new FontIcon { Glyph = icon, FontSize = 16 }, 0);
        Cell(new TextBlock { Text = label, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis }, 1);
        if (value != null)
        {
            Cell(new TextBlock { Text = value, FontSize = 12, Opacity = .85, MaxWidth = 138, TextTrimming = TextTrimming.CharacterEllipsis }, 2);
            Cell(new FontIcon { Glyph = "\uE76C", FontSize = 11 }, 3);
        }
        else Grid.SetColumnSpan((FrameworkElement)grid.Children[grid.Children.Count - 1], 3);
        var row = new Button { Content = grid, Padding = new Thickness(10, 0, 10, 0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, CornerRadius = new CornerRadius(7), Height = 40 };
        AutomationProperties.SetName(row, label + " " + value);
        if (value == null && label.Length > 24) ToolTipService.SetToolTip(row, label);
        row.Click += (_, _) => { if (!busy) action(); }; return row;
    }
    void BuildList()
    {
        Inputs.Children.Clear(); More.Children.Clear();
        string audio = Microphone.SelectedItem?.ToString() ?? Ui.None;
        if (audio.EndsWith("(USB Digital Audio)")) audio = "USB Digital Audio";
        string quality = Format.SelectedIndex >= 0 && Format.SelectedIndex < formats.Count ?
         $"{formats[Format.SelectedIndex].VideoFormat.Height}p  {Rate(formats[Format.SelectedIndex]):0.##} fps" : Ui.Automatic;
        Inputs.Children.Add(Item("\uE714", Ui.Video, Camera.SelectedItem?.ToString() ?? Ui.Select, () => Page(Ui.Video, Camera)));
        Inputs.Children.Add(Item("\uE7F4", Ui.Format, quality, () => Page(Ui.Format, Format)));
        Inputs.Children.Add(Item("\uE767", Ui.Audio, audio, () => Page(Ui.Audio, Microphone)));
        More.Children.Add(Item("\uE9E9", Ui.Advanced, "", () => Page(Ui.Advanced, null)));
        More.Children.Add(Item("\uE774", Ui.Language, Ui.Japanese ? "日本語" : "English", LanguagePage));
        More.Children.Add(Item("\uE946", Ui.About, "", ShowAbout));
    }
    void Page(string name, ComboBox? selector)
    {
        PageTitle.Text = name;
        MainList.Visibility = Off; SubList.Visibility = On; Choices.Children.Clear();
        Advanced.Visibility = selector == null ? On : Off;
        MenuScroll.ChangeView(null, 0, null, true);
        if (selector == null) return;
        for (int i = 0; i < selector.Items.Count; i++)
        {
            int index = i;
            var title = selector.Items[i].ToString() ?? "";
            if (selector == Microphone && title.EndsWith("(USB Digital Audio)")) title = "USB Digital Audio";
            Choices.Children.Add(Item(i == selector.SelectedIndex ? "\uE73E" : "", title, null, async () =>
            {
                if (index == selector.SelectedIndex) { Menu(true); return; }
                if (selector == Camera)
                {
                    Lock(true);
                    try { Release(); Camera.SelectedIndex = index; await OpenCamera(index); }
                    catch (Exception ex) { Release(); Menu(true); Error(Ui.OpenError(ex)); return; }
                    finally { Lock(false); }
                }
                else selector.SelectedIndex = index;
                await Run();
            }));
        }
        if (selector.SelectedIndex >= 0) MenuScroll.ChangeView(null, Math.Max(0, selector.SelectedIndex - 3) * 40, null, true);
    }
    void Back(object sender, RoutedEventArgs e) => Menu(true);
    async void StereoClick(object sender, RoutedEventArgs e) { if (!busy && reader != null) await Run(); }
}
