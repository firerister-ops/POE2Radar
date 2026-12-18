using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Input;

namespace POE2Radar.Overlay;

public sealed record QuestSettings(
    [property: JsonPropertyName("quests")] bool Quests = true,
    [property: JsonPropertyName("route")] bool Route = true,
    [property: JsonPropertyName("tiles")] bool Tiles = true,
    [property: JsonPropertyName("reveal")] bool Reveal = true);

public sealed record Choice(string? Id, string Label)
{
    public static readonly Choice Automatic = new(null, "По квесту");
}

public sealed record QuestView(string Character, string Zone, string Objective, Choice[] Choices)
{
    public static readonly QuestView Empty = new("—", "—", "—", [Choice.Automatic]);
}

public interface IQuestSession
{
    void Run(CancellationToken stop, Action<QuestView> update);
    QuestSettings Settings { set; }
    string? Manual { set; }
}

public partial class QuestWindow : Window
{
    private readonly string _file;
    private readonly IQuestSession _session;
    private CancellationTokenSource? _running;
    private bool _closing;
    private Choice[]? _choices;

    [STAThread]
    public static void Main()
    {
        var path = Environment.GetEnvironmentVariable("POE2RADAR_CONFIG_DIR");
        var config = !string.IsNullOrEmpty(path) && Path.IsPathFullyQualified(path)
            ? path : Path.Combine(AppContext.BaseDirectory, "config");
        var app = new Application();
        app.Run(new QuestWindow(config, new QuestSession(config)));
    }

    public QuestWindow(string directory, IQuestSession session)
    {
        InitializeComponent();
        _file = Path.Combine(directory, "quest_settings.json");
        _session = session;
        QuestSettings settings = new();
        try
        {
            if (File.Exists(_file))
                settings = JsonSerializer.Deserialize<QuestSettings>(File.ReadAllText(_file))
                    ?? throw new JsonException("Пустой файл настроек.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        { ShowError(ex.Message); }

        _session.Settings = settings;
        Quests.IsChecked = settings.Quests;
        Route.IsChecked = settings.Route;
        Tiles.IsChecked = settings.Tiles;
        Reveal.IsChecked = settings.Reveal;
        foreach (var toggle in new[] { Quests, Route, Tiles, Reveal })
        {
            toggle.Checked += SaveSettings;
            toggle.Unchecked += SaveSettings;
        }
        Target.SelectionChanged += (_, _) => _session.Manual = (Target.SelectedItem as Choice)?.Id;
        UpdateView(QuestView.Empty);
    }

    private void SaveSettings(object sender, RoutedEventArgs e)
    {
        var settings = new QuestSettings(Quests.IsChecked == true, Route.IsChecked == true,
            Tiles.IsChecked == true, Reveal.IsChecked == true);
        _session.Settings = settings;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(settings));
            ShowError("");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { ShowError(ex.Message); }
    }

    private void UpdateView(QuestView view)
    {
        Character.Text = view.Character;
        Zone.Text = view.Zone;
        Objective.Text = view.Objective;
        if (_choices == view.Choices) return;
        _choices = view.Choices;
        Target.ItemsSource = _choices;
        Target.SelectedIndex = 0;
    }

    private void ShowError(string message)
    {
        Error.Text = message;
        Error.Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void ToggleSession(object sender, RoutedEventArgs e)
    {
        if (_running is not null) { _running.Cancel(); return; }
        using var owner = new CancellationTokenSource();
        _running = owner;
        Start.Content = "Стоп";
        ShowError("");
        try
        {
            await Task.Factory.StartNew(() => _session.Run(owner.Token, view =>
                Dispatcher.InvokeAsync(() => { if (_running == owner) UpdateView(view); })),
                CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally
        {
            _running = null;
            Start.Content = "Старт";
            UpdateView(QuestView.Empty);
            if (_closing) Close();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_running is not null)
        {
            e.Cancel = true;
            _closing = true;
            _running.Cancel();
        }
        base.OnClosing(e);
    }

    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
}
