using System.Windows;
using System.Windows.Controls;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator;

internal sealed class TranslationSettingsWindow : Window
{
    private readonly PluginSettingsProvider _settingsProvider;
    private readonly PasswordBox _apiKeyBox = new();
    private readonly TextBox _apiBaseUrlBox = new();
    private readonly ComboBox _modelBox = new();

    public TranslationSettingsWindow(PluginSettingsProvider settingsProvider)
    {
        _settingsProvider = settingsProvider;
        var settings = _settingsProvider.LoadForEditing();

        Title = "DeepSeek 翻译设置";
        Width = 480;
        Height = 300;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;

        _apiKeyBox.MaxLength = 256;
        _apiBaseUrlBox.Text = settings.ApiBaseUrl;

        AddModel("deepseek-v4-flash（推荐）", "deepseek-v4-flash");
        AddModel("deepseek-v4-pro", "deepseek-v4-pro");
        if (!_modelBox.Items.Cast<ComboBoxItem>().Any(item => string.Equals(item.Tag as string, settings.Model, StringComparison.Ordinal)))
        {
            AddModel(settings.Model, settings.Model);
        }

        _modelBox.SelectedValuePath = nameof(ComboBoxItem.Tag);
        _modelBox.SelectedValue = settings.Model;

        Content = CreateContent(settings.HasApiKey);
    }

    private Grid CreateContent(bool hasApiKey)
    {
        var grid = new Grid
        {
            Margin = new Thickness(20),
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(16) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(16) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        AddField(grid, hasApiKey ? "API Key（已配置）" : "API Key", _apiKeyBox, row: 0);
        AddField(grid, "API 地址", _apiBaseUrlBox, row: 2);
        AddField(grid, "模型", _modelBox, row: 4);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var cancelButton = new Button
        {
            Content = "取消",
            IsCancel = true,
            MinWidth = 80,
            Margin = new Thickness(0, 0, 8, 0),
        };
        var saveButton = new Button
        {
            Content = "保存",
            IsDefault = true,
            MinWidth = 80,
        };
        saveButton.Click += SaveButtonClick;
        buttons.Children.Add(cancelButton);
        buttons.Children.Add(saveButton);
        Grid.SetRow(buttons, 6);
        Grid.SetColumn(buttons, 1);
        grid.Children.Add(buttons);

        return grid;
    }

    private static void AddField(Grid grid, string label, Control control, int row)
    {
        var labelControl = new TextBlock
        {
            Text = label,
            VerticalAlignment = VerticalAlignment.Center,
        };
        control.MinHeight = 30;
        control.VerticalContentAlignment = VerticalAlignment.Center;

        Grid.SetRow(labelControl, row);
        Grid.SetColumn(labelControl, 0);
        Grid.SetRow(control, row);
        Grid.SetColumn(control, 1);
        grid.Children.Add(labelControl);
        grid.Children.Add(control);
    }

    private void AddModel(string displayName, string value)
    {
        _modelBox.Items.Add(new ComboBoxItem
        {
            Content = displayName,
            Tag = value,
        });
    }

    private void SaveButtonClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var model = _modelBox.SelectedValue as string ?? PluginSettings.DefaultModel;
            _settingsProvider.Save(_apiKeyBox.Password, _apiBaseUrlBox.Text, model);
            DialogResult = true;
        }
        catch (PluginConfigurationException exception)
        {
            MessageBox.Show(this, exception.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
