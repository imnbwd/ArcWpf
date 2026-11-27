using System.Windows;
using System.Windows.Controls;

namespace ArcWpf.Controls;

/// <summary>Single-choice horizontal selector with native ListBox selection, bindings and automation.</summary>
public class ArcSegmentedControl : ListBox
{
    static ArcSegmentedControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcSegmentedControl),
            new FrameworkPropertyMetadata(typeof(ArcSegmentedControl)));
        SelectionModeProperty.OverrideMetadata(typeof(ArcSegmentedControl),
            new FrameworkPropertyMetadata(SelectionMode.Single, null, (_, _) => SelectionMode.Single));
    }
}
