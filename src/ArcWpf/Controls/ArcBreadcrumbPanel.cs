using System.Windows;
using System.Windows.Controls;

namespace ArcWpf.Controls;

/// <summary>Arranges a contiguous suffix of complete breadcrumb segments; only the
/// current location may be constrained when it is wider than the viewport.</summary>
public sealed class ArcBreadcrumbPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            width += child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        if (ItemsControl.GetItemsOwner(this) is ArcBreadcrumbBar owner)
            owner.ReportPathWidth(width);

        if (InternalChildren.Count > 0 && double.IsFinite(availableSize.Width))
        {
            var last = InternalChildren[InternalChildren.Count - 1];
            if (last.DesiredSize.Width > availableSize.Width)
            {
                last.Measure(new Size(availableSize.Width, availableSize.Height));
                height = Math.Max(height, last.DesiredSize.Height);
            }
        }
        return new Size(Math.Min(width, availableSize.Width), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var start = InternalChildren.Count - 1;
        if (start < 0) return finalSize;
        var current = InternalChildren[start];
        var width = Math.Min(current.DesiredSize.Width, finalSize.Width);
        while (start > 0)
        {
            var candidate = InternalChildren[start - 1];
            if (width + candidate.DesiredSize.Width > finalSize.Width + 0.1) break;
            width += candidate.DesiredSize.Width;
            start--;
        }

        double x = 0;
        for (var i = 0; i < InternalChildren.Count; i++)
        {
            var child = InternalChildren[i];
            var hidden = i < start;
            if (child is ArcBreadcrumbItem item) item.SetOverflowed(hidden);
            if (hidden)
            {
                child.Arrange(new Rect(0, 0, 0, 0));
                continue;
            }
            var childWidth = Math.Min(child.DesiredSize.Width, Math.Max(0, finalSize.Width - x));
            child.Arrange(new Rect(x, 0, childWidth, finalSize.Height));
            x += childWidth;
        }
        return finalSize;
    }
}
