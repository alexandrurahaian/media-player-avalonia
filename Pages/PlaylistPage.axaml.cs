using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Media_Player.Objects;
using Media_Player.Scripts;
using Media_Player.Views;

namespace Media_Player.Pages;

public partial class PlaylistPage : UserControl
{
    private ItemCollection ?previously_extracted = null;
    private bool opened_edit = false;
    private void GenerateFiles(string[] file_paths)
    {
        int index = 0;
        foreach (string f_path in file_paths)
        {
            string file_name = System.IO.Path.GetFileName(f_path);
            ListBoxItem item = new ListBoxItem();
            item.Name = $"Item{index}";
            item.Content = file_name;
            item.Tag = f_path;
            opened_files_list.Items.Add(item);
            index++;
        }
    }

    public void GeneratePlaylist(PlaylistObject playlist)
    {
            
        for (int i = 0; i < current_playlists.Items.Count; i++)
        {
            ListBoxItem ?fetched_item = current_playlists.Items[i] as ListBoxItem;
            if (fetched_item != null && fetched_item.Content.ToString().Contains(playlist.name))
            {
                current_playlists.Items.RemoveAt(i);
                break;
            } 
        }

        ListBoxItem playlist_item = new ListBoxItem();
        playlist_item.Name = playlist.name;
            
        playlist_item.Content = $"{playlist.name} --- Media items: {playlist.playlist_items.Count}";
        current_playlists.Items.Add(playlist_item);
    }
    
    #if DEBUG

    public PlaylistPage()
    {
        InitializeComponent();
    }
    
    #endif
    
    public PlaylistPage(ItemCollection selected_items)
    {
        InitializeComponent();
        this.DataContext = this;
        previously_extracted = selected_items;
        foreach (ListBoxItem item in selected_items)
        {
            ListBoxItem new_item = new ListBoxItem();
            new_item.Tag = item.Tag;
            new_item.Name = item.Name;
            new_item.Content = item.Content;
            opened_files_list.Items.Add(new_item);
        }
        count_display.Text = $"Selected items: {selected_items.Count}";

        List<PlaylistObject> ?loaded_playlists = PlaylistHandler.LoadPlaylists();
        if (loaded_playlists != null)
        {
            foreach (PlaylistObject playlist in loaded_playlists)
            {
                GeneratePlaylist(playlist);
            }
        }
    }

    private async void InputElement_OnKeyDown(object? sender, KeyEventArgs e)
    {
        MessageBox msg = new MessageBox();
        if (e.Key == Key.Delete && opened_files_list.SelectedItems.Count > 0 && await msg.ShowAsync("Deleting selected...", $"Are you sure you want to delete selected items?", MessageBoxButton.YesNoCancel, MessageBoxIcon.Warning) == MessageBoxResult.Yes)
        {
            for (int i = opened_files_list.SelectedItems.Count - 1; i >= 0; i--)
            {
                opened_files_list.Items.Remove(opened_files_list.SelectedItems[i]);
            }
        }
    }

