using Media_Player.Objects;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Media_Player.Scripts
{
    public static class Externals
    {
        private const string SYSTEM_VERSION = "1.0.0";
        private const int DEFAULT_BACKUP_LIFESPAN = 7; // in days

        public const string PLAYLIST_EXPORT_FILE_EXTENSION = ".mp";
        public const string STATISTICS_EXPORT_FILE_EXTENSION = ".mps";
        public const string BACKUP_FILE_EXTENSION = ".mbk";

        public enum BackupType
        {
            Statistics,
            Playlist
        }

        public struct ExportParams(string p1, bool p2, bool save_count_param, List<PlaylistObject> p3 )
        {
            public List<PlaylistObject> export_list = new List<PlaylistObject>(p3);
            public bool single_file = p2;
            public bool save_play_counts = save_count_param;
            public string export_path = p1;
        }

        private static FileStream MakeFile(string export_path)
        {
            // export_path is a directory path so we scan every file in the directory to increment the file name
            string file_path = Path.Combine(export_path, $"mp_export{PLAYLIST_EXPORT_FILE_EXTENSION}");
            int tries = 0;
            while (File.Exists(file_path))
            {
                tries++;
                file_path = Path.Combine(export_path, $"mp_export_{tries}{PLAYLIST_EXPORT_FILE_EXTENSION}");
            }

            return File.Open(file_path, FileMode.CreateNew);
        }

        public static async Task<bool> ClearOldBackups(int lifespan = -1)
        {
            if (lifespan == -1) lifespan = DEFAULT_BACKUP_LIFESPAN;

            static DateTime? ParseDateTime(string date_time_string)
            {
                int year, month, day, hour, minute;

                try
                {
                    string[] split_date = date_time_string.Replace("]", "").Trim().Split(" ");
                    foreach (string s in split_date)
                    {
                        Console.WriteLine($"Date: {s}");
                    }

                    if (split_date.Length == 4)
                    {
                        day = int.Parse(split_date[0]);
                        month = int.Parse(split_date[1]);
                        year = int.Parse(split_date[2]);

                        string[] time_split = split_date[3].Split(":");
                        hour = int.Parse(time_split[0]);
                        minute = int.Parse(time_split[1]);

                        return new DateTime(year, month, day, hour, minute, 0);
                    }
                }
                catch (Exception ex)
                {
                   // MessageBox.Show($"Could not parse file creation DateTime from header --> {ex.StackTrace} --- {ex.Message}");
                }

                return null;
            }

            try
            {
                string export_dir_path = Path.Combine(AppContext.BaseDirectory, "Backups");
                if (!Directory.Exists(export_dir_path)) throw new DirectoryNotFoundException("Could not find Backups directory!");

                string[] files_in_dir = Directory.GetFiles(export_dir_path);
                foreach (string file_p in files_in_dir)
                {
                    if (!Path.GetExtension(file_p).Contains("mbk")) continue;

                    string? header = string.Empty;
                    using (var file_stream = File.OpenRead(file_p))
                    using (var reader = new StreamReader(file_stream))
                    {
                        header = await reader.ReadLineAsync();
                        while (!reader.EndOfStream)
                        {
                            if (string.IsNullOrEmpty(header)) continue;
                            if (header.StartsWith("[") && header.EndsWith("]") && header.Contains("[EXPORT")) break;
                            header = await reader.ReadLineAsync();
                        }
                    }
                    if (!string.IsNullOrEmpty(header))
                    {
                        // $"[EXPORT HEADER: VERSION={SYSTEM_VERSION}, EXPORTED AT={DateTime.Now.ToString("dd MM yyyy HH:mm")}]"
                        string[] parts = header.Split("=");
                        string date_time_part = parts[2].Replace("@", "");

                        DateTime ?created_at = ParseDateTime(date_time_part);
                        if (created_at == null) throw new Exception("ParseDateTime function returned null.");
                        TimeSpan elapsed = (TimeSpan)(DateTime.Now - created_at);

                        if (elapsed.TotalDays >= lifespan) File.Delete(file_p);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
               // MessageBox.Show($"Could not delete old backup files --> {ex.StackTrace} --- {ex.Message}");
                return false;
            }

        }

        public static async Task<bool> ImportBackup(string backup_file, bool only_import_stats = false, bool only_import_playlists = false)
        {
            try
            {
                if (!File.Exists(backup_file)) throw new FileNotFoundException($"Could not find file: {backup_file}");

                List<PlaylistObject> playlists_ToSave = new List<PlaylistObject>();

                string current_playlist_name = string.Empty;
                List<string> items = new List<string>();
                Dictionary<string, int> plays = new Dictionary<string, int>();


                string[] backup_file_lines = await File.ReadAllLinesAsync(backup_file);

                int playlist_start = -1, statistics_start = -1;

                for (int i = 0; i < backup_file_lines.Length; i++)
                {
                    string line = backup_file_lines[i];

                    if (string.IsNullOrEmpty(line) || line.Contains("[EXPORT")) continue;

                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        if (line.Contains("PLAYLISTS") && playlist_start <= -1) playlist_start = i + 1;
                        else if (line.Contains("STATISTICS") && statistics_start <= -1) statistics_start = i + 1;
                    }
                }

                if (!only_import_stats && playlist_start > -1)
                {
                    string playlist_name = string.Empty;

                    for (int i = playlist_start; i < backup_file_lines.Length; i++)
                    {
                        string line = backup_file_lines[i];
                        if (string.IsNullOrEmpty(line)) continue;

                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            if (!string.IsNullOrEmpty(playlist_name))
                            {
                                playlists_ToSave.Add(new PlaylistObject(playlist_name, new List<string>(items),
                                    new Dictionary<string, int>(plays)));
                                items.Clear();
                                plays.Clear();
                            }

                            playlist_name = line.Substring(1, line.Length - 2);
                        }
                        else
                        {
                            string[] split = line.Split(" | ");
                            if (split.Length == 2)
                            {
                                split[0] = split[0].Trim();
                                split[1] = split[1].Trim();

                                items.Add(split[0]);
                                plays.Add(split[0], Convert.ToInt32(split[1]));
                            }
                        }
                    }
                }

                if (!only_import_playlists && statistics_start > -1)
                {
                    for (int i = statistics_start; i < backup_file_lines.Length; i++)
                    {
                        string line = backup_file_lines[i];

                        if (string.IsNullOrEmpty(line)) continue;
                        SetStatisticsImportData(line);
                    }

                    StatisticsObject.Save();
                }

                // wipes every playlist currently saved
                PlaylistHandler.DeleteAllPlaylists();

                foreach (PlaylistObject playlist in playlists_ToSave)
                {
                    PlaylistHandler.SavePlaylist(playlist);
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not import backup: {ex.StackTrace} --- {ex.Message}", output_console: true);
                return false;
            }
        }

        public static async Task<bool> Backup()
        {
            try
            {
                string backupDir = Path.Combine(AppContext.BaseDirectory, "Backups");

                if (!Directory.Exists(backupDir))
                    Directory.CreateDirectory(backupDir);

                string backupFile = Path.Combine(backupDir, $"backup{BACKUP_FILE_EXTENSION}");

                int tries = 0;
                while (File.Exists(backupFile))
                {
                    tries++;
                    backupFile = Path.Combine(backupDir, $"backup_{tries}{BACKUP_FILE_EXTENSION}");
                }

                List<PlaylistObject> playlists = PlaylistHandler.GetPlaylists();

                using (var fileStream = File.OpenWrite(backupFile))
                using (var writer =  new StreamWriter(fileStream))
                {
                    await WriteHeader(writer);
                    await writer.WriteLineAsync();
                    await writer.WriteLineAsync();
                    await writer.WriteLineAsync("[ - PLAYLISTS - ]");
                    await writer.WriteLineAsync();
                    await writer.WriteLineAsync();

                    foreach (PlaylistObject playlist in playlists)
                        await WriteFileContents(playlist, writer, true);
                    
                    await writer.WriteLineAsync();
                    await writer.WriteLineAsync();
                    await writer.WriteLineAsync("[ - STATISTICS - ]");
                    await writer.WriteLineAsync();
                    await writer.WriteLineAsync();
                }
                await WriteStatisticsContents(backupFile, true);

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not create backup --> {ex.StackTrace} --- {ex.Message}");
                return false;
            }
        }

        private static async Task WriteHeader(StreamWriter streamWriter)
        {
            try
            {
                await streamWriter.WriteLineAsync($"[EXPORT HEADER: VERSION={SYSTEM_VERSION}, EXPORTED AT={DateTime.Now.ToString("dd MM yyyy @ HH:mm")}]");
                await streamWriter.WriteLineAsync();
                await streamWriter.WriteLineAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not write header --> {ex.StackTrace} --- {ex.Message}");
            }
        }

        private static async Task WriteFileContents(PlaylistObject playlist, StreamWriter writer, bool save_play_counts)
        {
            try
            {
                await writer.WriteLineAsync();
                await writer.WriteLineAsync();
                await writer.WriteLineAsync($"[{playlist.name}]");
                await writer.WriteLineAsync();
                await writer.WriteLineAsync();

                foreach (KeyValuePair<string, int> counts in playlist.item_playcount)
                {
                    string to_write = $"{counts.Key} | ";
                    if (save_play_counts) to_write += counts.Value.ToString();
                    else to_write += "0";

                    await writer.WriteLineAsync(to_write);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not write file contents --> {ex.StackTrace} --- {ex.Message}");
            }
        }

        public static async Task<bool> Export(ExportParams exportParams)
        {
            try
            {
                if (exportParams.export_list.Count == 0) throw new Exception("Cannot export empty list");

                if (exportParams.single_file)
                {
                    using (var file_stream = MakeFile(exportParams.export_path))
                    using (var writer = new StreamWriter(file_stream))
                    {
                        await WriteHeader(writer);
                        foreach (PlaylistObject playlist in exportParams.export_list)
                           await WriteFileContents(playlist, writer, exportParams.save_play_counts);
                    }
                }
                else
                {
                    foreach (PlaylistObject playlist in exportParams.export_list)
                    {
                        using (var file_stream = MakeFile(exportParams.export_path))
                        using (var writer = new StreamWriter(file_stream))
                        {
                           await WriteHeader(writer);
                           await WriteFileContents(playlist, writer, exportParams.save_play_counts);
                        }
                    }

                }

                MessageBox.Show($"Successfully exported: {exportParams.export_list.Count} playlists to {exportParams.export_path}", $"Export successfully", MessageBoxButton.OK, MessageBoxIcon.Warning);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not export --> {ex.StackTrace} --- {ex.Message}");
                return false;
            }
        }

        private static async Task WriteStatisticsContents(string file_path, bool append = false)
        {
            string export_contents =
            $"""
             [EXPORT HEADER: VERSION={SYSTEM_VERSION}, EXPORTED AT={DateTime.Now.ToString("dd MM yyyy @ HH:mm")}]

             install_date= {((DateTimeOffset)StatisticsObject.InstallationDate).ToUnixTimeSeconds()}
             time_listened= {StatisticsObject.TimeListened}
             highest_s_time= {StatisticsObject.HighestSessionTime}
             average_s_time= {StatisticsObject.AverageSessionTime}
             sessions= {StatisticsObject.Sessions}
             tracks_played= {StatisticsObject.TracksPlayed}
             most_listened_track= {StatisticsObject.MostListenedTrack}
             most_listened_t_plays= {StatisticsObject.MostListenedTrackPlays}
             total_playlists= {StatisticsObject.TotalPlaylists}
             total_tracks_playlists= {StatisticsObject.TotalTracksInPlaylists}
            """;

            if (!append) await File.WriteAllTextAsync(file_path, export_contents);
            else await File.AppendAllTextAsync(file_path, export_contents);
        }

        public static async Task<bool> ExportStatistics(string export_path, string? custom_Path = null)
        {
            try
            {
                string name = $"mp_statistics";
                string file_path = Path.Combine(export_path, $"{name}{STATISTICS_EXPORT_FILE_EXTENSION}");

                if (!string.IsNullOrEmpty(custom_Path)) file_path = custom_Path;
                else
                {
                    int tries = 0;
                    while (File.Exists(file_path))
                    {
                        tries++;
                        file_path = Path.Combine(export_path, $"{name}_{tries}{STATISTICS_EXPORT_FILE_EXTENSION}");
                    }
                }

                await WriteStatisticsContents(file_path);

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not export statistics --> {ex.StackTrace} --- {ex.Message}");
                return false;
            }
        }

        private static void SetStatisticsImportData(string line)
        {
            string[] split = line.Split("=");
            if (split.Length == 2)
            {
                split[0] = split[0].Trim();
                split[1] = split[1].Trim();

                if (!split[0].Contains("most_listened_track") && split[1].Contains(','))
                    split[1] = split[1].Replace(',', '.');
                
                switch (split[0])
                {
                    case "install_date":
                        // MessageBox.Show(split[0]);
                        StatisticsObject.InstallationDate = DateTimeOffset.FromUnixTimeSeconds(Int64.Parse(split[1])).LocalDateTime;
                        break;
                    case "time_listened":
                        StatisticsObject.TimeListened = Convert.ToDouble(split[1]);
                        break;
                    case "highest_s_time":
                        StatisticsObject.HighestSessionTime = Convert.ToDouble(split[1]);
                        break;
                    case "average_s_time":
                        StatisticsObject.AverageSessionTime = Convert.ToDouble(split[1]);
                        break;
                    case "sessions":
                        StatisticsObject.Sessions = Convert.ToInt32(split[1]);
                        break;
                    case "tracks_played":
                        StatisticsObject.TracksPlayed = Convert.ToInt32(split[1]);
                        break;
                    case "most_listened_track":
                        StatisticsObject.MostListenedTrack = split[1];
                        break;
                    case "most_listened_t_plays":
                        StatisticsObject.MostListenedTrackPlays = Convert.ToInt32(split[1]);
                        break;
                    case "total_playlists":
                        StatisticsObject.TotalPlaylists = Convert.ToInt32(split[1]);
                        break;
                    case "total_tracks_playlists":
                        StatisticsObject.TotalTracksInPlaylists = Convert.ToInt32(split[1]);
                        break;
                }
            }
        }

        public static async Task<bool> ImportStatistics(string file_path)
        {
            try
            {
                if (!File.Exists(file_path)) throw new FileNotFoundException($"Could not find statistics file to import --> {file_path}");

                using (var fileStream = File.OpenRead(file_path))
                using (var reader = new StreamReader(fileStream))
                {
                    string? line = await reader.ReadLineAsync();
                    while (!reader.EndOfStream)
                    {
                        if (string.IsNullOrEmpty(line) || line.Contains("[EXPORT HEADER"))
                        {
                            line = await reader.ReadLineAsync();
                            continue;
                        }

                        SetStatisticsImportData(line);
                        line = await reader.ReadLineAsync();
                    }

                    StatisticsObject.Save();
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not import statistics --> {ex.StackTrace} --- {ex.Message}");
                return false;
            }
        }

        private static async Task<List<PlaylistObject>> ReadPlaylistFileContent(StreamReader reader)
        {
            List<PlaylistObject> playlists_ToSave = new List<PlaylistObject>();

            string current_playlist_name = string.Empty;
            List<string> items = new List<string>();
            Dictionary<string, int> plays = new Dictionary<string, int>();

            string? line = await reader.ReadLineAsync();
            while (true)
            {

                if (reader.EndOfStream)
                {
                    if (items.Count > 0 && !string.IsNullOrEmpty(current_playlist_name) && plays.Count > 0)
                        playlists_ToSave.Add(new PlaylistObject(current_playlist_name, items, plays));

                    break;
                }

                if (string.IsNullOrEmpty(line) || line.Contains("[EXPORT"))
                {
                    line = await reader.ReadLineAsync();
                    continue;
                }

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    if (!string.IsNullOrEmpty(current_playlist_name))
                    {
                        playlists_ToSave.Add(new PlaylistObject(current_playlist_name, new List<string>(items), new Dictionary<string, int>(plays)));
                        items.Clear();
                        plays.Clear();
                    }

                    current_playlist_name = line.Substring(1, line.Length - 2);
                }
                else
                {
                    string[] split = line.Split(" | ");
                    if (split.Length == 2)
                    {
                        items.Add(split[0]);
                        plays.TryAdd(split[0], Convert.ToInt32(split[1]));
                    }
                }
                line = await reader.ReadLineAsync();
            }

            return playlists_ToSave;
        }


        public static async Task<bool> Import(string[] file_paths)
        {
            try
            {
                Dictionary<string, string> renamed = new Dictionary<string, string>();
                List<PlaylistObject> playlists_ToSave = new List<PlaylistObject>();

                foreach (string file_path in file_paths)
                {
                    if (!File.Exists(file_path)) throw new FileNotFoundException($"Could not find the specified file to import --> {file_path}");

                    using (var fileStream = File.OpenRead(file_path))
                    using (var reader = new StreamReader(fileStream))
                    {
                        playlists_ToSave = await ReadPlaylistFileContent(reader);
                    }
                }

                foreach (PlaylistObject playlist in playlists_ToSave)
                {
                    int tries = 0;
                    string original = playlist.name;
                    while (PlaylistHandler.NameAlreadyExists(playlist.name))
                    {
                        tries++;
                        playlist.name = $"{original}_{tries}";
                    }
                    if (original != playlist.name) renamed.Add(original, playlist.name);

                    PlaylistHandler.SavePlaylist(playlist);
                    // Console.WriteLine($"saved {playlist.name} | {playlist.playlist_items.Count} | {playlist.item_playcount.Count}");
                }

                string f = string.Empty;
                foreach (KeyValuePair<string, string> kvp in renamed)
                {
                    f += $"RENAMED {kvp.Key} TO {kvp.Value}\n";
                }
                if (!string.IsNullOrEmpty(f)) MessageBox.Show(f, "Solved naming conflicts...", MessageBoxButton.OK, MessageBoxIcon.Info);

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Something went wrong while attempting to import file --> {ex.StackTrace} --- {ex.Message}");
                return false;
            }
        }
    }
}