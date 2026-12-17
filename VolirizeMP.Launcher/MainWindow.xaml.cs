using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using VolirizeMP.Launcher.Models;
using VolirizeMP.Launcher.Services;
using VolirizeMP.Launcher.Pages;

namespace VolirizeMP.Launcher;

public partial class MainWindow : Window
{
    private readonly ApiService _api = new();
    private string? _token;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        ShowPage("home");
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _token = SessionStore.Load();
        if (!string.IsNullOrWhiteSpace(_token))
        {
            var profile = await _api.GetMeAsync(_token);
            if (profile is not null) SetSignedIn(profile);
            else { SessionStore.Clear(); _token = null; }
        }

        var online = await _api.CheckBackendAsync();
        StatusText.Text = online ? "Backend online" : "Backend offline";
        StatusDot.Fill = online ? Brushes.LightGreen : Brushes.IndianRed;
    }

    private void SetSignedIn(UserProfile user)
    {
        var name = string.IsNullOrWhiteSpace(user.GlobalName) ? user.Username : user.GlobalName;
        SignedInText.Text = string.IsNullOrWhiteSpace(name) ? "Signed in" : name;
    }

    private void ShowPage(string page)
    {
        PageTitle.Text = page switch
        {
            "home" => "Home",
            "news" => "News",
            "downloads" => "My Builds",
            "account" => "Account",
            "settings" => "Settings",
            _ => "Home"
        };

        switch (page)
        {
            case "home":
                var home = new HomePage();
                home.NavigationRequested += (_, _) => ShowPage("downloads");
                PageHost.Content = home;
                break;
            case "news":
                PageHost.Content = new NewsPage(_api, _token);
                break;
            case "downloads":
                PageHost.Content = new DownloadsPage();
                break;
            case "account":
                PageHost.Content = new AccountPage(_token, SignOut);
                break;
            case "settings":
                PageHost.Content = new SettingsPage();
                break;
        }

        var active = new SolidColorBrush(Color.FromRgb(24, 52, 90));
        HomeButton.Background = page == "home" ? active : Brushes.Transparent;
        NewsButton.Background = page == "news" ? active : Brushes.Transparent;
        DownloadsButton.Background = page == "downloads" ? active : Brushes.Transparent;
        AccountButton.Background = page == "account" ? active : Brushes.Transparent;
    }

    private void SignOut()
    {
        SessionStore.Clear();
        _token = null;
        SignedInText.Text = "Not signed in";
        ShowPage("account");
    }

    private void Home_Click(object sender, RoutedEventArgs e) => ShowPage("home");
    private void News_Click(object sender, RoutedEventArgs e) => ShowPage("news");
    private void Downloads_Click(object sender, RoutedEventArgs e) => ShowPage("downloads");
    private void Account_Click(object sender, RoutedEventArgs e) => ShowPage("account");
    private void Settings_Click(object sender, RoutedEventArgs e) => ShowPage("settings");
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void WindowHeader_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Launch_Click(object sender, RoutedEventArgs e) => ShowPage("downloads");
}