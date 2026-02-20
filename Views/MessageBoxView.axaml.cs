using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Media_Player.Scripts;
using Tmds.DBus.Protocol;

namespace Media_Player.Views;

public partial class MessageBoxView : Window
{
    private static Dictionary<MessageBoxIcon, Bitmap> icons = new Dictionary<MessageBoxIcon, Bitmap>
    {
        [MessageBoxIcon.Add] = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/MessageBox/add.png", UriKind.RelativeOrAbsolute))),
        [MessageBoxIcon.Error] = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/MessageBox/close.png", UriKind.RelativeOrAbsolute))),
        [MessageBoxIcon.Help] = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/MessageBox/help.png", UriKind.RelativeOrAbsolute))),
        [MessageBoxIcon.Info] = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/MessageBox/info.png", UriKind.RelativeOrAbsolute))),
        [MessageBoxIcon.Warning] = new Bitmap(AssetLoader.Open(new Uri("avares://Media Player/Assets/MessageBox/warning.png", UriKind.RelativeOrAbsolute)))
    };

    public MessageBoxResult CloseResult;
    
    #if DEBUG
    public MessageBoxView()
    {}
    #endif
    
    public MessageBoxView(string title = "No title", string content = "No content", MessageBoxIcon icon = MessageBoxIcon.Help, MessageBoxButton buttons = MessageBoxButton.OKCancel)
    {
        InitializeComponent();
        Title = title;
        MessageBoxContents.Text = content;
        Icon = new WindowIcon(icons[icon]);
        MessageBoxImage.Source = icons[icon];

        if (buttons == MessageBoxButton.OKCancel)
        {
            yes_btn.IsVisible = false;
            no_btn.IsVisible = false;
            ok_btn.IsVisible = true;
            cancel_btn.IsVisible = true;
        }
        else if (buttons == MessageBoxButton.OK)
        {
            yes_btn.IsVisible = false;
            no_btn.IsVisible = false;
            cancel_btn.IsVisible = false;
            ok_btn.IsVisible = true;
        }
        else if (buttons == MessageBoxButton.YesNo)
        {
            yes_btn.IsVisible = true;
            no_btn.IsVisible = true;
            cancel_btn.IsVisible = false;
            ok_btn.IsVisible = false;
        }
        else if (buttons == MessageBoxButton.YesNoCancel)
        {
            yes_btn.IsVisible = true;
            no_btn.IsVisible = true;
            cancel_btn.IsVisible = true;
            ok_btn.IsVisible = false;
        }
    }
    
    private void Ok_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        CloseResult = MessageBoxResult.Ok;
        Close();
    }

    private void Cancel_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        CloseResult =  MessageBoxResult.Cancel;
        Close();
    }

    private void Yes_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        CloseResult =  MessageBoxResult.Yes;
        Close();
    }

    private void No_btn_OnClick(object? sender, RoutedEventArgs e)
    {
        CloseResult = MessageBoxResult.No;
        Close();
    }
}