using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Media_Player.Scripts;
using Media_Player.Objects;
using System.IO;

namespace Media_Player.Views;

public partial class OptionsWindow : Window
{
    private AppSettings settings = MainWindow.fetched_settings;
    private MainWindow actual = null;
    public OptionsWindow(MainWindow window)
    {
        InitializeComponent();
        compact_mode_checkbox.IsEnabled = MainWindow.has_items;

        if (MainWindow.compact_mode_enabled)
        {
            compact_mode_checkbox.IsChecked = true;
            compact_aot_panel.IsVisible = true;
        }
        else
        {
            compact_aot_panel.IsVisible = false;
        }

        if (File.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, "auto_update.cfg")))
        {
            string val = File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "auto_update.cfg"));
            auto_update_check.IsChecked = val.ToLower().Contains("true");
        }
        else auto_update_check.IsChecked = false;

        resume_checkbox.IsChecked = settings.resume_on_enter;
        save_opened_files_checkbox.IsChecked = settings.save_files;
        drp_checkbox.IsChecked = settings.drp;
        dark_mode_check.IsChecked = settings.theme == "dark";
        announce_new_updater_ver.IsChecked = settings.announce_updater_ver;
        this.Closing += OnClosing;
        backup_lifespan_box.TextChanged += Backup_lifespan_boxOnTextChanged;
        actual = window;

        announce_new_updater_ver_panel.IsVisible = (auto_update_check.IsChecked == false ? true: false);
    }

    private void Backup_lifespan_boxOnTextChanged(object? sender, TextChangedEventArgs e)
    {
        int val;
        if (int.TryParse(backup_lifespan_box.Text, out val))
            settings.backup_lifespan = val;
        else backup_lifespan_box.Text = "7";
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        AppHandler.SaveFile(settings);
        MainWindow.createdOptions = false;
    }

    private void Save_opened_files_checkbox_OnClick(object? sender, RoutedEventArgs e)
    {
        settings.save_files = (bool)save_opened_files_checkbox.IsChecked;
    }

    private void Resume_checkbox_OnClick(object? sender, RoutedEventArgs e)
    {
        settings.resume_on_enter = (bool)resume_checkbox.IsChecked;
    }

    private void Compact_mode_checkbox_OnClick(object? sender, RoutedEventArgs e)
    {
            if (compact_mode_checkbox.IsChecked == true && MainWindow.has_items)
            {
                try
                {
                    MainWindow.compact_window = new CompactWindow(actual);
                    MainWindow.compact_window.Show();
                    MainWindow.compact_window.song_title.Text = actual.media_title_display.Text;
                    MainWindow.compact_window.media_pos_bar.Value = actual.media_position_slider.Value;
                    MainWindow.compact_window.current_display.Text = actual.current_pos_display.Text;
                    MainWindow.compact_window.total_display.Text = actual.total_pos_display.Text;
                    // MainWindow.compact_window.volume_bar.Value = actual.volume_slider.Value;
                    // MainWindow.compact_window.volume_display.Text = actual.volume_display.Text;
                }
                catch (Exception exception)
                {
                    Console.WriteLine(exception);
                    throw;
                }

                int current_index = MainWindow.current_file_index;
                if (current_index + 1 < actual.playlist_contents.Items.Count)
                {
                    ListBoxItem ?item = actual.playlist_contents.Items[current_index + 1] as ListBoxItem;
                    if (item != null)
                    {
                        MainWindow.compact_window.next_song_display.Text = $"Next song: {System.IO.Path.GetFileNameWithoutExtension(item.Tag.ToString())}";
                    }
                }
                else
                {
                    ListBoxItem ?item = actual.playlist_contents.Items[0] as ListBoxItem;
                    if (item != null)
                    {
                        MainWindow.compact_window.next_song_display.Text = $"Next song: {System.IO.Path.GetFileNameWithoutExtension(item.Tag.ToString())}";
                    }
                }

                MainWindow.compact_mode_enabled = true;
                this.Close();
            }
            else
            {
                if (MainWindow.compact_window != null)
                {
                    MainWindow.compact_window.Close();
                }
                MainWindow.compact_mode_enabled = false;
                compact_aot_panel.IsVisible = false;
            }
    }

    private void Drp_checkbox_OnClick(object? sender, RoutedEventArgs e)
    {            
        settings.drp = (bool)drp_checkbox.IsChecked;
        if (settings.drp == true) DiscordRichPresenceHandler.InitialiseClient();
        else DiscordRichPresenceHandler.Dispose();
    }

    private void Compact_always_on_top_check_OnClick(object? sender, RoutedEventArgs e)
    {
        if (MainWindow.compact_window != null)
        {
            MainWindow.compact_window.Topmost = (bool)compact_always_on_top_check.IsChecked;
        }
    }

    private void Dark_mode_check_OnClick(object? sender, RoutedEventArgs e)
    {
        string prev = settings.theme;
        if (dark_mode_check.IsChecked == true)
            settings.theme = "dark";
        else
            settings.theme = "light";

        if (settings.theme != prev)
        {
            App app = App.Current as App;
            app.SwitchTheme();
        }
    }

    private void Auto_create_backups_check_OnClick(object? sender, RoutedEventArgs e)
    {
        settings.make_backups = auto_create_backups_check.IsChecked == true;
    }

    private void Auto_remove_backups_OnClick(object? sender, RoutedEventArgs e)
    {
        settings.delete_old_backups = auto_remove_backups.IsChecked == true;
        lifespan_panel.IsVisible = (auto_remove_backups.IsChecked == true ? true : false);
    }

    private void Auto_update_check_OnClick(object? sender, RoutedEventArgs e)
    {
        string auto_update_file = System.IO.Path.Combine(AppContext.BaseDirectory, "auto_update.cfg");
        try
        {
            if (File.Exists(auto_update_file))
            {
                bool auto_update = (File.ReadAllText(auto_update_file) == "true" ? true : false);

                if (auto_update && auto_update_check.IsChecked == false)
                {
                    File.WriteAllText(auto_update_file, "false");
                    settings.announce_updater_ver = true;
                }
                else if (!auto_update && auto_update_check.IsChecked == true)
                {
                    File.WriteAllText(auto_update_file, "true");
                    settings.announce_updater_ver = false;
                }
                announce_new_updater_ver_panel.IsVisible = (auto_update ? false : true);
            }
            else
            {
                string to_write = (auto_update_check.IsChecked == true).ToString().ToLower();
                File.WriteAllText(auto_update_file, to_write);
            }
        }
        catch (Exception ex)
        {
           MessageBox.Show($"Could not change auto update file: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private void Announce_new_updater_ver_OnClick(object? sender, RoutedEventArgs e)
    {
        settings.announce_updater_ver = announce_new_updater_ver.IsChecked == true;
    }
}