    private async void Edit_selected_playlist_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        ListBoxItem? selected_item = current_playlists.SelectedItem as ListBoxItem;
        if (selected_item != null)
        {
            MessageBox msg = new MessageBox();
            string? selected_name = selected_item.Content.ToString().Split(" --- ")[0];
            if (selected_name != null && await msg.ShowAsync($"Editing {selected_name}", $"Are you sure you wish to edit {selected_name}?", MessageBoxButton.YesNoCancel, MessageBoxIcon.Info) == MessageBoxResult.Yes )
            {
                PlaylistEditPage edit_page = new PlaylistEditPage(selected_name, opened_files_list.Items, this);
                App c = App.Current as App;
                await edit_page.ShowDialog(c.GetMainWindow());
            }
        }
        else
        {
            MessageBox.Show("Please select a playlist first!");
        }
    }

    private async void Remove_selected_playlist_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        ListBoxItem? selected_item = current_playlists.SelectedItem as ListBoxItem;
        if (selected_item != null)
        {
            string ?selected_name = selected_item.Content.ToString().Split(" --- ")[0];
            MessageBox msg = new MessageBox();
            if (selected_name != null && await msg.ShowAsync($"Deleting {selected_name}", $"Are you sure you wish to remove the following playlist: {selected_name}? This is permanent!", MessageBoxButton.OKCancel, MessageBoxIcon.Warning) == MessageBoxResult.Ok)
            {
                current_playlists.Items.Remove(current_playlists.SelectedItem);
                PlaylistHandler.DeletePlaylist(selected_name);
                StatisticsObject.TotalPlaylists = Math.Clamp(--StatisticsObject.TotalPlaylists, 0, int.MaxValue);
            }
        }
        else
        {
            MessageBox.Show("Warning", "Please select a playlist first!", MessageBoxButton.OK, MessageBoxIcon.Warning);
        }
    }

    private async void Load_selected_playlist_btn_OnClick(object? sender, RoutedEventArgs e)
    {
            ListBoxItem ?selected_item = current_playlists.SelectedItem as ListBoxItem;
            if (selected_item != null)
            {
                string ?selected_name = selected_item.Content.ToString();
                if (selected_name != null)
                {
                    MessageBox msg = new MessageBox();
                    string[] selected = selected_name.Split(" --- ");
                    selected_name = selected[0];
                    if (await msg.ShowAsync($"Loading {selected_name}", $"Are you sure you wish to load the following playlist: {selected_name}?", MessageBoxButton.OKCancel, MessageBoxIcon.Warning) != MessageBoxResult.Ok)
                    {
                        return;
                    }

                    PlaylistObject? playlist = PlaylistHandler.LoadPlaylist(selected_name);
                    if (playlist != null)
                    {
                        opened_files_list.Items.Clear();
                        List<string> extracted_playlist_item_paths = playlist.playlist_items;
                        int count = 0;
                        int invalid_paths_found = 0;
                        string[] invalid_paths = new string[extracted_playlist_item_paths.Count];
                        foreach (string file_path in extracted_playlist_item_paths)
                        {
                            if (System.IO.Path.Exists(file_path))
                            {
                                string fileName = System.IO.Path.GetFileName(file_path);
                                ListBoxItem item = new ListBoxItem();
                                item.Name = $"Item{count}";
                                item.Content = fileName;
                                item.Tag = file_path;
                                opened_files_list.Items.Add(item);
                            }
                            else
                            {
                                invalid_paths[invalid_paths_found] = file_path;
                                invalid_paths_found++;
                            }
                        }
                        if (invalid_paths_found > 0)
                        {
                            string main = string.Empty;
                            foreach (string file_path in invalid_paths)
                            {
                                main = $"{main}{file_path}\n";
                            }

                            if (await msg.ShowAsync($"{invalid_paths_found} invalid paths found.", $"ATTENTION! {invalid_paths_found} INVALID PATHS DETECTED:\n{main}\n\n\nWould you like to automatically remove them?", MessageBoxButton.YesNo, MessageBoxIcon.Error) == MessageBoxResult.Yes)
                             {
                                foreach (string invalid_path in invalid_paths)
                                {
                                    if (extracted_playlist_item_paths.Contains(invalid_path))
                                    {
                                        extracted_playlist_item_paths.Remove(invalid_path);
                                    }
                                }
                                PlaylistObject new_obj = new PlaylistObject(playlist.name, extracted_playlist_item_paths, playlist.item_playcount);
                                PlaylistHandler.DeletePlaylist(playlist.name);
                                PlaylistHandler.SavePlaylist(new_obj);
                             }
                        }
                       MessageBox.Show($"Loaded {playlist.name}", $"Successfully loaded {playlist.name}!", MessageBoxButton.OK, MessageBoxIcon.Info);

                    }
                    else
                    {
                       MessageBox.Show($"Failed to fetch {selected_name} from database!");
                    }
                }
                else
                {
                  MessageBox.Show("Error", "$Could not fetch name of selected item! Please try again!", MessageBoxButton.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
               MessageBox.Show("Error", "Please select a playlist first!", MessageBoxButton.OK, MessageBoxIcon.Error);
            }
    }

    private void Playlist_name_box_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(playlist_name_box.Text)) {
            create_playlist_btn.IsEnabled = false;
            return;
        }

        if (use_opened_folder_radio_btn.IsChecked == true && opened_files_list.Items.Count > 0)
        {
            create_playlist_btn.IsEnabled = true;
        }
        else if ((use_opened_folder_radio_btn.IsChecked == true && opened_files_list.Items.Count <= 0))
        {
            create_playlist_btn.IsEnabled = false;
        }
    }

    private void Folder_file_radio_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (folder_file_radio_btn.IsChecked == true)
        {
            select_file_panel.IsVisible = true;
            opened_files_list.Items.Clear();
        }
    }

    private void Use_opened_folder_radio_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        select_file_panel.IsVisible = false;
        opened_files_list.Items.Clear();
    }
    private string selected_mode = "file";
    private async void Select_files_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (selected_mode == "file")
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Select file/files";
            dialog.AllowMultiple = true;

            string[] f = await dialog.ShowAsync((App.Current as App).GetMainWindow());
            if (f.Length > 0)
            {
                GenerateFiles(f);
                create_playlist_btn.IsEnabled = true;
            }
        }
        else if (selected_mode == "folder")
        {
            OpenFolderDialog dialog = new OpenFolderDialog();
            dialog.Title = "Select a folder";
            string f = await dialog.ShowAsync((App.Current as App).GetMainWindow());
            if (!string.IsNullOrEmpty(f))
            {
                GenerateFiles(Directory.GetFiles(f));
                create_playlist_btn.IsEnabled = true;
            }
        }
    }
    private char[] illegal_name_chars = { '[', ']', '-', ' ' };

    private bool NameContainsIllegalChars(string name)
    {

        foreach (char c in name.ToCharArray())
            if (illegal_name_chars.Contains<char>(c)) return true;

        return false;
    }

    private void File_select_radio_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (file_select_radio_btn.IsChecked == true)
        {
            selected_mode = "file";
        }
    }

    private void Folder_select_radio_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (folder_file_radio_btn.IsChecked == true)
        {
            selected_mode = "folder";
        }
    }

    private void Create_playlist_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        bool name_already_exists = PlaylistHandler.NameAlreadyExists(playlist_name_box.Text);

        if (NameContainsIllegalChars(playlist_name_box.Text))
        {
            MessageBox.Show("Illegal characters found in name.", $"Name contains illegal characters!", MessageBoxButton.OK, MessageBoxIcon.Error);
            return;
        }

        if (!string.IsNullOrEmpty(playlist_name_box.Text) && !name_already_exists)
        {
            string name = playlist_name_box.Text;
            List<string> extracted_items = new List<string>();
            Dictionary<string, int> item_counts = new Dictionary<string, int>();

            int c = 0;
            try
            {
                foreach (ListBoxItem item in opened_files_list.Items)
                {
                    extracted_items.Add(item.Tag.ToString());
                    item_counts.Add(item.Tag.ToString(), 0);
                }
            }
            catch (Exception ex) { } 

            PlaylistObject new_object = new PlaylistObject(name, extracted_items, item_counts);
            PlaylistHandler.SavePlaylist(new_object);
            StatisticsObject.TotalPlaylists++;
            GeneratePlaylist(new_object);
        }
        else if (name_already_exists)
        {
          MessageBox.Show($"Playlist {playlist_name_box.Text} already exists.", $"{playlist_name_box.Text} already exists! Please chose a different name.", MessageBoxButton.OK, MessageBoxIcon.Warning);
        }
    }

    private async void Select_all_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        MessageBox msg = new MessageBox();
        if (await msg.ShowAsync($"Selecting {opened_files_list.Items.Count}...", $"Are you sure you wish to select all ({opened_files_list.Items.Count}) items?", MessageBoxButton.YesNoCancel, MessageBoxIcon.Warning) == MessageBoxResult.Yes)
        {
            opened_files_list.SelectAll();
        }
    }

    private async void Deselect_all_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        MessageBox msg = new MessageBox();
        if (await msg.ShowAsync($"Deselecting {opened_files_list.SelectedItems.Count}...", $"Are you sure you wish to deselect all ({opened_files_list.SelectedItems.Count}) items?", MessageBoxButton.YesNoCancel, MessageBoxIcon.Warning) == MessageBoxResult.Yes)
        {
            opened_files_list.SelectedItems.Clear();
        }
    }

    private void Opened_files_list_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        count_display.Text = $"Selected files: {opened_files_list.SelectedItems.Count}";
    }

    private void Current_playlists_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ListBoxItem? selected_playlist = current_playlists.SelectedItem as ListBoxItem;
        if (selected_playlist != null)
        {
            string displayName = (selected_playlist.Name.Length <= 8 ? selected_playlist.Name : selected_playlist.Name.Substring(0, 5) + "...");
            selected_playlist_display.Text = $"Current: {displayName}";
        }
        else selected_playlist_display.Text = "Current: none";
    }
}