namespace EzerDigitals.Presentation.Views.Jobs;

public partial class TechnicianJobEditWindow
{
    public TechnicianJobEditWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => CustomerNameBox.Focus();
    }
}
