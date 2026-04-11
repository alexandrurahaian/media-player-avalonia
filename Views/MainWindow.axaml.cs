using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Media_Player.Objects;
using Media_Player.Scripts;
using Media_Player.Views;
using Microsoft.Win32;
using System.Collections.Immutable;
using System.Data.Common;
using System.Diagnostics;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using Avalonia.Threading;
using Media_Player.Pages;
using ManagedBass;
namespace Media_Player.Views;

public enum PlayerState
{
    Paused,
    Playing,
    None     // initial state so the player doesnt increment if the video was paused and unpaused.
}

public partial class MainWindow : Window
{
    
    public static int media_volume = 15;
    public static int current_file_index = 0;
    public static PlayerState current_state = PlayerState.None;
    public static PlayerState prev_state = current_state;
    private PlaylistPage playlist_page;
    private PlaylistObject? opened_playlist = null;

    public static AppSettings? fetched_settings = null;

    public static bool is_looping = false;
    public static bool is_shuffled = false;
    public static bool handling_media = false;
    public static double current_media_seconds = 1;
    public static bool compact_mode_enabled = false;
    public static bool has_items = false;

    public static CompactWindow? compact_window = null;

    public Thread? update_seek_bar_thread = null;

    private List<ListBoxItem> previous_order = new List<ListBoxItem>();

    public static string format = @"mm\:ss";
    public static string sprite_path = "/Light/";
    private static string loaded_file_path = string.Empty;
    public static double media_frequency_playback = 49000;

    public readonly ImmutableList<string> VALID_FILE_EXTENSIONS =
        new List<string> { "mp3", "mp4", "m4a", "wav", "aac" }.ToImmutableList<string>();

    private static Stopwatch playtime_watch = new Stopwatch();
    public static Stopwatch session_watch = new Stopwatch();

    public MediaPlayer video_out_display;

    private static List<ListBoxItem> _allItems = new List<ListBoxItem>();
    
    // UI BUTTONS
    
    // SHUFFLE
    private static readonly Image ShuffleTriggeredDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/Dark/shuffle_triggered.png")))};
    private static readonly Image ShuffleTriggeredNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/Light/shuffle_triggered.png")))};
    private static readonly Image ShuffleUntriggeredDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/Dark/shuffle_untriggered.png")))};
    private static readonly Image ShuffleUntriggeredNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/Light/shuffle_untriggered.png")))};
    
