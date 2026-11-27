using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using ArcWpf.Behaviors;
using ArcWpf.Controls;
using Xunit;

namespace ArcWpf.Tests;

public sealed class P0ContractTests
{
    [Fact]
    public void Implicit_data_grid_keeps_editability_and_auto_column_defaults()
    {
        RunSta(() =>
        {
            var host = CreateHost();
            try
            {
                var ordinary = new DataGrid
                {
                    Style = (Style)host.FindResource(typeof(DataGrid))
                };
                Assert.False(ordinary.IsReadOnly);
                Assert.True(ordinary.AutoGenerateColumns);
                Assert.True(ordinary.CanUserAddRows);
                Assert.True(ordinary.CanUserResizeRows);

                var readOnly = new DataGrid
                {
                    Style = (Style)host.FindResource("ReadOnlyDataGridStyle")
                };
                Assert.True(readOnly.IsReadOnly);
                Assert.False(readOnly.AutoGenerateColumns);
                Assert.False(readOnly.CanUserAddRows);
                Assert.False(readOnly.CanUserResizeRows);
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Context_menu_item_visuals_are_opt_in_not_implicit_for_menu_bar()
    {
        RunSta(() =>
        {
            var host = CreateHost();
            try
            {
                // No implicit menu-item style in ArcWpf. Standard Menu and
                // custom application menus retain their original WPF defaults.
                var contextItemStyle = Assert.IsType<Style>(host.FindResource("ContextMenuItemStyle"));
                // WPF may return its built-in MenuItem theme style. We only
                // assert the ArcWpf context-menu template is not applied implicitly.
                Assert.NotSame(contextItemStyle, host.TryFindResource(typeof(MenuItem)));
                var item = new MenuItem { Header = "Open", Style = contextItemStyle };
                Assert.True(item.ApplyTemplate());
                Assert.NotNull(item.Template.FindName("Row", item));
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Password_tracking_can_toggle_without_observing_disabled_changes()
    {
        RunSta(() =>
        {
            var box = new PasswordBox();
            InputAssist.SetTrackPassword(box, true);
            Assert.True(InputAssist.GetIsEmpty(box));

            box.Password = "temporary-value";
            Assert.False(InputAssist.GetIsEmpty(box));

            InputAssist.SetTrackPassword(box, false);
            box.Clear();
            Assert.False(InputAssist.GetIsEmpty(box));

            InputAssist.SetTrackPassword(box, true);
            Assert.True(InputAssist.GetIsEmpty(box));

            InputAssist.SetTrackPassword(box, false);
            box.Password = "new-value";
            Assert.True(InputAssist.GetIsEmpty(box));

            InputAssist.SetTrackPassword(box, true);
            Assert.False(InputAssist.GetIsEmpty(box));
            InputAssist.SetTrackPassword(box, false);
        });
    }

    [Fact]
    public void Form_field_refreshes_its_name_and_error_and_restores_replaced_child()
    {
        RunSta(() =>
        {
            var input = new TextBox();
            var field = new FormField { Content = input, Label = "First name", Error = "Required" };
            Assert.Equal("First name", AutomationProperties.GetName(input));
            Assert.Equal("Required", AutomationProperties.GetHelpText(input));
            Assert.True(InputAssist.GetIsInvalid(input));

            field.Label = "Full name";
            field.Error = "Too short";
            Assert.Equal("Full name", AutomationProperties.GetName(input));
            Assert.Equal("Too short", AutomationProperties.GetHelpText(input));

            field.Error = "";
            Assert.Equal("", AutomationProperties.GetHelpText(input));
            Assert.False(InputAssist.GetIsInvalid(input));

            field.Error = "Required again";
            var replacement = new PasswordBox();
            field.Content = replacement;
            Assert.Equal("", AutomationProperties.GetName(input));
            Assert.Equal("", AutomationProperties.GetHelpText(input));
            Assert.False(InputAssist.GetIsInvalid(input));
            Assert.Equal("Full name", AutomationProperties.GetName(replacement));
            Assert.Equal("Required again", AutomationProperties.GetHelpText(replacement));
            Assert.True(InputAssist.GetIsInvalid(replacement));

            field.Label = "";
            field.Error = "";
            Assert.Equal("", AutomationProperties.GetName(replacement));
            Assert.Equal("", AutomationProperties.GetHelpText(replacement));
            Assert.False(InputAssist.GetIsInvalid(replacement));
        });
    }

    [Fact]
    public void Form_field_respects_host_owned_automation_data_and_error_flags()
    {
        RunSta(() =>
        {
            var input = new TextBox();
            AutomationProperties.SetName(input, "Business label");
            AutomationProperties.SetHelpText(input, "Instructions from host");
            InputAssist.SetIsInvalid(input, true);

            var field = new FormField
            {
                Label = "Form label",
                Error = "Form error",
                Content = input
            };
            Assert.Equal("Business label", AutomationProperties.GetName(input));
            Assert.Equal("Instructions from host", AutomationProperties.GetHelpText(input));
            Assert.True(InputAssist.GetIsInvalid(input));

            field.Label = "Changed";
            field.Error = "";
            Assert.Equal("Business label", AutomationProperties.GetName(input));
            Assert.Equal("Instructions from host", AutomationProperties.GetHelpText(input));
            Assert.True(InputAssist.GetIsInvalid(input));

            field.Content = null;
            Assert.Equal("Business label", AutomationProperties.GetName(input));
            Assert.Equal("Instructions from host", AutomationProperties.GetHelpText(input));
            Assert.True(InputAssist.GetIsInvalid(input));
        });
    }

    [Fact]
    public void Form_field_does_not_replace_host_bound_automation_names()
    {
        RunSta(() =>
        {
            var input = new TextBox();
            BindingOperations.SetBinding(input, AutomationProperties.NameProperty,
                new Binding("Caption") { Source = new CaptionSource() });
            var field = new FormField { Label = "Fallback", Content = input };
            Assert.True(BindingOperations.IsDataBound(input, AutomationProperties.NameProperty));
            Assert.Equal("", AutomationProperties.GetName(input));
            field.Label = "Changed";
            Assert.True(BindingOperations.IsDataBound(input, AutomationProperties.NameProperty));
        });
    }

    private sealed class CaptionSource { public string Caption { get; } = ""; }

    private static ArcWindow CreateHost()
    {
        var host = new ArcWindow();
        host.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
        });
        return host;
    }

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "WPF test timed out.");
        if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
