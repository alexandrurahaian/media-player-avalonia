using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Media_Player.Scripts;

namespace Media_Player.Views;

public partial class CompactWindow : Window
{
    private MainWindow ?Master = null;

    private void InitColor()
        {
            if (Master == null) return;
            string path = (MainWindow.fetched_settings.theme.ToLower() == "dark" ? "/Dark/" : "/Light/");
            pause_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}pause.png", UriKind.RelativeOrAbsolute)))
            };
            Master.pause_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}pause.png", UriKind.RelativeOrAbsolute)))
            };
            if (MainWindow.is_shuffled)
            {
                shuffle_btn.Content = new Image
                {
                    Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}shuffle_triggered.png", UriKind.RelativeOrAbsolute)))
                };
            }
            else
            {
                shuffle_btn.Content = new Image
                {
                    Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}shuffle_untriggered.png", UriKind.RelativeOrAbsolute)))
                };
            }

            skip_song_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}skip.png", UriKind.RelativeOrAbsolute)))
            };
            previous_song_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}previous.png", UriKind.RelativeOrAbsolute)))
            };
            rewind_current_song_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}rewind.png", UriKind.RelativeOrAbsolute)))
            };
            if (MainWindow.is_looping)
            {
                repeat_btn.Content = new Image
                {
                    Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}repeat_triggered.png", UriKind.RelativeOrAbsolute)))
                };
            }
            else
            {
                repeat_btn.Content = new Image
                {
                    Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}repeat_untriggered.png", UriKind.RelativeOrAbsolute)))
                };
            }
        }
    
#if DEBUG

    public CompactWindow()
    {
        InitializeComponent();
    }
    
#endif
    public CompactWindow(MainWindow master_window)
    {
        try
        {
            InitializeComponent();
            Master = master_window;
            volume_bar.Value = Master.video_out_display.Volume * 100;
            volume_display.Text = $"Volume: {volume_bar.Value}";
            media_pos_bar.AddHandler(PointerPressedEvent, Media_pos_bar_OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
            media_pos_bar.AddHandler(PointerReleasedEvent, Media_pos_bar_OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            InitColor();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }

    private void TopLevel_OnClosed(object? sender, EventArgs e)
    {
        MainWindow.compact_window = null;
        MainWindow.compact_mode_enabled = false;
        Dispatcher.UIThread.Invoke(new Action(() =>
        {
            Master.volume_slider.Value = volume_bar.Value;
            Master.pause_btn.Content = new Image
            {
                Source = (MainWindow.current_state == PlayerState.Playing ? new Bitmap(AssetLoader.Open(new Uri(
                    $"avares://Media Player/Assets{(MainWindow.sprite_path)}pause.png",
                    UriKind.RelativeOrAbsolute))) : new Bitmap(AssetLoader.Open(new Uri(
                    $"avares://Media Player/Assets{MainWindow.sprite_path}play.png",
                    UriKind.RelativeOrAbsolute))))
            };
        }));
        // Master.UpdateVolume();
    }

    private void Volume_bar_OnValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        int volume = (int)volume_bar.Value;
        volume_display.Text = $"Volume: {volume}";
        Master.volume_slider.Value = volume_bar.Value;
    }
    
    
    private void Media_pos_bar_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        MainWindow.prev_state = MainWindow.current_state;
        MainWindow.current_state = PlayerState.Paused;
    }

    private void Media_pos_bar_OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        Master.Seek();
    }

    private void Previous_song_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Master.Previous();
    }

    private void Rewind_current_song_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Master.Rewind();
    }

    private void Repeat_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Master.ToggleRepeat();
        if (MainWindow.is_looping)
        {
            repeat_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri(
                    $"avares://Media Player/Assets{MainWindow.sprite_path}repeat_triggered.png", UriKind.RelativeOrAbsolute)))
            };
        }
        else
        {
            repeat_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri(
                    $"avares://Media Player/Assets{MainWindow.sprite_path}repeat_untriggered.png", UriKind.RelativeOrAbsolute)))
            };
        }
    }

    private async void Pause_btn_OnClick(object? sender, RoutedEventArgs e)
    {
            string path = (MainWindow.fetched_settings.theme.ToLower() == "dark" ? "/Dark/" : "/Light/");

            if (MainWindow.current_state == PlayerState.Paused || MainWindow.current_state == PlayerState.None)
            {
                if (MainWindow.current_file_index < Master.playlist_contents.Items.Count)
                { 
                    MainWindow.current_state = PlayerState.Playing;
                    pause_btn.Content = new Image
                    {
                        Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}pause.png",  UriKind.RelativeOrAbsolute))),
                    };
                    Dispatcher.UIThread.Invoke(new Action(() =>
                    {
                        Master.pause_btn.Content = new Image
                        {
                            Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}pause.png",  UriKind.RelativeOrAbsolute))),
                        };
                    }));
                    ListBoxItem? media_item = Master.playlist_contents.Items[MainWindow.current_file_index] as ListBoxItem;

                    if (media_item != null)
                    {
                        bool to_increment = (MainWindow.current_state == PlayerState.None) ? true : false;
                        await Master.PlayMedia(media_item.Tag.ToString(), increment: to_increment);
                        Master.video_out_display.Frequency = MainWindow.media_frequency_playback;
                    }
                    else
                    {
                      MessageBox.Show($"Something went wrong while attempting to fetch object at {MainWindow.current_file_index}", "Couldn't fetch object at index", MessageBoxButton.OK, MessageBoxIcon.Error);
                    }
                }
            }
            else if (MainWindow.current_state == PlayerState.Playing)
            {
                MainWindow.current_state = PlayerState.Paused;
                pause_btn.Content = new Image
                {
                    Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}play.png",  UriKind.RelativeOrAbsolute))),
                };
                Dispatcher.UIThread.Invoke(new Action(() =>
                {
                    Master.pause_btn.Content = new Image
                    {
                        Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{path}play.png",  UriKind.RelativeOrAbsolute))),
                    };
                }));
                Master.video_out_display.Pause();
            }
    }

    private void Shuffle_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Master.ShuffleMain();
        if (MainWindow.is_shuffled)
        {
            shuffle_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{MainWindow.sprite_path}shuffle_triggered.png",  UriKind.RelativeOrAbsolute))),
            };
        }
        else
        {
            shuffle_btn.Content = new Image
            {
                Source = new Bitmap(AssetLoader.Open(new Uri($"avares://Media Player/Assets{MainWindow.sprite_path}shuffle_untriggered.png",  UriKind.RelativeOrAbsolute))),
            };
        }
    }

    private void Skip_song_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        Master.Skip();
    }
    public TimeSpan CalculateNewTimespan()
    {
        double slider_pos = Math.Clamp(media_pos_bar.Value, media_pos_bar.Minimum, media_pos_bar.Maximum);
        double media_duration = Master.video_out_display.Duration.TotalSeconds;

        double target_seconds = (slider_pos / media_pos_bar.Maximum) * media_duration;

        return TimeSpan.FromSeconds(target_seconds);
    }
}