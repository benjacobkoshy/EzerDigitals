namespace EzerDigitals.Presentation.Views.Customers;

public partial class CustomerEditWindow
{
    public CustomerEditWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => NameBox.Focus();
    }
}
