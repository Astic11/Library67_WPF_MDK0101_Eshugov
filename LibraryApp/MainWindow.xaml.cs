using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LibraryApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void SortColumn_Click(object sender, MouseButtonEventArgs e)
        {
            var textBlock = sender as TextBlock;
            if (textBlock != null)
            {
                string column = textBlock.Tag as string;
                if (!string.IsNullOrEmpty(column))
                {
                    var viewModel = DataContext as ViewModels.MainViewModel;
                    viewModel?.SortCommand.Execute(column);
                }
            }
        }
    }
}