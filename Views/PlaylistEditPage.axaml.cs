using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Media_Player.Objects;
using Media_Player.Pages;
using Media_Player.Scripts;

namespace Media_Player.Views;

public partial class PlaylistEditPage : Window
{       
    private List<string> unchecked_items = new List<string>();
    private List<string> new_additions_string = new List<string>();
    private PlaylistObject ?fetched_playlist = null;
    private PlaylistPage ?main_page = null;
    
    private bool HaveChangesBeenMade()
    {
        bool result = false;

        if (unchecked_items.Count > 0 || new_additions_string.Count > 0)
        {
            result = true;
        }

        return result;
    }
    
    #if DEBUG
    public PlaylistEditPage()
    {
        InitializeComponent();
    }
    
    #endif
public PlaylistEditPage(string playlist_name, ItemCollection opened_file_coll, PlaylistPage sender)
        {
            InitializeComponent();
            PlaylistObject ?playlist = PlaylistHandler.LoadPlaylist(playlist_name);
            main_page = sender;
            int index = 0;
            if (playlist != null )
            {
                fetched_playlist = playlist;
                foreach (string playlist_item in playlist.playlist_items)
                {
                    CheckBox item = new CheckBox();
                    item.Tag = playlist_item;
                    item.Content = System.IO.Path.GetFileName(playlist_item);
                    item.Name = $"Box{index}";
                    item.IsChecked = true;
                    item.Click += ItemOnClick;
                    item.Foreground = (MainWindow.sprite_path.ToLowerInvariant().Contains("light")
                        ? Brushes.Black
                        : Brushes.White);
                    playlist_contents.Items.Add(item);
                    index++;
                }
                playlist_item_count.Text = $"Playlist items: {index}";
                

                foreach (CheckBox item in playlist_contents.Items)
                {
                    CheckBox n_item = new CheckBox();
                    n_item.Tag = item.Tag;
                    n_item.Name = item.Name;
                    n_item.Content = item.Content;
                    n_item.IsChecked = true;
                    n_item.IsEnabled = false;
                    n_item.Foreground = (MainWindow.sprite_path.ToLowerInvariant().Contains("light")
                        ? Brushes.Black
                        : Brushes.White);
                    add_song_list.Items.Add(n_item);
                }

                foreach (ListBoxItem item in opened_file_coll)
                {
                    if (!playlist.playlist_items.Contains(item.Tag.ToString()) && !playlist_contents.Items.Contains(item.Tag))
                    {
                        CheckBox new_item = new CheckBox();
                        new_item.Tag = item.Tag;
                        new_item.Name = item.Name;
                        new_item.Content = item.Content;
                        new_item.Click += New_itemOnClick;
                        new_item.Foreground = (MainWindow.sprite_path.ToLowerInvariant().Contains("light")
                            ? Brushes.Black
                            : Brushes.White);
                        add_song_list.Items.Add(new_item);
                    }
                }
            }
            else
            {
                this.Close();
            }
        }

        private void New_itemOnClick(object? sender, RoutedEventArgs e)
        {
            CheckBox? check_box = sender as CheckBox;
            if (check_box != null)
            {
                string to_add_str = check_box.Tag.ToString();
                if (!new_additions_string.Contains(to_add_str) && check_box.IsChecked == true)
                {
                    new_additions_string.Add(check_box.Tag.ToString());
                }
                else if (new_additions_string.Contains(to_add_str) && check_box.IsChecked == false)
                {
                    new_additions_string.Remove(check_box.Tag.ToString());
                }
            }
        }

        private void ItemOnClick(object? sender, RoutedEventArgs e)
        {
            CheckBox ?check_box = sender as CheckBox;
            if (check_box == null) return;
            if (check_box.IsChecked == false)
            {
                unchecked_items.Add(check_box.Tag.ToString());
                Debug.WriteLine(check_box.Tag.ToString());
            }
            else if (check_box.IsChecked == true && unchecked_items.Contains(check_box.Tag.ToString()))
                unchecked_items.Remove(check_box.Tag.ToString());
        }

        private void Window_OnClosing(object? sender, WindowClosingEventArgs e)
        {
            App? app = App.Current as App;
            if (app == null || fetched_playlist == null) return;
            MainWindow? mw = app.GetMainWindow();
            if (mw == null) return;
            mw.playlist_contents.Items.Clear();
            int count = 0;
            foreach (string obj in fetched_playlist.playlist_items)
            {
                mw.playlist_contents.Items.Add(new ListBoxItem
                {
                    Tag = obj, Name = $"Item{count}", Content = System.IO.Path.GetFileName(obj),
                });
                count++;
            }
            mw.playlist_items_display.Text = $"Items: {count}";
        }

