using MudBlazor;

namespace Dilcore.WebApp.Components.Themes;

public static class FutureSlateTheme
{
    public static readonly MudTheme Default = CreateDefaultTheme();

    private static MudTheme CreateDefaultTheme()
    {
        var theme = new MudTheme()
        {
            LayoutProperties = CreateLayoutProperties(),
            PaletteLight = CreateLightPalette(),
            PaletteDark = CreateDarkPalette()
        };

        ApplyTypography(theme);
        ApplyShadowlessElevation(theme);
        return theme;
    }

    private static LayoutProperties CreateLayoutProperties()
    {
        return new LayoutProperties()
        {
            DefaultBorderRadius = "0.75rem",
        };
    }

    private static PaletteLight CreateLightPalette()
    {
        var palette = new PaletteLight();
        ApplyLightBrandColors(palette);
        ApplyLightSurfaceColors(palette);
        ApplyLightTextColors(palette);
        ApplyLightLineColors(palette);
        ApplyLightStatusColors(palette);
        return palette;
    }

    private static void ApplyLightBrandColors(PaletteLight palette)
    {
        palette.Primary = "#5E6AD2";
        palette.Secondary = "#414141";
        palette.Black = "#000000";
        palette.White = "#FFFFFF";
    }

    private static void ApplyLightSurfaceColors(PaletteLight palette)
    {
        palette.Background = "#FFFFFF";
        palette.Surface = "#F9FAFB";
        palette.AppbarBackground = "#F9FAFB";
        palette.AppbarText = "#0F172A";
        palette.DrawerBackground = "#F9FAFB";
        palette.DrawerText = "#0F172A";
        palette.DrawerIcon = "#64748B";
    }

    private static void ApplyLightTextColors(PaletteLight palette)
    {
        palette.TextPrimary = "#0F172A";
        palette.TextSecondary = "#64748B";
        palette.ActionDefault = "#0F172A";
        palette.ActionDisabled = "#E4E4E7";
        palette.ActionDisabledBackground = "#F9FAFB";
    }

    private static void ApplyLightLineColors(PaletteLight palette)
    {
        palette.Divider = "#E4E4E7";
        palette.DividerLight = "#E4E4E7";
        palette.TableLines = "#E4E4E7";
        palette.LinesDefault = "#E4E4E7";
        palette.LinesInputs = "#E4E4E7";
    }

    private static void ApplyLightStatusColors(PaletteLight palette)
    {
        palette.Success = "#10B981";
        palette.Warning = "#F59E0B";
        palette.Error = "#EF4444";
        palette.Info = "#3B82F6";
    }

    private static PaletteDark CreateDarkPalette()
    {
        var palette = new PaletteDark();
        ApplyDarkBrandColors(palette);
        ApplyDarkSurfaceColors(palette);
        ApplyDarkTextColors(palette);
        ApplyDarkLineColors(palette);
        ApplyDarkStatusColors(palette);
        return palette;
    }

    private static void ApplyDarkBrandColors(PaletteDark palette)
    {
        palette.Primary = "#5E6AD2";
        palette.PrimaryContrastText = "#FFFFFF";
        palette.Secondary = "#414141";
        palette.Black = "#000000";
        palette.White = "#FFFFFF";
    }

    private static void ApplyDarkSurfaceColors(PaletteDark palette)
    {
        palette.Background = "#09090B";
        palette.AppbarBackground = "#18181B";
        palette.AppbarText = "#FFFFFF";
        palette.DrawerBackground = "#09090B";
        palette.DrawerText = "#A1A1AA";
        palette.DrawerIcon = "#A1A1AA";
        palette.Surface = "#18181B";
    }

    private static void ApplyDarkTextColors(PaletteDark palette)
    {
        palette.TextPrimary = "#FAFAFA";
        palette.TextSecondary = "#A1A1AA";
        palette.ActionDefault = "#A1A1AA";
        palette.ActionDisabled = "#27272A";
        palette.ActionDisabledBackground = "#121212";
    }

    private static void ApplyDarkLineColors(PaletteDark palette)
    {
        palette.Divider = "#27272A";
        palette.DividerLight = "#27272A";
        palette.TableLines = "#27272A";
        palette.LinesDefault = "#27272A";
        palette.LinesInputs = "#27272A";
    }

    private static void ApplyDarkStatusColors(PaletteDark palette)
    {
        palette.Success = "#10B981";
        palette.Warning = "#F59E0B";
        palette.Error = "#EF4444";
        palette.Info = "#3B82F6";
    }

    private static void ApplyTypography(MudTheme theme)
    {
        ApplyDefaultTypography(theme);
        ApplyHeadingTypography(theme);
        theme.Typography.Button.TextTransform = "none";
    }

    private static void ApplyDefaultTypography(MudTheme theme)
    {
        theme.Typography.Default.FontFamily = new[] { "Inter", "sans-serif" };
        theme.Typography.Default.FontSize = "0.875rem";
        theme.Typography.Default.FontWeight = "400";
        theme.Typography.Default.LineHeight = "1.43";
        theme.Typography.Default.LetterSpacing = ".01071em";
    }

    private static void ApplyHeadingTypography(MudTheme theme)
    {
        theme.Typography.H1.FontSize = "6rem";
        theme.Typography.H1.FontWeight = "300";
        theme.Typography.H1.LineHeight = "1.167";
        theme.Typography.H1.LetterSpacing = "-.01562em";
    }

    private static void ApplyShadowlessElevation(MudTheme theme)
    {
        // Custom Shadows (Shadowless Elevation)
        // We simulate a 1px border using box-shadow to avoid layout shifts and ensure compatibility with MudPaper's Elevation property.
        string shadowlessBorder = "0px 0px 0px 1px var(--mud-palette-lines-default)";

        for (int i = 1; i < 25; i++)
        {
            theme.Shadows.Elevation[i] = shadowlessBorder;
        }
    }
}
