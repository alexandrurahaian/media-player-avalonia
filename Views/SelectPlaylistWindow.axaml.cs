using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Media_Player.Objects;
using Media_Player.Scripts;

namespace Media_Player.Views;

public partial class SelectPlaylistWindow : Window
{
    public SelectPlaylistWindow(List<PlaylistObject> fetched_playlists)
    {
        InitializeComponent();
        foreach (PlaylistObject playlist in fetched_playlists)
        {
            ComboBoxItem new_item = new ComboBoxItem();
            new_item.Name = playlist.name;
            new_item.Content = playlist.name;
            playlist_selector_box.Items.Add(new_item);
        }   
    }

    private void Confirm_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        ComboBoxItem ?selected_playlist_item = playlist_selector_box.SelectedItem as ComboBoxItem;
        if (selected_playlist_item != null)
        {
            PlaylistHandler.selected_playlist = PlaylistHandler.LoadPlaylist(selected_playlist_item.Content as string);
            Console.WriteLine($"Selected: {PlaylistHandler.selected_playlist.name}");
            //DialogResult = true;
            this.Close();
        }
        else
        {
            MessageBox.Show("Please select a playlist first!", "No playlist selected", MessageBoxButton.OK, MessageBoxIcon.Error);
        }
    }

    private void Cancel_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        this.Close();
    }
}