    private async void Confirm_btn_OnClick(object? sender, RoutedEventArgs e)
    {
            if (fetched_playlist != null)
            {
                bool did_edit = HaveChangesBeenMade();
                if(did_edit)
                {
                    string new_addition_str = string.Empty;
                    string removing_str = string.Empty;

                    foreach (string item in unchecked_items)
                    {
                        removing_str += $"{item}\n";
                    }

                    foreach (string item in new_additions_string)
                    {
                        new_addition_str += $"{item}\n";
                    }

                    string changes = $"""
                        ! CAUTION !
                        Detected the following changes:
                        Adding the following items:
                        {new_addition_str}
                        Removing the following items:
                        {removing_str}


                        Are you sure you wish to apply these edits? (This action CANNOT be reverted!)
                        """;

                    int amount_for_statistics = new_additions_string.Count - unchecked_items.Count;

                    MessageBox msg = new MessageBox();
                    if (await msg.ShowAsync("Confirming changes...", changes, MessageBoxButton.YesNo, MessageBoxIcon.Warning) == MessageBoxResult.Yes)
                    {
                        string name = fetched_playlist.name;
                        List<string> playlist_items = new List<string>();
                        playlist_items = fetched_playlist.playlist_items;
                        Dictionary<string, int> item_counts = fetched_playlist.item_playcount;
                        for (int i = playlist_items.Count - 1; i >= 0; i--)
                        {
                            string item = playlist_items[i];
                            if (unchecked_items.Contains(item))
                            {
                                playlist_items.Remove(item);
                                item_counts.Remove(item);
                            }
                        }
                        for (int i = 0; i < add_song_list.Items.Count; i++)
                        {
                            CheckBox item = add_song_list.Items[i] as CheckBox;
                            if (item.IsChecked == true && item.IsEnabled == true && !playlist_items.Contains(item.Tag.ToString()))
                            {
                                playlist_items.Add(item.Tag.ToString());
                                item_counts.Add(item.Tag.ToString(), 0);
                            }
                        }
                        PlaylistObject edited_playlist = new PlaylistObject(name, playlist_items, item_counts);

                        PlaylistHandler.DeletePlaylist(name);
                        PlaylistHandler.SavePlaylist(edited_playlist);
                        main_page.GeneratePlaylist(edited_playlist);
                        fetched_playlist = edited_playlist;
                        StatisticsObject.TotalTracksInPlaylists = Math.Clamp(StatisticsObject.TotalTracksInPlaylists + amount_for_statistics, 0, int.MaxValue); // so it doesnt turn negative
                        MessageBox.Show("Completed playlist editing", $"Completed edit of {name}!", MessageBoxButton.OK, MessageBoxIcon.Info);
                        this.Close();
                    }
                }
                else
                {
                    MessageBox msg = new MessageBox();
                    if (await msg.ShowAsync("No edits detected!", "No changes have been detected. Are you sure you wish to exit editing?", MessageBoxButton.OKCancel, MessageBoxIcon.Warning) == MessageBoxResult.Ok)
                    {
                        this.Close();
                    }
                }
            }
    }

    private async void Change_paths_btn_OnClick(object? sender, RoutedEventArgs e)
    {
            if (playlist_contents.SelectedItems.Count <= 0) MessageBox.Show("Not enough media elements selected.", "Please select atleast 1 media element!", MessageBoxButton.OK, MessageBoxIcon.Warning);
            if (fetched_playlist == null) return;

            string confirmation_str = "Are you sure you wish to change the paths of the following files:\n";
            foreach (CheckBox item in playlist_contents.SelectedItems)
            {
                confirmation_str += (item.Content + "\n");
            }

            MessageBox msg = new MessageBox();
            if (await msg.ShowAsync("Replacing paths", confirmation_str, MessageBoxButton.YesNoCancel, MessageBoxIcon.Warning) != MessageBoxResult.Yes) return;

            OpenFolderDialog ofd = new OpenFolderDialog();
            ofd.Title = "Select a new folder";
            string? folder_name = await ofd.ShowAsync((App.Current as App).GetMainWindow());
            if (string.IsNullOrEmpty(folder_name)) return;

            foreach (CheckBox c_item in playlist_contents.Items)
            {
                if (c_item.IsChecked == false) continue;
                string[] pathParts = c_item.Content.ToString().Replace(@"\", @"/").Split(@"/");
                string fileName = pathParts[pathParts.Length - 1];
                for (int i = fetched_playlist.playlist_items.Count - 1; i >= 0; i--)
                {
                    string p_file_name = fetched_playlist.playlist_items[i];
                    if (p_file_name.Contains(fileName) &&
                        fetched_playlist.item_playcount.ContainsKey(c_item.Content.ToString()))
                    {
                        fetched_playlist.playlist_items[i] = Path.Combine(folder_name, fileName);
                        int prev_count = fetched_playlist.item_playcount[p_file_name];
                        fetched_playlist.item_playcount.Remove(c_item.Content.ToString());
                        fetched_playlist.item_playcount[fetched_playlist.playlist_items[i]] = prev_count;
                    }
                }
            }
            
            PlaylistObject edited_playlist = new PlaylistObject(fetched_playlist.name, fetched_playlist.playlist_items, fetched_playlist.item_playcount);

            PlaylistHandler.DeletePlaylist(fetched_playlist.name);
            PlaylistHandler.SavePlaylist(edited_playlist);
            main_page.GeneratePlaylist(edited_playlist);
            MessageBox.Show("Completed playlist editing", $"Completed edit of {fetched_playlist.name}!", MessageBoxButton.OK, MessageBoxIcon.Info);
            this.Close();
    }
}