    // PAUSE
    private static readonly Image PauseDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/pause.png",  UriKind.Absolute)))};
    private static readonly Image PauseNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/pause.png",  UriKind.Absolute)))};
    private static readonly Image PlayDark = new Image { Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/play.png",  UriKind.Absolute))) };
    private static readonly Image PlayNormal = new Image { Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/play.png",  UriKind.Absolute)))};
    
    // REPEAT
    private static readonly Image RepeatUntriggeredDark = new Image { Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/repeat_untriggered.png"))) };
    private static readonly Image RepeatUntriggeredNormal = new Image { Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/repeat_untriggered.png")))};
    private static readonly Image RepeatTriggeredDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/repeat_triggered.png")))};
    private static readonly Image RepeatTriggeredNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/repeat_triggered.png")))};
    
    // PREVIOUS
    private static readonly Image PreviousDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/previous.png")))};
    private static readonly Image PreviousNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/previous.png")))};
    
    // NEXT
    private static readonly Image NextDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/skip.png")))};
    private static readonly Image NextNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/skip.png")))};
    
    // REWIND
    private static readonly Image RewindDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/rewind.png")))};
    private static readonly Image RewindNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/rewind.png")))};
    
    // MUTE
    private static readonly Image MuteDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/mute.png")))};
    private static readonly Image MuteNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/mute.png")))};
    private static readonly Image UnmuteDark = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/unmute.png")))};
    private static readonly Image UnmuteNormal = new Image {Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/unmute.png")))};
    
    // AUDIO F IMAGE
    private static readonly Bitmap AudioFDark = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Dark/audio_file_image.png")));
    private static readonly Bitmap AudioFNormal = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets/Light/audio_file_image.png")));

    
    public MainWindow()
    {
        
        InitializeComponent();
        Bass.Free();
        Bass.Init(-1, 0, DeviceInitFlags.AudioTrack);
        for (int i = 0; i < Bass.DeviceCount; i++)
        {
            var info = Bass.GetDeviceInfo(i);
            Console.WriteLine($"{i}: {info.Name} | Enabled: {info.IsEnabled} | Default: {info.IsDefault}");
        }
        Bass.RecordInit();
        Bass.Start();
        video_out_display = new MediaPlayer();
        video_out_display.Frequency = 48000;
        video_out_display.Volume = volume_slider.Value / 100;
        if (!Directory.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, "Backups")))
            Directory.CreateDirectory(System.IO.Path.Combine(AppContext.BaseDirectory, "Backups"));

        // video_out_display.LoadedBehavior = MediaState.Manual;
        fetched_settings = AppHandler.InitSettings();
        if (fetched_settings.drp == true) DiscordRichPresenceHandler.InitialiseClient();
        else DiscordRichPresenceHandler.Dispose();
        if (fetched_settings.save_files)
        {
            List<string> previouslySaved = SettingsHandler.GetPreviouslySavedFiles();
            if (previouslySaved.Count > 0)
            {
                LoadFiles(previouslySaved.ToArray(), false);
            }
        }

        if (fetched_settings.resume_on_enter)
        {
            (string fetched_path, double fetched_position) fetched_media_data = SettingsHandler.GetMediaData();
            if (!string.IsNullOrEmpty(fetched_media_data.fetched_path) &&
                System.IO.Path.Exists(fetched_media_data.fetched_path))
            {
                TimeSpan video_span = video_out_display.Position;
                PlayMedia(fetched_media_data.fetched_path, true, true, false);
                video_out_display.Frequency = MainWindow.media_frequency_playback;
                video_out_display.Position = TimeSpan.FromSeconds(fetched_media_data.fetched_position);
                media_position_slider.Value = (video_span.TotalSeconds / fetched_media_data.fetched_position) * 100;
                Console.WriteLine(media_position_slider.Value);
                current_pos_display.Text = video_out_display.Position.ToString(format);
                current_state = PlayerState.None;
            }
        }

        if (fetched_settings.theme == "dark")
        {
            App app = App.Current as App;
            app?.SwitchTheme();
            SwitchPlayColor("/Dark/");
        }

        playlist_page = new PlaylistPage(playlist_contents.Items);
        page_display_frame.Content = playlist_page;
        page_display_frame.IsEnabled = false;
        page_display_frame.IsVisible = false;
        this.Closed += OnClosed;
        media_position_slider.AddHandler(InputElement.PointerPressedEvent, Media_position_slider_OnPointerPressed, RoutingStrategies.Tunnel);
        media_position_slider.AddHandler(InputElement.PointerReleasedEvent, Media_position_slider_OnPointerReleased, RoutingStrategies.Tunnel);
        playback_slider.AddHandler(InputElement.PointerReleasedEvent, Playback_slider_OnPointerReleased, RoutingStrategies.Tunnel);
        playback_speed_display.AddHandler(InputElement.PointerReleasedEvent, Playback_speed_display_OnPointerReleased, RoutingStrategies.Tunnel);
        video_out_display.MediaFailed += Video_out_displayOnMediaFailed;
        video_out_display.MediaEnded += Video_out_displayOnMediaEnded;
        video_out_display.MediaLoaded += Video_out_displayOnMediaLoaded;

        if (playlist_contents.Items.Count > 0)
        {
            has_items = true;
        }

        StatisticsObject.Load();
        session_watch.Start();
    }

    private void Video_out_displayOnMediaFailed(object? sender, EventArgs e)
    {
        MessageBox.Show("Media playback failed.", $"Could not play {playlist_contents.Items[current_file_index]}");   
    }

    private async void Control_OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (fetched_settings == null) return;
        // string auto_update_file = System.IO.Path.Combine(AppContext.BaseDirectory, "auto_update.cfg");
        //
        // UpdateManager.CURRENT_APP_VERSION = UpdateManager.GetCurrentAppVersion();
        // UpdateManager.CURRENT_UPDATER_VERSION = UpdateManager.GetCurrentUpdaterVersion();
        // Console.WriteLine(UpdateManager.GetCurrentAppVersion());
        // Console.WriteLine(UpdateManager.GetCurrentUpdaterVersion());
        // if (File.Exists(auto_update_file))
        // {
        //     bool auto_update = File.ReadAllText(auto_update_file) == "true";
        //     if (auto_update)
        //     {
        //         await UpdateManager.CheckForUpdates();
        //     }
        // }
        //
        // if (fetched_settings.announce_updater_ver == true)
        // {
        //     bool? isnt_latest = await UpdateManager.IsLatestUpdater();
        //     bool? can_update_app = await UpdateManager.IsLatestApp();
        //     Console.WriteLine($"Is latest: {isnt_latest}");
        //     Console.WriteLine($"Is latest app: {can_update_app}");
        //     if (isnt_latest == true || can_update_app == true)
        //     {
        //         // if (can_update_app == true && MessageBox.Show($"Your media player version is outdated, would you like to update it?", "Outdated version", MessageBoxButton.YesNoCancel, MessageBoxIcon.Information) != MessageBoxResult.Yes) can_update_app = false;
        //         // if (isnt_latest == true && MessageBox.Show("Your updater executable is outdated, would you like to update it?", "Outdated updater executable", MessageBoxButton.YesNoCancel, MessageBoxIcon.Information) != MessageBoxResult.Yes) isnt_latest = false;
        //
        //         // installs the updater update first before shutting down update for the main app update using the new updater.exe.
        //         if (isnt_latest == true && can_update_app == true)
        //         {
        //             await UpdateManager.CheckForUpdates();
        //             return;
        //         }
        //
        //         if (isnt_latest == true)
        //             await UpdateManager
        //                 .CheckForUpdates(
        //                     true); // first check for updater.exe updates then use the new installer to install the new main app update.
        //         if (can_update_app == true) UpdateManager.StartUpdater(); // will shutdown app once finished
        //     }
        // }

        if (fetched_settings.delete_old_backups == true)
        {
            await Externals.ClearOldBackups(fetched_settings.backup_lifespan);
        }
    }

    public void UpdateVideoPositionBar()
    {

        Dispatcher.UIThread.Invoke(new Action(() =>
        {
            media_position_slider.Value = media_position_slider.Minimum;
            current_pos_display.Text = "00:00";
        }));

        if (compact_window != null)
        {
            Dispatcher.UIThread.Invoke(new Action(() =>
            {
                compact_window.media_pos_bar.Value = compact_window.media_pos_bar.Minimum;
                compact_window.current_display.Text = "00:00";
            }));

        }

        while (current_state == PlayerState.Playing)
        {
            if (compact_mode_enabled && compact_window != null)
            {
                Slider compact_slider = compact_window.media_pos_bar;
                TextBlock compact_curr_dis = compact_window.current_display;
                TextBlock compact_total_dis = compact_window.total_display;

                Dispatcher.UIThread.Invoke(new Action(() =>
                {
                    TimeSpan video_span = video_out_display.Position;
                    compact_slider.Value = (video_span.TotalSeconds / current_media_seconds) * 100;
                    
                    compact_curr_dis.Text = video_out_display.Position.ToString(format);
                    compact_window.total_display.Text = video_out_display.Duration.ToString(format);
                    
                    if (compact_slider.Value >= compact_slider.Maximum)
                    {
                        compact_slider.Value = compact_slider.Minimum;
                    }
                }));
            }
            else
            {
                Dispatcher.UIThread.Invoke(new Action(() =>
                {
                    TimeSpan video_span = video_out_display.Position;
                    media_position_slider.Value = (video_span.TotalSeconds / current_media_seconds) * 100;
                    
                    current_pos_display.Text = video_out_display.Position.ToString(format);
                    
                    if (media_position_slider.Value >= media_position_slider.Maximum)
                    {
                        media_position_slider.Value = media_position_slider.Minimum;
                    }

                }));
            }

            Thread.Sleep(1000); // each second updates the bar
        }
    }

    private static readonly Random random = new Random();

    public void Shuffle() // shuffles playlist items using the fisher-yates shuffle
    {
        if (previous_order.Count == 0)
        {
            previous_order.AddRange(playlist_contents.Items.Cast<ListBoxItem>());
        }
        List<ListBoxItem> copy = new List<ListBoxItem>(previous_order);
        
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int randInt = random.Next(i + 1);
            ListBoxItem temp = copy[i];
            copy[i] = copy[randInt];
            copy[randInt] = temp;
        }
        
        playlist_contents.Items.Clear();
        
        foreach (ListBoxItem item in copy)
        {
            playlist_contents.Items.Add(item);
        }
    }

    private void LoadFiles(string[] file_names, bool display_invalid = true)
    {
        List<string> invalid_paths = new List<string>();
        int count = 0;
        playlist_contents.Items.Clear();
        foreach (string file_name in file_names)
        {
            if (System.IO.Path.Exists(file_name) &&
                VALID_FILE_EXTENSIONS.Contains(System.IO.Path.GetExtension(file_name).ToLower().Replace(".", "")))
            {
                string
                    actual_name =
                        System.IO.Path
                            .GetFileName(
                                file_name); // gets just the file name and extension to display while keeping the actual path
                ListBoxItem playlist_item = new ListBoxItem();
                playlist_item.Name = $"Item{count}";
                playlist_item.Content = actual_name;
                playlist_item.Tag = file_name;
                count++;
                playlist_contents.Items.Add(playlist_item);
                _allItems.Add(playlist_item);
            }
            else if (!System.IO.Path.Exists(file_name) &&
                     VALID_FILE_EXTENSIONS.Contains(System.IO.Path.GetExtension(file_name).ToLower().Replace(".", "")))
            {
                invalid_paths.Add(file_name);
            }
        }

        playlist_items_display.Text = $"Items: {count}";
        if (playlist_page != null)
        {
            playlist_page.opened_files_list.Items.Clear();
            foreach (ListBoxItem item in playlist_contents.Items)
            {
                ListBoxItem new_item = new ListBoxItem();
                new_item.Name = item.Name;
                new_item.Content = item.Content;
                new_item.Tag = item.Tag;
                playlist_page.opened_files_list.Items.Add(new_item);
            }
        }

        if (invalid_paths.Count > 0 && display_invalid)
        {
            string outP = string.Empty;
            foreach (string f in invalid_paths)
            {
                outP += $"{f}\n";
            }
//                 MessageBox.Show($"""
//                     ! WARNING !
//
//                     Found {invalid_paths.Count} invalid paths:
//                     {outP}
//                     """, $"{invalid_paths.Count} invalid paths found", MessageBoxButton.OK, MessageBoxIcon.Error);
        }

        if (playlist_contents.Items.Count > 0) has_items = true;
    }

    private int previously_bold_index = 0;

    private void BoldenCurrentlyPlaying()
    {
        foreach (ListBoxItem xpp in playlist_contents.Items) // resets all the fonts
        {
            xpp.FontWeight = FontWeight.Normal;
        }

        ListBoxItem? current = playlist_contents.Items[current_file_index] as ListBoxItem;

        if (previously_bold_index != current_file_index && previously_bold_index < playlist_contents.Items.Count)
        {
            ListBoxItem? previous = playlist_contents.Items[previously_bold_index] as ListBoxItem;
            if (previous != null) previous.FontWeight = FontWeight.Normal;
        }

        if (current != null) current.FontWeight = FontWeight.Bold;
        previously_bold_index = current_file_index;
    }

    //private void Unbolden()
    //{
    //    if (playlist_contents.Items.Count <= 0) return;
    //    ListBoxItem? previous = playlist_contents.Items[previously_bold_index] as ListBoxItem;
    //    if (previous != null) previous.FontWeight = FontWeights.Normal;
    //}
    public async Task PlayMedia(string media_file_name, bool overwrite = false, bool increment = true,
        bool auto_play = true)
    {
        Console.WriteLine(video_out_display.Frequency);
        video_out_display.Frequency = media_frequency_playback;
        Console.WriteLine(video_out_display.Frequency);
        handling_media = true;
        StatisticsObject.TracksPlayed++;
        media_file_name = Path.GetFullPath(media_file_name);
        string extension = System.IO.Path.GetExtension(media_file_name);
        Console.WriteLine("State: " + video_out_display.State);
        Console.WriteLine("Error: " + Bass.LastError);
        Console.WriteLine("Vol: " + video_out_display.Volume);
        if (extension != ".mp4")
        {
            audio_file_image_display.IsVisible = true;
            audio_file_extension_display.IsVisible = true;
            audio_file_extension_display.Text = extension;
        }
        else
        {
            audio_file_image_display.IsVisible = false;
            audio_file_extension_display.IsVisible = false;
        }

        if (auto_play)
        {
            current_state = PlayerState.Playing;
        }
        else
        {
            current_state = PlayerState.Paused;
        }

        string name = System.IO.Path.GetFileName(media_file_name)
            .Replace(System.IO.Path.GetExtension(media_file_name), "");
        if (overwrite || string.IsNullOrEmpty(loaded_file_path))
        {
            video_out_display.Position = TimeSpan.Zero;
            await video_out_display.LoadAsync(media_file_name);
            Console.WriteLine("State: " + video_out_display.State);
            Console.WriteLine("Error: " + Bass.LastError);
            Console.WriteLine(video_out_display.Duration);
            Console.WriteLine(video_out_display.Device);
            Console.WriteLine(video_out_display.Position);
            loaded_file_path = media_file_name;
            media_title_display.Text = name;
        }

        video_out_display.Volume = volume_slider.Value / 100;

        if (auto_play)
        {
            video_out_display.Play();
            Console.WriteLine("State: " + video_out_display.State);
            Console.WriteLine("Error: " + Bass.LastError);
        }
        Console.WriteLine("State: " + video_out_display.State);
        Console.WriteLine("Error: " + Bass.LastError);
        if (opened_playlist != null)
        {
            playlist_display.Text = $"Playlist: {opened_playlist.name}";
            song_plays_display.IsVisible = true;
            song_plays_display.IsEnabled = true;
            song_plays_display.Text = $"Media plays: {UtilityHandler.GetSongPlays(media_file_name, opened_playlist)}";
        }

        if (increment && opened_playlist != null && auto_play)
        {
            UtilityHandler.IncrementSong(media_file_name, opened_playlist);
            int plays = UtilityHandler.GetSongPlays(media_file_name, opened_playlist);
            song_plays_display.Text = $"Media plays: {plays}";

            // higher than the currently most listened track --> will change that track without needing to call UtilityHandler.GetMostListenedSong()
            if (plays > StatisticsObject.MostListenedTrackPlays)
            {
                StatisticsObject.MostListenedTrackPlays = plays;
                StatisticsObject.MostListenedTrack = media_file_name;
            }
        }
        else if (opened_playlist == null)
        {
            song_plays_display.IsVisible = false;
            playlist_display.Text = "No playlist selected";
        }

        if (update_seek_bar_thread == null || !update_seek_bar_thread.IsAlive && auto_play)
        {
            update_seek_bar_thread = new Thread(UpdateVideoPositionBar);
            update_seek_bar_thread.IsBackground = true;
            update_seek_bar_thread.Start();
        }
        else if (update_seek_bar_thread.ThreadState == System.Threading.ThreadState.Unstarted && auto_play)
        {
            update_seek_bar_thread.Start();
        }

        Dispatcher.UIThread.Invoke(new Action(() =>
        {
            pause_btn.Content = IsDarkMode() ? PauseDark : PauseNormal;
        }));
        playtime_watch.Start(); // starts the stopwatch to count the time playing songs
        handling_media = false;
        BoldenCurrentlyPlaying();
        if (fetched_settings.drp)
        {
            DiscordRichPresenceHandler.UpdatePresence(song_plays_display.Text, media_title_display.Text,
                video_out_display.Duration,
                (loaded_file_path.Contains("mp4")
                    ? DiscordRPC.ActivityType.Watching
                    : DiscordRPC.ActivityType.Listening),
                new DiscordRPC.Assets { LargeImageKey = "idle_img", LargeImageText = media_title_display.Text });
        }
    }

    public TimeSpan CalculateNewTimespan()
    {
        double slider_pos = Math.Clamp(media_position_slider.Value, media_position_slider.Minimum,
            media_position_slider.Maximum);
        double media_duration = video_out_display.Duration.TotalSeconds;

        double target_seconds = (slider_pos / media_position_slider.Maximum) * media_duration;

        return TimeSpan.FromSeconds(target_seconds);
    }

    public void Seek()
    {
        TimeSpan new_timespan = new TimeSpan();
        if (current_state == PlayerState.Playing)
        {
            video_out_display.Pause();
            current_state = PlayerState.Paused;
            prev_state = PlayerState.Playing;
        }
        if (!compact_mode_enabled) new_timespan = CalculateNewTimespan();
        else if (compact_mode_enabled && compact_window != null) new_timespan = compact_window.CalculateNewTimespan();
        video_out_display.Position = new_timespan;
        current_pos_display.Text = new_timespan.ToString(format);
        current_state = prev_state;
        if (current_state == PlayerState.Playing)
        {
            update_seek_bar_thread = new Thread(UpdateVideoPositionBar);
            update_seek_bar_thread.IsBackground = true;
            update_seek_bar_thread.Start();
            video_out_display.Play();
        }
    }
    private void Media_position_slider_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        prev_state = current_state;
        current_state = PlayerState.Paused; // stops the update thread
    }

