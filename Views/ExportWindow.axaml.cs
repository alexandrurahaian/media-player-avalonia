using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Media_Player.Objects;
using Media_Player.Scripts;

namespace Media_Player.Views;

public partial class ExportWindow : Window
{
    private static Externals.ExportParams exportParams = new Externals.ExportParams(string.Empty, false, true, new List<PlaylistObject>());
    private static List<PlaylistObject> all_playlists;
    public ExportWindow()
    {
        InitializeComponent();
            
        all_playlists = PlaylistHandler.GetPlaylists();


        foreach (PlaylistObject obj in all_playlists)
        {
            CheckBox check_box = new CheckBox();
            check_box.Tag = obj;
            check_box.Content = obj.name;
            check_box.Foreground = (MainWindow.sprite_path.ToLowerInvariant().Contains("light")
                ? Brushes.Black
                : Brushes.Azure);
            check_box.IsChecked = false;
            check_box.Click += Check_boxOnClick;
            playlists_list.Items.Add(check_box);
        }
    }
    private void Update()
    {
        int counted = 0;
        foreach (PlaylistObject playlist in exportParams.export_list)
            counted += playlist.playlist_items.Count;
        total_playlist_items_display.Text = $"Total playlist items: {counted}";

        save_playlist_item_playcounts_check.IsEnabled = exportParams.export_list.Count == 1;
        export_as_single_file_check.IsEnabled = exportParams.export_list.Count > 1;
        export_btn.IsEnabled = exportParams.export_list.Count > 0 && !string.IsNullOrEmpty(exportParams.export_path);

        if (!string.IsNullOrEmpty(exportParams.export_path)) export_path_display.Text = $"Export path: {exportParams.export_path}";
        else export_path_display.Text = $"Export path: none";
    }

    private void Check_boxOnClick(object? sender, RoutedEventArgs e)
    {
        CheckBox c = sender as CheckBox;
            
        if (c.IsChecked == true && !exportParams.export_list.Contains(c.Tag as PlaylistObject)) exportParams.export_list.Add(c.Tag as PlaylistObject);
        else if (c.IsChecked == false && exportParams.export_list.Contains(c.Tag as PlaylistObject)) exportParams.export_list.Remove(c.Tag as PlaylistObject);

        Update();
    }

    private void Select_all_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        exportParams.export_list = new List<PlaylistObject>(all_playlists);
        Update();
    }

    private void Deselect_all_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        exportParams.export_list.Clear();
        Update();
    }

    private async void Select_export_path_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        OpenFolderDialog ofd = new OpenFolderDialog();
        ofd.Title = "Select an export location";
        ofd.Directory = AppContext.BaseDirectory;

        string? n = await ofd.ShowAsync((App.Current as App).GetMainWindow());
        if (!string.IsNullOrEmpty(n))
        {
            exportParams.export_path = n;
            Update();
        }
    }

    private void Export_as_single_file_check_OnClick(object? sender, RoutedEventArgs e)
    {
        exportParams.single_file = export_as_single_file_check.IsChecked == true;
    }

    private void Save_playlist_item_playcounts_check_OnClick(object? sender, RoutedEventArgs e)
    {
        exportParams.save_play_counts = save_playlist_item_playcounts_check.IsChecked == true;
    }

    private async void Export_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        await Externals.Export(exportParams);
    }
}