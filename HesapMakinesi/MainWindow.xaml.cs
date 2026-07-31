using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using HesapMakinesi.ViewModels;

namespace HesapMakinesi;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private static readonly HashSet<char> AppendableChars = new()
    {
        '0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
        '.', '+', '-', '*', '/', '^', '%', '(', ')'
    };

    public MainWindow()
    {
        InitializeComponent();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (DataContext is not CalculatorViewModel vm || string.IsNullOrEmpty(e.Text))
            return;

        char c = e.Text[0];
        if (c == ',') c = '.'; // Türkçe klavyede ondalık ayırıcı virgül

        if (AppendableChars.Contains(c))
        {
            vm.AppendCommand.Execute(c.ToString());
            e.Handled = true;
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not CalculatorViewModel vm)
            return;

        switch (e.Key)
        {
            case Key.Enter:
                vm.EqualsCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Back:
                vm.BackspaceCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Escape:
                vm.ClearCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Delete:
                vm.ClearEntryCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}