    private void Media_position_slider_OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        Seek();
        current_state = prev_state;
    }

    private void Video_out_displayOnMediaLoaded(int obj)
    {
        video_out_display.Frequency = media_frequency_playback;
        double total_minutes = video_out_display.Duration.TotalMinutes;
        if (total_minutes >= 60)
        {
            format = @"hh\:mm\:ss";
        }
        else
        {
            format = @"mm\:ss";
        }

        if (compact_mode_enabled && compact_window != null)
        {
            compact_window.total_display.Text = video_out_display.Duration.ToString(format);
            compact_window.current_display.Text = string.Format(format, 0);
            current_media_seconds = video_out_display.Duration.TotalSeconds;
            if (playlist_contents.Items.Count > 0)
            {
                compact_window.song_title.Text =
                    System.IO.Path.GetFileNameWithoutExtension(
                        ((ListBoxItem)playlist_contents.Items[current_file_index]).Tag.ToString());
                compact_window.current_playlist.Text = playlist_display.Text;
                if (current_file_index + 1 < playlist_contents.Items.Count)
                {
                    compact_window.next_song_display.Text =
                        System.IO.Path.GetFileNameWithoutExtension(
                            ((ListBoxItem)playlist_contents.Items[current_file_index + 1]).Tag.ToString());
                }
                else
                {
                    compact_window.next_song_display.Text =
                        System.IO.Path.GetFileNameWithoutExtension(((ListBoxItem)playlist_contents.Items[0]).Tag
                            .ToString());
                }
            }
        }
        else
        {
            total_pos_display.Text = video_out_display.Duration.ToString(format);
            current_pos_display.Text = string.Format(format, 0);
            current_media_seconds = video_out_display.Duration.TotalSeconds;
        }

        // Task.Delay(500).Wait();
    }

    private async void ActionMedia(bool increment = true)
    {
        if (playlist_contents.Items.Count > 0)
        {
            handling_media = true;
            current_state = PlayerState.Paused;

            ListBoxItem? selected = playlist_contents.Items[current_file_index] as ListBoxItem;
            if (selected != null)
            {
                await PlayMedia(selected.Tag.ToString(), overwrite: true, increment: increment);
                video_out_display.Frequency = MainWindow.media_frequency_playback;
                if (compact_mode_enabled && compact_window != null)
                {
                    compact_window.current_display.Text = string.Format(format, 0);
                    compact_window.song_title.Text = selected.Tag.ToString();
                    compact_window.current_playlist.Text = playlist_display.Text;
                    if (current_file_index + 1 < playlist_contents.Items.Count)
                    {
                        compact_window.next_song_display.Text =
                            System.IO.Path.GetFileName(((ListBoxItem)playlist_contents.Items[current_file_index + 1])
                                .Tag.ToString());
                    }
                    else
                    {
                        compact_window.next_song_display.Text =
                            System.IO.Path.GetFileName(((ListBoxItem)playlist_contents.Items[0]).Tag.ToString());
                    }
                }
            }
        }
    }

    private void Video_out_displayOnMediaEnded(object? sender, EventArgs e)
    {
        if (handling_media) return;

        current_state = PlayerState.Paused;

        if (!is_looping)
        {
            current_file_index++;
        }

        if (current_file_index >= playlist_contents.Items.Count)
        {
            current_file_index = 0;
        }

        update_seek_bar_thread = null;
        playtime_watch.Stop();
        ActionMedia();
    }

    public void SwitchPlayColor(string dir)
    {
        bool isDark = IsDarkMode(dir);

        // Standard buttons
        previous_song_btn.Content = !isDark ? PreviousNormal : PreviousDark;
        rewind_current_song_btn.Content = !isDark ? RewindNormal : RewindDark;
        skip_song_btn.Content = !isDark ? NextNormal : NextDark;

        // Shuffle logic
        shuffle_btn.Content = is_shuffled 
            ? (!isDark ? ShuffleTriggeredNormal : ShuffleTriggeredDark) 
            : (!isDark ? ShuffleUntriggeredNormal : ShuffleUntriggeredDark);

        // Play/Pause logic
        pause_btn.Content = (current_state == PlayerState.Playing)
            ? (!isDark ? PauseNormal : PauseDark)
            : (!isDark ? PlayNormal : PlayDark);

        // Repeat logic
        repeat_btn.Content = is_looping 
            ? (!isDark ? RepeatTriggeredNormal : RepeatTriggeredDark) 
            : (!isDark ? RepeatUntriggeredNormal : RepeatUntriggeredDark);

        // Mute logic
        mute_unmute_btn.Content = volume_slider.Value >= 1
            ? (!isDark ? MuteNormal : MuteDark)
            : (!isDark ? UnmuteNormal : UnmuteDark);

        // Image Display
        audio_file_image_display.Source = !isDark ? AudioFNormal : AudioFDark;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
// statistics stuff
        playtime_watch.Stop();
        session_watch.Stop();
        StatisticsObject.TimeListened += playtime_watch.Elapsed.TotalSeconds;
        StatisticsObject.CurrentSessionTime = session_watch.Elapsed.TotalSeconds;
        if (StatisticsObject.CurrentSessionTime > StatisticsObject.HighestSessionTime)
            StatisticsObject.HighestSessionTime = StatisticsObject.CurrentSessionTime;
        StatisticsObject.AverageSessionTime +=
            (StatisticsObject.CurrentSessionTime - StatisticsObject.AverageSessionTime) /
            (double)++StatisticsObject.Sessions;


        StatisticsObject.Save();
        // settings saving

        if (fetched_settings.save_files && playlist_contents.Items.Count > 0)
        {
            List<string> to_saveList = new List<string>();
            foreach (ListBoxItem item in playlist_contents.Items)
            {
                to_saveList.Add(item.Tag.ToString());
            }

            SettingsHandler.SaveLoadedFiles(to_saveList);
        }

        if (fetched_settings.resume_on_enter && !string.IsNullOrEmpty(loaded_file_path))
        {
            string current_source = loaded_file_path;
            double position = video_out_display.Position.TotalSeconds;

            if (!string.IsNullOrEmpty(current_source))
            {
                SettingsHandler.SaveMediaData(current_source, position);
            }
        }

        if (compact_mode_enabled && compact_window != null)
        {
            compact_window.Close();
        }

        DiscordRichPresenceHandler.Dispose();
        current_state = PlayerState.None;
    }

    public void Rewind()
    {
        current_state = PlayerState.Paused;
        ActionMedia(true);
    }

    public void Previous()
    {
        if (playlist_contents.Items.Count > 1)
        {
            current_file_index--;
            if (current_file_index < 0)
            {
                current_file_index = 0;
            }

            ActionMedia();
        }
    }

    public void Skip()
    {
        if (playlist_contents.Items.Count > 0)
        {
            current_state = PlayerState.Paused;
            current_file_index++;
            if (current_file_index >= playlist_contents.Items.Count)
            {
                current_file_index = 0;
            }

            ActionMedia();
        }
    }

    private async void Open_file_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.AllowMultiple = true;
        dialog.Directory = AppContext.BaseDirectory;
        dialog.Title = "Select files to load";
        previous_order.Clear();
        string[] fileName = await dialog.ShowAsync(this);
        if (fileName.Length <= 0) return;
        LoadFiles(fileName);
        foreach (ListBoxItem item in playlist_contents.Items)
        {
            previous_order.Add(item);
        }
    }

    private async void Open_folder_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        OpenFolderDialog dialog = new OpenFolderDialog();
        string? folder_name = await dialog.ShowAsync(this);
        if (string.IsNullOrEmpty(folder_name)) return;
        string[] file_names = Directory.GetFiles(folder_name);
        if (file_names.Length <= 0) return;
        LoadFiles(file_names);
        previous_order.Clear();
        foreach (ListBoxItem item in playlist_contents.Items)
        {
            previous_order.Add(item);
        }
    }

    private void Clear_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        playlist_contents.Items.Clear();
        has_items = false;
        playlist_items_display.Text = "Items: 0";
    }

    private void Export_playlist_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (PlaylistHandler.GetPlaylists().Count == 0)
        {
            MessageBox.Show("No playlists to export!", "Error: no playlists found!", MessageBoxButton.OK, MessageBoxIcon.Error);
            return;
        }

        ExportWindow ew = new ExportWindow();
        ew.ShowDialog(this);
    }

    private async void Export_statistics_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        OpenFolderDialog ofd = new OpenFolderDialog();
        ofd.Title = "Select place to export statistics file";
        string? res = await ofd.ShowAsync(this);
        if (!string.IsNullOrEmpty(res))
            await Externals.ExportStatistics(res);
    }

    private async void Import_playlist_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog
        {
            Title = "Select files to import",
            AllowMultiple = true,
            Filters =
            {
                new FileDialogFilter
                {
                    Name = "Media Player Playlist File (.mp)",
                    Extensions = { Externals.PLAYLIST_EXPORT_FILE_EXTENSION.TrimStart('.') }
                }
            }
        };

        // var window = TopLevel.GetTopLevel((Control)sender!) as Window;
        // if (window == null)
        //     return;

        var files = await ofd.ShowAsync(this);
        if (files == null || files.Length == 0)
            return;

        if (fetched_settings.make_backups)
        {
            bool backupResult = await Externals.Backup();
            if (!backupResult)
            {
                return;
            }
        }

        await Externals.Import(files);
    }

    private async void Import_statistics_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog
        {
            Title = "Select files to import",
            AllowMultiple = false,
            Filters =
            {
                new FileDialogFilter
                {
                    Name = "Media Player Statistics File (.mps)",
                    Extensions =
                    {
                        Externals.STATISTICS_EXPORT_FILE_EXTENSION.TrimStart('.')
                    }
                }
            }
        };

        // var window = TopLevel.GetTopLevel((Control)sender!) as Window;
        // if (window == null)
        //     return;

        var files = await ofd.ShowAsync(this);
        if (files == null || files.Length == 0)
            return;

        if (fetched_settings.make_backups)
        {
            bool backupResult = await Externals.Backup();
            if (!backupResult)
            {
                return;
            }
        }

        await Externals.ImportStatistics(files[0]);
    }

    private async void Make_backup_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (!Directory.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, "Backups"))) return;

        bool result = await Externals.Backup();
       if (result) MessageBox.Show("Successfully created backup!", $"Created backup in {System.IO.Path.Combine(AppContext.BaseDirectory, "Backups")}", MessageBoxButton.OK, MessageBoxIcon.Warning);
       else MessageBox.Show($"Failed created backup!", "Could not create backup!", MessageBoxButton.OK, MessageBoxIcon.Error);
    }

    private async void Import_backup_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (!Directory.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, "Backups"))) return;
        MessageBox msg = new MessageBox();
        if (await msg.ShowAsync("! WARNING !", "! WARNING ! IF YOU IMPORT A BACKUP FILE, YOUR CURRENT DATABASE CONTENTS (STATISTICS AND PLAYLISTS) WILL BE WIPED AND THE DATA REPLACED WITH THE ONE IN THE BACKUP FILE! THIS CANNOT BE REVERTED! ARE YOU SURE YOU WISH TO CONTINUE?", MessageBoxButton.YesNoCancel, MessageBoxIcon.Warning) != MessageBoxResult.Yes) return;

        OpenFileDialog ofd = new OpenFileDialog();
        ofd.Directory = System.IO.Path.Combine(AppContext.BaseDirectory, "Backups");
        ofd.AllowMultiple = false;
        ofd.Filters.Add(new FileDialogFilter {Extensions = ["mbk"], Name = "Media Player Backup (.mbk)"});

        string[]? file = await ofd.ShowAsync(this);
        if (file != null && file.Length == 1)
        {
            bool result = await Externals.ImportBackup(file[0]);
            
            if (!result) MessageBox.Show("Backup import failed!", $"Failed to import backup, cancelled.", MessageBoxButton.OK, MessageBoxIcon.Error);
            else MessageBox.Show("Success", "Backup successfully imported!", MessageBoxButton.OK, MessageBoxIcon.Info);
        }
    }
    private void Change_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (!createdOptions)
        {
            createdOptions = true;
            OptionsWindow newOptions = new OptionsWindow(this);
            newOptions.Show();
        }
    }

    private async void Clear_saved_options_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        MessageBox msg = new MessageBox();
        if (await msg.ShowAsync("Clear options data", "Are you sure you wish to clear all options data? (saved files, resume on play)\nThis action cannot be reversed!", MessageBoxButton.YesNo, MessageBoxIcon.Help) == MessageBoxResult.Yes)
        //{
            SettingsHandler.Clear();
            fetched_settings.save_files = false;
            fetched_settings.resume_on_enter = false;
            if (fetched_settings.theme != "light")
            {
                App app = App.Current as App;
                app.SwitchTheme();
            }
            fetched_settings.theme = "light";
        //}
    }

    private void Open_playlist_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        media_controls.IsVisible = false;
        media_controls.IsEnabled = false;
        page_display_frame.IsVisible = true;
        page_display_frame.IsEnabled = true;
    }

    private void Return_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        media_controls.IsVisible = true;
        media_controls.IsEnabled = true;
        page_display_frame.IsVisible = false;
        page_display_frame.IsEnabled = false;

        if (playlist_page != null)
        {
            Dispatcher.UIThread.Invoke(new Action(() => { playlist_page.opened_files_list.Items.Clear(); }));
        }
    }

    private async void Play_from_playlist_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        List<PlaylistObject> fetched_playlists = PlaylistHandler.LoadPlaylists();
        if (fetched_playlists.Count <= 0)
        {
            MessageBox.Show("No playlists found", "Please create a playlist first!", MessageBoxButton.OK, MessageBoxIcon.Error);
            return;
        }

        SelectPlaylistWindow new_window = new SelectPlaylistWindow(fetched_playlists);
        await new_window.ShowDialog(this);
        Console.WriteLine("Returned");
        PlaylistObject? selected = PlaylistHandler.selected_playlist;
        if (selected != null)
        {
            Console.WriteLine("Not null");
            previous_order.Clear();
            is_shuffled = false;
            shuffle_btn.Content = IsDarkMode() ? ShuffleUntriggeredDark : ShuffleUntriggeredNormal;

            LoadFiles(selected.playlist_items.ToArray());
            opened_playlist = selected;
            Console.WriteLine(playlist_contents.Items.Count);
        }
    }

    private void View_stats_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        StatsWindow sw = new StatsWindow();
        sw.ShowDialog(this);
    }

    private async void Clear_stats_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        MessageBox msg = new();
        if (await msg.ShowAsync("Clearing statistics...", "Are you sure you wish to clear all your stats? This cannot be undone!", MessageBoxButton.YesNoCancel, MessageBoxIcon.Warning) != MessageBoxResult.Yes) return;

        StatisticsObject.Clear();
    }

    // TODO: Make the file version show.
    private void Info_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        MessageBox.Show($"Media Player Information", $"©️ Răhăian Alexandru 2024-{DateTime.UtcNow.Year}");
    }
    
    private void Opened_searchbox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        string query = opened_searchbox.Text.ToLower();
        playlist_contents.ItemsSource = null;
        playlist_contents.Items.Clear();
        if (string.IsNullOrWhiteSpace(query))
        {
            playlist_contents.ItemsSource = _allItems;
        }
        else
        {
            var filtered = _allItems
                .Where(item => item.Content.ToString().Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();

            playlist_contents.ItemsSource = filtered;
        }
        // old implementation

        //if (string.IsNullOrEmpty(opened_searchbox.Text))
        //{
        //    Unbolden();
        //    previously_bold_index = 0;
        //    RestoreItemsBeforeSearch();
        //    return;
        //}

        //List<ListViewItem> results = new List<ListViewItem>();

        //foreach (ListViewItem item in playlist_contents.Items)
        //{
        //    if (item.Tag.ToString().ToLower().Contains(opened_searchbox.Text.ToLower()))
        //    {
        //        results.Add(item);
        //    }
        //}

        //if (results.Count > 0)
        //{
        //    playlist_contents.Items.Clear();
        //    foreach (ListViewItem result in  results)
        //    {
        //        playlist_contents.Items.Add(result);
        //    }
        //}
        //else if (results.Count <= 0)
        //{
        //    RestoreItemsBeforeSearch();
        //}
    }

    private void Playlist_contents_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ListBoxItem? selected_item = playlist_contents.SelectedItem as ListBoxItem;
        if (selected_item != null)
        {
            current_file_index = playlist_contents.SelectedIndex;
            current_state = PlayerState.Paused;
            PlayMedia(selected_item.Tag.ToString(), true, true);
            video_out_display.Frequency = MainWindow.media_frequency_playback;
            pause_btn.Content = IsDarkMode() ? PauseDark : PauseNormal;
        }
    }

    private void Playback_slider_OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        double playback_speed = playback_slider.Value;

        const double baseFrequency = 48000;
        
        if (playback_speed_display != null)
        {   
            video_out_display.Pause();
            video_out_display.Frequency = baseFrequency * playback_speed;
            media_frequency_playback = video_out_display.Frequency;
            video_out_display.Play();
        }
    }

    private void Playback_slider_OnValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        double playback_speed = playback_slider.Value;
        if (playback_speed_display != null)
            playback_speed_display.Text = $"{playback_speed.ToString("n2")}x";
    }

    private void Playback_speed_display_OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        playback_slider.Value = 1;
        Playback_slider_OnPointerReleased(null, null);
    }

    private void Playback_speed_display_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        var window = TopLevel.GetTopLevel(this) as Window;
        window.Cursor = new Cursor(StandardCursorType.Hand);
    }

    private void Playback_speed_display_OnPointerExited(object? sender, PointerEventArgs e)
    {
        var window = TopLevel.GetTopLevel(this) as Window;
        window.Cursor = new Cursor(StandardCursorType.Arrow);
    }
    public void UpdateVolume()
    {
        if (volume_slider == null) return;
        volume_display.Text = $"Volume: {(Convert.ToInt32(volume_slider.Value)).ToString()}";
        video_out_display.Volume = volume_slider.Value / 100;
    }
    private void Volume_slider_OnValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
       UpdateVolume();
    }

    private void Mute_unmute_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (volume_slider.Value > 0)
        {
            media_volume = (int)volume_slider.Value;
            volume_slider.Value = 0;
            UpdateVolume();
            mute_unmute_btn.Content = IsDarkMode() ? MuteDark : MuteNormal;
        }
        else if (volume_slider.Value < 1)
        {
            volume_slider.Value = media_volume;
            UpdateVolume();
            mute_unmute_btn.Content = IsDarkMode() ? UnmuteDark : UnmuteNormal;
        }
    }

    private void Previous_song_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Previous();
    }

    private void Rewind_current_song_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Rewind();
    }
    public void ToggleRepeat()
    {
        if (!is_looping)
        {
            repeat_btn.Content = IsDarkMode() ? RepeatTriggeredDark : RepeatTriggeredNormal;
            is_looping = true;
        }
        else
        {
            repeat_btn.Content = IsDarkMode() ? RepeatUntriggeredDark : RepeatUntriggeredNormal;
            is_looping = false;
        }
    }
    private void Repeat_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        ToggleRepeat();
    }

    private async void Pause_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (current_state == PlayerState.Paused || current_state == PlayerState.None)
        {
            if (current_file_index < playlist_contents.Items.Count)
            {
                current_state = PlayerState.Playing;
                pause_btn.Content = IsDarkMode() ? PauseDark : PauseNormal;
                ListBoxItem? media_item = playlist_contents.Items[current_file_index] as ListBoxItem;

                if (media_item != null)
                {
                    bool to_increment = (current_state == PlayerState.None) ? true : false;
                    await PlayMedia(media_item.Tag.ToString(), increment: to_increment);
                    video_out_display.Frequency = MainWindow.media_frequency_playback;
                }
                else
                {
                  MessageBox.Show("Couldn't fetch object at index", $"Something went wrong while attempting to fetch object at {current_file_index}", MessageBoxButton.OK, MessageBoxIcon.Error);
                }
            }

        }
        else if (current_state == PlayerState.Playing)
        {
            current_state = PlayerState.Paused;
            pause_btn.Content = IsDarkMode() ? PlayDark : PlayNormal;
            video_out_display.Pause();
            playtime_watch.Stop();
        }
    }

    private static bool IsDarkMode(string dir = "")
    {
        return !string.IsNullOrEmpty(dir) ? dir.ToLower().Contains("dark") : sprite_path.ToLower().Contains("dark");
    }
    
