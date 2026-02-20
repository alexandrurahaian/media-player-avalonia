using Media_Player.Objects;
using System;
using System.Collections.Generic;
using System.Configuration;
using Microsoft.Data.Sqlite;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
namespace Media_Player.Scripts
{
    public static class SettingsHandler
    {
        public static string LoadConnectionString()
        {
            return "Data Source=./data.db;";
        }

        public static List<string> GetPreviouslySavedFiles()
        {
            List<string> fetched = new List<string>();
            
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    string sql = "SELECT saved_files FROM Settings";
                    using var cmd = new SqliteCommand(sql, cnn);
                    using var reader = cmd.ExecuteReader();

                    string saved_string = string.Empty;
                    while (reader.Read())
                    {
                        saved_string = reader.GetString(0);
                    }

                    fetched = saved_string.Split(UtilityHandler.PLAYLIST_ITEM_SEPARATOR).ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ERROR LOADING SETTINS #1: {ex.Message}");
            }
            return fetched;
        }

        public static void SaveLoadedFiles(List<string> openedList)
        {
            string joined = string.Empty;
            for (int i = 0; i < openedList.Count; i++)
            {
                if (i <  openedList.Count - 1)
                {
                    joined += openedList[i] + UtilityHandler.PLAYLIST_ITEM_SEPARATOR;
                }
                else
                {
                    joined += openedList[i];
                }
            }

            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    SqliteCommand cmd = new SqliteCommand("UPDATE Settings SET saved_files = @N", cnn);
                    cmd.Parameters.AddWithValue("@N", joined);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        public static void SaveMediaData(string media_source_path, double media_position)
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    SqliteCommand cmd = new SqliteCommand("UPDATE Settings SET current_media_source = @N, current_media_position = @P", cnn);
                    cmd.Parameters.AddWithValue("@N", media_source_path);
                    cmd.Parameters.AddWithValue("@P", media_position);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ERROR LOADING SETTINS #2: {ex.Message}");
            }
        }

        public static (string, double) GetMediaData()
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    string sqlQuery = "SELECT current_media_source, current_media_position FROM Settings";
                    using var cmd = new SqliteCommand(sqlQuery, cnn);
                    using var reader = cmd.ExecuteReader();

                    string fetched_path = string.Empty;
                    double fetched_position = 0;

                    while (reader.Read())
                    {
                        fetched_path = reader.GetString(0);
                        fetched_position = reader.GetDouble(1);
                    }

                    return (fetched_path, fetched_position);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ERROR LOADING SETTINS #3: {ex.Message}");
                return (string.Empty, 0);
            }
        }

        public static void Clear()
        {
            try
            {
                using ( SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    SqliteCommand cmd =
                        new SqliteCommand(
                            "UPDATE Settings SET saved_files=@N, current_media_source=@P, current_media_position=@C",
                            cnn);
                    cmd.Parameters.AddWithValue("@N", string.Empty);
                    cmd.Parameters.AddWithValue("@P",  string.Empty);
                    cmd.Parameters.AddWithValue("@C", 0);
                    cmd.ExecuteNonQuery();
                }
                AppHandler.SaveFile(new AppSettings());
                MessageBox.Show("Cleared saved options.", "Successfully cleared saved options", MessageBoxButton.OK, MessageBoxIcon.Info);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ERROR CLEARING SETTINGS: {ex.Message}");
            }
        }
    }
}