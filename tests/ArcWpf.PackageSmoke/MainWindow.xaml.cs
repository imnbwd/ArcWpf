using ArcWpf.Controls;

namespace ArcWpf.PackageSmoke;

public partial class MainWindow : ArcWindow
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public ArcMessageBoxResult Confirm()
    {
        return ArcMessageBox.Show(new ArcMessageBoxOptions
        {
            Message = "Install the packaged UI.",
            Buttons = ArcMessageBoxButtons.YesNo,
            Icon = ArcMessageBoxIcon.Question
        }, owner: this);
    }
}