public void ShuffleMain()
{
    if (playlist_contents.Items.Count == 0)
    {
        MessageBox.Show("No items to shuffle", "Please add items before attempting to shuffle!", MessageBoxButton.OK, MessageBoxIcon.Error);
        return;
    }

    if (!is_shuffled)
    {
        is_shuffled = true;
        string currentPath = is_looping ? loaded_file_path : null;

        Shuffle();

        if (is_looping && !string.IsNullOrEmpty(currentPath))
        {
            for (int i = 0; i < playlist_contents.Items.Count; i++)
            {
                var item = (ListBoxItem)playlist_contents.Items[i];
                if (currentPath.Contains(item.Content.ToString()))
                {
                    current_file_index = i;
                    break;
                }
            }
        }
        
        shuffle_btn.Content = IsDarkMode() ? ShuffleTriggeredDark : ShuffleTriggeredNormal;
    }
    else if (is_shuffled && previous_order.Count > 0)
    {
        is_shuffled = false;
        string currentTitle = media_title_display.Text;
        
        for (int i = 0; i < previous_order.Count; i++)
        {
            if (previous_order[i].Content.ToString().Contains(currentTitle))
            {
                current_file_index = i;
                break;
            }
        }

        shuffle_btn.Content = IsDarkMode() ? ShuffleUntriggeredDark : ShuffleUntriggeredNormal;
        
        playlist_contents.Items.Clear();
        foreach (var oldItem in previous_order)
        {
            playlist_contents.Items.Add(oldItem);
        }
    }
    
    //GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true);
}
    private void Shuffle_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        ShuffleMain();

        foreach (ListBoxItem item in playlist_contents.Items)
        {
            if (item.Content.ToString().Contains(media_title_display.Text))
            {
                item.FontWeight = FontWeight.Bold;
                return;
            }
        }
    }

    private void Skip_song_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Skip();
    }
    public static bool createdOptions = false;
    private void Options_menu_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        if (!createdOptions)
        {
            createdOptions = true;
            OptionsWindow newOptions = new OptionsWindow(this);
            newOptions.Show();
        }
    }

    private void InputElement_OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var window = TopLevel.GetTopLevel(this) as Window;
        window.Focus();
        playlist_contents.SelectedItem = null;
    }
}