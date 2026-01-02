using JsonPad.Models;
using JsonPad.Utilities;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace JsonPad.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        #region Members
        private string _titleText = "JSON File Creator";
        private string _inputSectionHeaderText = "Add JSON Items";
        private string _enteredKeyText = string.Empty;
        private string _enteredValueText = string.Empty;
        private string _currentStatusText = "Ready to create JSON file";
        private bool _wasKeyTextboxFocused = false;
        private bool _wasValueTextboxFocused = false;
        private string _valueTypeHintText = "Enter a value";

        private ObservableCollection<JsonItem> _jsonItems = new ObservableCollection<JsonItem>();

        #region Event Members

        public event EventHandler<bool> ErrorOccurred;
        public event EventHandler RefreshListViewRequested;
        public event EventHandler ExitEditModeRequested;

        #endregion Event Member


        #endregion Members

        public MainViewModel()
        {

        }

        #region Properties
        public JsonItem editingItem { get; set; } = null;


        public string TitleText
        {
            get { return _titleText; }
            set
            {
                _titleText = value;
                OnPropertyChanged(nameof(TitleText));
            }
        }


        public string InputSectionHeaderText
        {
            get { return _inputSectionHeaderText; }
            set
            {
                _inputSectionHeaderText = value;
                OnPropertyChanged(nameof(InputSectionHeaderText));
            }
        }


        public ObservableCollection<JsonItem> JsonItems
        {
            get { return _jsonItems; }
            set { _jsonItems = value; }
        }


        public string EnteredKeyText
        {
            get { return _enteredKeyText; }
            set
            {
                _enteredKeyText = value;
                OnPropertyChanged(nameof(EnteredKeyText));
            }
        }

        public string EnteredValueText
        {
            get { return _enteredValueText; }
            set
            {
                _enteredValueText = value;
                OnPropertyChanged(nameof(EnteredValueText));
            }
        }


        public string CurrentStatusText
        {
            get { return _currentStatusText; }
            set
            {
                _currentStatusText = value;
                OnPropertyChanged(nameof(CurrentStatusText));
            }
        }


        public bool WasKeyTextboxFocused
        {
            get { return _wasKeyTextboxFocused; }
            set
            {
                _wasKeyTextboxFocused = value;
                OnPropertyChanged(nameof(WasKeyTextboxFocused));
            }
        }


        public bool WasValueTextboxFocused
        {
            get { return _wasValueTextboxFocused; }
            set
            {
                _wasValueTextboxFocused = value;
                OnPropertyChanged(nameof(WasValueTextboxFocused));
            }
        }

       
        public string ValueTypeHintText
        {
            get { return _valueTypeHintText; }
            set 
            {
                _valueTypeHintText = value;
                OnPropertyChanged(nameof(ValueTypeHintText));
            }
        }


        #endregion Properties

        #region Methods

        public void AddJsonItem()
        {
            string key = EnteredKeyText.Trim();
            string value = EnteredValueText.Trim();

            if (string.IsNullOrEmpty(key))
            {
                UpdateStatus("Please enter a key.", true);
                return; // Key is required
            }

            // Check if we're editing an existing item
            if (editingItem != null)
            {
                // Check for duplicate keys (excluding the item being edited)
                foreach (var item in JsonItems)
                {
                    if (item != editingItem && item.Key == key)
                    {
                        UpdateStatus($"Key '{key}' already exists", true);
                        return;
                    }
                }

                // Validate JSON if it's an object or array
                if (!ValidateJsonValue(value))
                {
                    return;
                }

                // Update the existing item
                editingItem.Key = key;
                editingItem.Value = value;

                // Refresh the ListView
                RefreshListViewRequested?.Invoke(this, EventArgs.Empty);
 
                ExitEditModeRequested?.Invoke(this, EventArgs.Empty);
               
                UpdateStatus($"Updated: {key}");
            }
            else
            {

                // Check for duplicate keys
                foreach (var item in JsonItems)
                {
                    if (item.Key.Equals(key, StringComparison.InvariantCultureIgnoreCase))
                    {
                        UpdateStatus($"Key {key} already exists.", true);
                        return;
                    }
                }
                JsonItems.Add(new JsonItem { Key = key, Value = value });

                EnteredKeyText = string.Empty;
                EnteredValueText = string.Empty;
                WasKeyTextboxFocused = true;

                UpdateStatus($"Added item with key: {key}");
            }
            
        }

        public void PerformClearAllItems()
        {
            if (JsonItems.Count == 0)
            { 
                UpdateStatus("No items to clear.");
                return;
            }

            var result = MessageBox.Show(
                "Are you sure you want to clear all items?",
                "Confirm Clear All",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes) 
            {
                JsonItems.Clear();
                UpdateStatus("All items cleared.");
            }
        }

        public void UpdateStatus(string message, bool isError = false)
        {
            CurrentStatusText = message;

            ErrorOccurred?.Invoke(this, isError);
        }

        public bool LoadJsonFile(string filePath)
        {
            try
            {
                // Read the JSON file
                string jsonString = File.ReadAllText(filePath);

                // Parse the JSON
                var jsonDict = JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, JsonElement>>(jsonString);

                if (jsonDict == null)
                {
                    UpdateStatus("Failed to load JSON file", true);
                    return false;
                }

                // Clear existing items
                JsonItems.Clear();

                // Load items from JSON
                foreach (var kvp in jsonDict)
                {
                    string value = kvp.Value.ValueKind switch
                    {
                        JsonValueKind.String => kvp.Value.GetString(),
                        JsonValueKind.Number => kvp.Value.ToString(),
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        JsonValueKind.Null => "null",
                        JsonValueKind.Object => kvp.Value.GetRawText(),
                        JsonValueKind.Array => kvp.Value.GetRawText(),
                        _ => kvp.Value.ToString()
                    };

                    JsonItems.Add(new JsonItem { Key = kvp.Key, Value = value });
                }

                return true;
            }
            catch (JsonException ex)
            {
                UpdateStatus("Invalid JSON file", true);
                MessageBox.Show(
                    $"Error parsing JSON file: {ex.Message}",
                    "Invalid JSON",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return false;
            }
            catch (Exception ex)
            {
                UpdateStatus("Error loading file", true);
                MessageBox.Show(
                    $"Error loading file: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return false;
            }
        }

        public bool SaveJsonFile(string filePath)
        {
            try
            {
                // Create dictionary from items
                var jsonDict = new System.Collections.Generic.Dictionary<string, object>();
                foreach (var item in JsonItems)
                {
                    // Try to parse the value to maintain proper JSON types
                    object value;
                    string trimmedValue = item.Value?.Trim();

                    if (string.IsNullOrEmpty(trimmedValue))
                    {
                        value = "";
                    }
                    else if (trimmedValue.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                             trimmedValue.Equals("false", StringComparison.OrdinalIgnoreCase))
                    {
                        value = bool.Parse(trimmedValue);
                    }
                    else if (trimmedValue.Equals("null", StringComparison.OrdinalIgnoreCase))
                    {
                        value = null;
                    }
                    else if (double.TryParse(trimmedValue, out double numValue))
                    {
                        value = numValue;
                    }
                    else if ((trimmedValue.StartsWith("{") && trimmedValue.EndsWith("}")) ||
                             (trimmedValue.StartsWith("[") && trimmedValue.EndsWith("]")))
                    {
                        // Try to parse as JSON object or array
                        try
                        {
                            value = JsonSerializer.Deserialize<JsonElement>(trimmedValue);
                        }
                        catch
                        {
                            value = item.Value;
                        }
                    }
                    else
                    {
                        value = item.Value;
                    }

                    jsonDict[item.Key] = value;
                }

                // Serialize to JSON with formatting
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };
                string jsonString = JsonSerializer.Serialize(jsonDict, options);

                // Write to file
                File.WriteAllText(filePath, jsonString);

                UpdateStatus($"Saved successfully to {Path.GetFileName(filePath)}");

                MessageBox.Show(
                    $"JSON file saved successfully!\n\nLocation: {filePath}",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return true;
            }
            catch (Exception ex)
            {
                UpdateStatus("Error saving file", true);
                MessageBox.Show(
                    $"Error saving file: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return false;
            }
        }

        public void UpdateWindowTitle(string? currentFilePath)
        {
            if (!string.IsNullOrEmpty(currentFilePath))
            {
                TitleText = $"JSON File Creator - {Path.GetFileName(currentFilePath)}";
            }
            else
            {
                TitleText = "JSON File Creator";
            }
        }

        public string DetectValueType(string value)
        {
            if (string.IsNullOrEmpty(value)) return "String";

            if (value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("false", StringComparison.OrdinalIgnoreCase))
                return "Boolean";

            if (value.Equals("null", StringComparison.OrdinalIgnoreCase))
                return "Null";

            if (double.TryParse(value, out _))
                return "Number";

            if (value.StartsWith("[") && value.EndsWith("]"))
                return "Array";

            if (value.StartsWith("{") && value.EndsWith("}"))
                return "Object";

            return "String";
        }

        private bool ValidateJsonValue(string value)
        {
            value = value.Trim();

            // If it looks like JSON (array or object), validate it
            if ((value.StartsWith("[") && value.EndsWith("]")) ||
                (value.StartsWith("{") && value.EndsWith("}")))
            {
                try
                {
                    JsonDocument.Parse(value);
                    return true;
                }
                catch (JsonException ex)
                {
                    UpdateStatus("Invalid JSON format", true);
                    MessageBox.Show(
                        $"The value is not valid JSON:\n\n{ex.Message}\n\nPlease fix the JSON syntax.",
                        "Invalid JSON",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return false;
                }
            }

            return true;
        }

        


        #endregion Methods

    }
}

