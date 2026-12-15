using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Dungeon.Studio;

internal static class UiTheme
{
    public const string WindowBackground = "#F4F0E6";
    public const string ToolbarBackground = "#E5DCCB";
    public const string PanelBackground = "#F6F2E8";
    public const string PrimaryText = "#292720";
    public const string SecondaryText = "#635443";
    public const string SectionHeading = "#76502A";
    public const string InputBackground = "#FFFFFF";
    public const string InputBorder = "#746147";
    public const string ButtonBackground = "#D6C6AA";
    public const string ButtonBorder = "#746147";
    public const string ButtonHover = "#C9B48F";
    public const string ButtonPressed = "#94602F";
    public const string FocusAccent = "#75451F";
    public const string DisabledBackground = "#D6D2CA";
    public const string DisabledText = "#55514A";
    public const string DisabledInputBackground = "#F0ECE3";
    public const string PlaceholderText = "#716454";
    public const string ErrorText = "#9B3327";

    public static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));

    public static Button CreateDialogButton(string label) => new()
    {
        Content = label,
        Padding = new Thickness(12, 7),
        Margin = new Thickness(0),
        Width = 116,
        MinWidth = 116,
        MaxWidth = 116,
        Height = 36,
        MinHeight = 36,
        MaxHeight = 36,
        // FluentTheme scales buttons while pressed; dialog actions keep fixed bounds.
        RenderTransform = null,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    public static void Apply(Application application)
    {
        application.RequestedThemeVariant = ThemeVariant.Light;
        var fluentTheme = new FluentTheme();
        fluentTheme.Palettes[ThemeVariant.Light] = new ColorPaletteResources
        {
            Accent = Color.Parse(ButtonPressed),
            RegionColor = Color.Parse(WindowBackground),
            ErrorText = Color.Parse(ErrorText)
        };
        application.Styles.Add(fluentTheme);

        application.Styles.Add(new Style(selector => selector.OfType<Window>())
        {
            Setters = { new Setter(TemplatedControl.ForegroundProperty, Brush(PrimaryText)) }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBlock>())
        {
            Setters = { new Setter(TextBlock.ForegroundProperty, Brush(PrimaryText)) }
        });

        application.Styles.Add(new Style(selector => selector.OfType<Button>())
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Brush(ButtonBackground)),
                new Setter(TemplatedControl.ForegroundProperty, Brush(PrimaryText)),
                new Setter(TemplatedControl.BorderBrushProperty, Brush(ButtonBorder)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TemplatedControl.MinHeightProperty, 34d)
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<Button>()
            .Template()
            .OfType<ContentPresenter>()
            .Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BackgroundProperty, Brush(ButtonBackground)),
                new Setter(ContentPresenter.ForegroundProperty, Brush(PrimaryText)),
                new Setter(ContentPresenter.BorderBrushProperty, Brush(ButtonBorder)),
                new Setter(ContentPresenter.BorderThicknessProperty, new Thickness(1))
            }
        });

        application.Styles.Add(ButtonTemplateStyle(":pointerover", ButtonHover, PrimaryText, FocusAccent));
        application.Styles.Add(ButtonTemplateStyle(":pressed", ButtonPressed, InputBackground, FocusAccent));
        application.Styles.Add(ButtonTemplateStyle(":disabled", DisabledBackground, DisabledText, InputBorder));
        application.Styles.Add(new Style(selector => selector.OfType<Button>()
            .Class(":focus-visible")
            .Template()
            .OfType<ContentPresenter>()
            .Name("PART_ContentPresenter"))
        {
            Setters =
            {
                new Setter(ContentPresenter.BorderBrushProperty, Brush(FocusAccent)),
                new Setter(ContentPresenter.BorderThicknessProperty, new Thickness(1))
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>())
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Brush(InputBackground)),
                new Setter(TemplatedControl.ForegroundProperty, Brush(PrimaryText)),
                new Setter(TemplatedControl.BorderBrushProperty, Brush(InputBorder)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1)),
                new Setter(TextBox.PlaceholderForegroundProperty, Brush(PlaceholderText)),
                new Setter(TextBox.CaretBrushProperty, Brush(FocusAccent)),
                new Setter(TextBox.SelectionBrushProperty, Brush(ButtonPressed)),
                new Setter(TextBox.SelectionForegroundBrushProperty, Brush(InputBackground))
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>().Class(":focus"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BorderBrushProperty, Brush(FocusAccent)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(2))
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>()
            .Class(":focus")
            .Template()
            .OfType<Border>()
            .Name("PART_BorderElement"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Brush(InputBackground)),
                new Setter(Border.BorderBrushProperty, Brush(FocusAccent)),
                new Setter(Border.BorderThicknessProperty, new Thickness(2))
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>()
            .Class(":pointerover")
            .Template()
            .OfType<Border>()
            .Name("PART_BorderElement"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Brush(InputBackground)),
                new Setter(Border.BorderBrushProperty, Brush(ButtonBorder))
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>().Class(":disabled"))
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Brush(DisabledInputBackground)),
                new Setter(TemplatedControl.ForegroundProperty, Brush(DisabledText)),
                new Setter(TextBox.PlaceholderForegroundProperty, Brush(DisabledText)),
                new Setter(TemplatedControl.BorderBrushProperty, Brush(InputBorder))
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>()
            .Class(":disabled")
            .Template()
            .OfType<Border>()
            .Name("PART_BorderElement"))
        {
            Setters =
            {
                new Setter(Border.BackgroundProperty, Brush(DisabledInputBackground)),
                new Setter(Border.BorderBrushProperty, Brush(InputBorder)),
                new Setter(Border.BorderThicknessProperty, new Thickness(1))
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>()
            .Template()
            .OfType<TextBlock>()
            .Name("PART_Placeholder"))
        {
            Setters =
            {
                new Setter(TextBlock.ForegroundProperty, Brush(PlaceholderText)),
                new Setter(TextBlock.OpacityProperty, 1d)
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<TextBox>()
            .Class(":disabled")
            .Template()
            .OfType<TextBlock>()
            .Name("PART_Placeholder"))
        {
            Setters =
            {
                new Setter(TextBlock.ForegroundProperty, Brush(DisabledText)),
                new Setter(TextBlock.OpacityProperty, 1d)
            }
        });

        application.Styles.Add(new Style(selector => selector.OfType<CheckBox>())
        {
            Setters = { new Setter(TemplatedControl.ForegroundProperty, Brush(PrimaryText)) }
        });
    }

    private static Style ButtonTemplateStyle(string state, string background, string foreground, string border)
    {
        var style = new Style(selector => selector.OfType<Button>()
            .Class(state)
            .Template()
            .OfType<ContentPresenter>()
            .Name("PART_ContentPresenter"));
        style.Setters.Add(new Setter(ContentPresenter.BackgroundProperty, Brush(background)));
        style.Setters.Add(new Setter(ContentPresenter.ForegroundProperty, Brush(foreground)));
        style.Setters.Add(new Setter(ContentPresenter.BorderBrushProperty, Brush(border)));
        style.Setters.Add(new Setter(ContentPresenter.BorderThicknessProperty, new Thickness(1)));
        return style;
    }
}
