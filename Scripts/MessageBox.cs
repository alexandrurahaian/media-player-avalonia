using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Media_Player.Views;

namespace Media_Player.Scripts;

public enum MessageBoxResult
{
    Ok,
    Yes,
    No,
    Cancel
}

public enum MessageBoxButton
{
    OKCancel,
    OK,
    YesNo,
    YesNoCancel
}

public enum MessageBoxIcon
{
    Add,
    Error,
    Warning,
    Help,
    Info
}

public class MessageBox
{
    public async Task<MessageBoxResult> ShowAsync(string title = "No title", string content = "No content", MessageBoxButton buttons = MessageBoxButton.OKCancel, MessageBoxIcon icon = MessageBoxIcon.Help)
    {
        content = content.Replace(@"\n", "    ");
        Views.MessageBoxView messageBox = new Views.MessageBoxView(title, content, icon, buttons);
        if (title.Length >= 15 || content.Length >= 15)
        {
            messageBox.Width = 1210;
            messageBox.MessageBoxContents.Width = 1200;
            messageBox.MessageBoxContents.FontSize *= 0.7;
        }
        messageBox.Show();
        bool isOpen = true;
        messageBox.Closed += (sender, args) =>
        {
            isOpen = false;
        };
        
        var t = new Task<MessageBoxResult>(() =>
        {
            while (isOpen)
                Task.Delay(150);
            return messageBox.CloseResult;
        });
        t.Start();
        return await t;
    }
    public static void Show(string title = "No title", string content = "No content", MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxIcon icon = MessageBoxIcon.Help, bool output_console = false)
    {
        if (output_console) Console.WriteLine(content);
        Views.MessageBoxView messageBox = new Views.MessageBoxView(title, content, icon, buttons);
        MainWindow mw = (App.Current as App).GetMainWindow();
        mw.IsEnabled = false;
        messageBox.Show();
        messageBox.Closing += (sender, args) => mw.IsEnabled = true;
    }
}