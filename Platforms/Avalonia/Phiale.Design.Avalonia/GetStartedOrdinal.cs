using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Phiale.Design.Avalonia;

internal sealed class GetStartedOrdinal : TextBlock
{
    private Control? _container;
    private ItemsControl? _items;

    protected override Type StyleKeyOverride => typeof(TextBlock);

    public GetStartedOrdinal()
    {
        Loaded += (_, _) =>
        {
            foreach (var ancestor in this.GetVisualAncestors())
            {
                if (ancestor is not Control container || ItemsControl.ItemsControlFromItemContainer(container) is not { } items)
                    continue;

                _container = container;
                _items = items;
                items.ContainerIndexChanged += OnIndexChanged;
                Update(items.IndexFromContainer(container));
                break;
            }
        };
        Unloaded += (_, _) =>
        {
            if (_items != null) _items.ContainerIndexChanged -= OnIndexChanged;
            _items = null;
            _container = null;
        };
    }

    private void OnIndexChanged(object? sender, ContainerIndexChangedEventArgs args)
    {
        if (ReferenceEquals(args.Container, _container)) Update(args.NewIndex);
    }

    private void Update(int index) => Text = index < 0 ? "" : (index + 1).ToString(CultureInfo.CurrentUICulture);
}