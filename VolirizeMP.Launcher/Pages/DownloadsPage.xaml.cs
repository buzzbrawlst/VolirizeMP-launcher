using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using VolirizeMP.Launcher.Models;
using VolirizeMP.Launcher.Services;

namespace VolirizeMP.Launcher.Pages;

public partial class DownloadsPage : UserControl
{
    private readonly BuildLibraryService _library = new();
    private readonly ObservableCollection<LocalBuild> _builds = [];
    private string? _selectedFolder;

    public DownloadsPage()
    {
        InitializeComponent();
        BuildsList.ItemsSource = _builds;
        foreach (var build in _library.Load().OrderByDescending(x => x.IsFavourite).ThenByDescending(x => x.LastPlayedUtc))
            _builds.Add(build);
        RefreshList();
        FormStatus.Text = "Build details are stored locally.";
    }

    private void RefreshList()
    {
        BuildCountText.Text = $"{_builds.Count} BUILD{(_builds.Count == 1 ? "" : "S")}";
        EmptyState.Visibility = _builds.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Persist()
    {
        _library.Save(_builds);
        RefreshList();
        BuildsList.Items.Refresh();
    }

    private void AddBuild_Click(object sender, RoutedEventArgs e)
    {
        BuildNameBox.Text = "Fortnite OG";
        SeasonBox.Text = "Chapter 1";
        VersionBox.Clear();
        ArgumentsBox.Clear();
        InstallPathBox.Text = "Choose the folder containing FortniteGame…";
        _selectedFolder = null;
        FormStatus.Text = "Choose an existing game folder.";
        BuildNameBox.Focus();
    }

    private void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select the Fortnite installation folder", Multiselect = false };
        if (dialog.ShowDialog() != true) return;
        _selectedFolder = dialog.FolderName;
        InstallPathBox.Text = _selectedFolder;
        FormStatus.Text = "Folder selected. Save to add it to your library.";
    }

    private void SaveBuild_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_selectedFolder) || !Directory.Exists(_selectedFolder))
        {
            FormStatus.Text = "Select a valid installation folder first.";
            return;
        }

        var build = new LocalBuild
        {
            Name = string.IsNullOrWhiteSpace(BuildNameBox.Text) ? "Fortnite Build" : BuildNameBox.Text.Trim(),
            Season = string.IsNullOrWhiteSpace(SeasonBox.Text) ? "Custom" : SeasonBox.Text.Trim(),
            Version = VersionBox.Text.Trim(),
            InstallPath = _selectedFolder,
            LaunchArguments = ArgumentsBox.Text.Trim()
        };

        var check = BuildLibraryService.Verify(build);
        build.VerificationStatus = check.Message;
        if (_builds.Any(x => string.Equals(x.InstallPath, build.InstallPath, StringComparison.OrdinalIgnoreCase)))
        {
            FormStatus.Text = "That installation is already in your library.";
            return;
        }

        _builds.Add(build);
        Persist();
        FormStatus.Text = check.IsValid ? "Build added. Core files detected." : "Build added, but verification found missing files.";
    }

    private void CancelAdd_Click(object sender, RoutedEventArgs e)
    {
        _selectedFolder = null;
        InstallPathBox.Text = "Choose the folder containing FortniteGame…";
        FormStatus.Text = "Selection cleared.";
    }

    private async void VerifyBuild_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not LocalBuild build) return;
        build.VerificationStatus = "Checking core files…";
        BuildsList.Items.Refresh();
        var result = await Task.Run(() => BuildLibraryService.Verify(build));
        build.VerificationStatus = result.Message;
        Persist();
    }

    private void SaveConfig_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not LocalBuild build) return;
        Persist();
        MessageBox.Show($"Launch configuration saved for {build.Name}.", "Volirize", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void FavouriteBuild_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not LocalBuild build) return;
        build.IsFavourite = !build.IsFavourite;
        Persist();
    }

    private void RemoveBuild_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not LocalBuild build) return;
        var answer = MessageBox.Show($"Remove '{build.Name}' from the Volirize library? The game files will not be deleted.",
            "Remove build", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;
        _builds.Remove(build);
        Persist();
    }

    private void LaunchBuild_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not LocalBuild build) return;
        var check = BuildLibraryService.Verify(build);
        build.VerificationStatus = check.Message;
        if (!check.IsValid)
        {
            Persist();
            MessageBox.Show(check.Message, "Build needs attention", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var executable = BuildLibraryService.FindFortniteExecutable(build.InstallPath);
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = Path.GetDirectoryName(executable)!,
                UseShellExecute = true,
                Arguments = build.LaunchArguments
            });
            build.LastPlayedUtc = DateTime.UtcNow;
            Persist();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Windows could not start this build. Some Fortnite versions require their original supported launcher or services.\n\n{ex.Message}",
                "Launch failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}