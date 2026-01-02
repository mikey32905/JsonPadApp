using JsonPad.Models;
using JsonPad.ViewModels;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace JsonPad
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        #region Members

        MainViewModel viewModel;

        private string currentFilePath = null;

        #endregion Members

        public MainWindow()
        {
            InitializeComponent();
            viewModel = new MainViewModel();
            DataContext = viewModel;

            viewModel.ErrorOccurred += ViewModel_ErrorOccurred;
            viewModel.RefreshListViewRequested += ViewModel_RefreshListViewRequested;
            viewModel.ExitEditModeRequested += ViewModel_ExitEditModeRequested;
        }


        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            viewModel.AddJsonItem();
        }

        private void CancelEditButton_Click(object sender, RoutedEventArgs e)
        {
            ExitEditMode();
            viewModel.UpdateStatus("Edit cancelled");
        }
        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn?.Tag is JsonItem item)
            {
                viewModel.JsonItems.Remove(item);
                viewModel.UpdateStatus($"Removed: {item.Key}");
            }
        }
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            viewModel.PerformClearAllItems();
        }
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (viewModel.JsonItems.Count == 0)
            {
                viewModel.UpdateStatus("No items to save. Please add JSON items first.", true);
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*",
                DefaultExt = ".json",
                FileName = string.IsNullOrEmpty(currentFilePath)
                    ? "data.json"
                    : Path.GetFileName(currentFilePath)
            };

            if (!string.IsNullOrEmpty(currentFilePath))
            {
                saveFileDialog.InitialDirectory = Path.GetDirectoryName(currentFilePath);
            }

            if (saveFileDialog.ShowDialog() == true)
            {
                if (viewModel.SaveJsonFile(saveFileDialog.FileName))
                {
                    currentFilePath = saveFileDialog.FileName;
                    viewModel.UpdateWindowTitle(currentFilePath);
                }
            }
        }
        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                currentFilePath = openFileDialog.FileName;

                if (!string.IsNullOrEmpty(currentFilePath) && viewModel.LoadJsonFile(currentFilePath))
                {
                    viewModel.UpdateWindowTitle(currentFilePath);
                    viewModel.UpdateStatus($"Loaded {viewModel.JsonItems.Count} items from {Path.GetFileName(openFileDialog.FileName)}");
                }
            }
           
        }
        private void KeyTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Return)
            {
                viewModel.WasValueTextboxFocused = true;
            }
        }
       private void ValueTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            //if (e.Key == System.Windows.Input.Key.Return)
            //{
            //    viewModel.AddJsonItem();
            //}
        }

        private void ValueTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string value = ValueTextBox.Text.Trim();
            string typeHint = viewModel.DetectValueType(value);
            viewModel.ValueTypeHintText = typeHint != "String" ? $"Will be saved as: {typeHint}" : "";
        }
        private void JsonItemsListView_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (JsonItemsListView.SelectedItem is JsonItem item)
            {
                EnterEditMode(item);
            }
        }
        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn?.Tag is JsonItem item)
            {
                EnterEditMode(item);
            }
        }

        #region Methods

        private void ViewModel_ExitEditModeRequested(object? sender, EventArgs e)
        {
            ExitEditMode();
        }


        private void ViewModel_RefreshListViewRequested(object? sender, EventArgs e)
        {
            JsonItemsListView.Items.Refresh();
        }

        private void ViewModel_ErrorOccurred(object? sender, bool aIsError)
        {
            if (aIsError)
            {
                StatusTextBlock.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(211, 47, 47));
            }
            else
            {
                StatusTextBlock.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(25, 118, 210));
            }
        }


        private void EnterEditMode(JsonItem item)
        {
            viewModel.editingItem = item;
            viewModel.EnteredKeyText = item.Key;
            viewModel.EnteredValueText = item.Value;

            AddButton.Content = "Update Item";
            AddButton.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(255, 152, 0)); // Orange

            EditModeText.Text = $"Editing: {item.Key}";
            CancelEditButton.Visibility = Visibility.Visible;

            KeyTextBox.Focus();
            KeyTextBox.SelectAll();

            viewModel.UpdateStatus($"Editing: {item.Key}");
        }

        private void ExitEditMode()
        {
            viewModel.editingItem = null;
            KeyTextBox.Clear();
            ValueTextBox.Clear();

            AddButton.Content = "Add Item";
            AddButton.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(76, 175, 80)); // Green

            EditModeText.Text = "Add JSON Items";
            CancelEditButton.Visibility = Visibility.Collapsed;

            KeyTextBox.Focus();
        }





        #endregion Methods


    }
}