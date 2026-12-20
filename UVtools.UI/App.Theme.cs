using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Media;
using Avalonia.Styling;
using SukiUI;
using SukiUI.ControlsAnimation;
using SukiUI.Enums;
using SukiUI.Models;

namespace UVtools.UI;

public partial class App
{
    /// <summary>
    /// The calibration of the control animations (menus, popups, dialogs, toggles, tabs, ...).
    /// </summary>
    public enum ApplicationAnimations
    {
        [Description("Normal: full animations")]
        Normal,

        [Description("Lite: sober animations")]
        Lite,

        [Description("Minimal: only press and state feedback")]
        Minimal,
    }

    /// <summary>
    /// The spacing and sizing of the controls.
    /// </summary>
    public enum ApplicationCompactness
    {
        [Description("Super compact")]
        SuperCompact,

        [Description("Compact")]
        Compact,

        [Description("Normal")]
        Normal,

        [Description("Big")]
        Big,
    }

    public static SukiTheme Theme { get; private set; } = null!;

    public static List<SukiColorTheme> ThemeColors { get; } = [];

    private static void SetupTheme()
    {
        Theme = SukiTheme.GetInstance();

        ThemeColors.AddRange([
            new SukiColorTheme("UVtools", new Color(255, 102, 20, 102), new Color(255, 20, 166, 166))
        ]);

        ThemeColors.AddRange(Theme.ColorThemes);

        ChangeBaseTheme(UserSettings.Instance.General.Theme);
        ChangeColorTheme(UserSettings.Instance.General.ThemeColor);
        ChangeAnimations(UserSettings.Instance.General.Animations);
        ChangeCompactness(UserSettings.Instance.General.Compactness);
    }

    /// <summary>
    /// Switches the control animation profile, it applies to the animations started afterwards.
    /// </summary>
    public static void ChangeAnimations(ApplicationAnimations animations)
    {
        SukiAnimationTheme.Use(animations switch
        {
            ApplicationAnimations.Normal => SukiAnimationProfile.Normal,
            ApplicationAnimations.Lite => SukiAnimationProfile.Lite,
            ApplicationAnimations.Minimal => SukiAnimationProfile.Minimal,
            _ => throw new ArgumentOutOfRangeException(nameof(animations), animations, null)
        });
    }

    /// <summary>
    /// Changes the spacing and sizing of the controls.
    /// </summary>
    public static void ChangeCompactness(ApplicationCompactness compactness)
    {
        Theme.ChangeCompactness(compactness switch
        {
            ApplicationCompactness.SuperCompact => SukiCompactness.SuperCompact,
            ApplicationCompactness.Compact => SukiCompactness.Compact,
            ApplicationCompactness.Normal => SukiCompactness.Normal,
            ApplicationCompactness.Big => SukiCompactness.Big,
            _ => throw new ArgumentOutOfRangeException(nameof(compactness), compactness, null)
        });
    }

    public static void ChangeBaseTheme(ApplicationTheme theme)
    {
        UserSettings.Instance.General.Theme = theme;
        switch (theme)
        {
            case ApplicationTheme.FluentSystem:
                Theme.ChangeBaseTheme(ThemeVariant.Default);
                break;
            case ApplicationTheme.FluentLight:
                Theme.ChangeBaseTheme(ThemeVariant.Light);
                break;
            case ApplicationTheme.FluentDark:
                Theme.ChangeBaseTheme(ThemeVariant.Dark);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(theme), theme, null);
        }
        //ChangeColorTheme(UserSettings.Instance.General.ThemeColor);
    }

    public static void ChangeColorTheme(SukiColorTheme color)
    {
        UserSettings.Instance.General.ThemeColor = color.DisplayName;
        Theme.ChangeColorTheme(color);
    }

    public static void ChangeColorTheme(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName)) return;
        var color = ThemeColors.FirstOrDefault(color => color.DisplayName == displayName);
        if (color is null)
        {
            return;
        }

        ChangeColorTheme(color);
    }
}