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
    public static class PlaylistHandler
    {
        public static PlaylistObject? selected_playlist = null; 

        public static string LoadConnectionString()
        {
            return "Data Source=./media.db;";
        }

        public static void SavePlaylist(PlaylistObject playlist)
        {
            /*
             * playlist_items is a string separated by the follwing characters: &&**&&(-- that contains the songs/videos to be then loaded into the playlist list.
             * 
             */

            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    SqliteCommand cmd = new SqliteCommand(
                            "INSERT INTO Playlists (name, playlist_items, item_playcount) VALUES (@Name, @PlaylistItems, @ItemPlaycount)",
                            cnn); 
                    cmd.Parameters.AddWithValue("@Name", playlist.name);
                    cmd.Parameters.AddWithValue("@PlaylistItems", UtilityHandler.GeneratePlaylistItemString(playlist.playlist_items));
                    cmd.Parameters.AddWithValue("@ItemPlaycount", UtilityHandler.GeneratePlaylistItemCount(playlist.item_playcount));
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
               // MessageBox.Show("Couldnt save "+ex.Message);
               Console.WriteLine("Couldnt save "+ex.Message);
            }
        }

        public static List<PlaylistObject> GetPlaylists()
        {
            List<PlaylistObject> fetched = new List<PlaylistObject>();
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    string sql = $"SELECT * FROM Playlists";
                    Console.WriteLine(sql);
                    using var cmd = new SqliteCommand(sql, cnn);
                    using var reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        fetched.Add(new PlaylistObject(reader.GetString(0), UtilityHandler.GeneratePlaylistItemList(reader.GetString(1)), UtilityHandler.GeneratePlaylistItemCount(reader.GetString(2))));
                    }
                }
                return fetched;
            }
            catch (Exception ex)
            {
               // MessageBox.Show("Couldn't load " + ex.Message);
                return fetched;
            }
        }

        public static PlaylistObject ?LoadPlaylist(string playlist_name_to_load)
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    string sql = $"SELECT * FROM Playlists WHERE name='{playlist_name_to_load}'";
                    Console.WriteLine(sql);
                    using var cmd = new SqliteCommand(sql, cnn);
                    using var reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        string name = reader.GetString(0);
                        string playlist_items_string = reader.GetString(1);
                        string item_count_string = reader.GetString(2);

                        return new PlaylistObject(name, UtilityHandler.GeneratePlaylistItemList(playlist_items_string), UtilityHandler.GeneratePlaylistItemCount(item_count_string));
                    }
                    return null;
                }
            }
            catch (Exception ex)
            {
                // MessageBox.Show("Couldn't load "+ex.Message);
                return null;
            }
        }

        public static void UpdatePlaylistItemCount(string name, string newItemCount)
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    SqliteCommand cmd = new SqliteCommand("UPDATE Playlists SET item_playcount=@New WHERE name=@Name", cnn);
                    cmd.Parameters.AddWithValue("@Name", name);
                    cmd.Parameters.AddWithValue("@New", newItemCount);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                //MessageBox.Show(ex.Message);
            }
        }
        public static List<PlaylistObject> LoadPlaylists()
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    List<PlaylistObject> objs = new List<PlaylistObject>();
                    cnn.Open();
                    string sql = "SELECT * FROM Playlists";
                    using var cmd = new SqliteCommand(sql, cnn);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        string name = reader.GetString(0);
                        Console.WriteLine(name);
                        string playlist_items = reader.GetString(1);
                        Console.WriteLine(playlist_items);
                        string item_counts = reader.GetString(2);
                        Console.WriteLine(item_counts);

                        PlaylistObject new_obj = new PlaylistObject(name, UtilityHandler.GeneratePlaylistItemList(playlist_items), UtilityHandler.GeneratePlaylistItemCount(item_counts));
                        objs.Add(new_obj);
                    }
                    return objs;
                }
            }
            catch (Exception ex)
            {
                //MessageBox.Show($"Could not fetch all playlists: {ex.Message}");
                return new List<PlaylistObject>();
            }
        }

        public static void DeletePlaylist(string playlist_name)
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    SqliteCommand cmd = new SqliteCommand("DELETE FROM Playlists WHERE name=@name", cnn);
                    cmd.Parameters.AddWithValue("@name", playlist_name);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
               // MessageBox.Show("Couldn't delete "+ex.Message);
            }
        }

        public static void DeleteAllPlaylists()
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    SqliteCommand cmd = new SqliteCommand("DELETE FROM Playlists", cnn);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
              //  MessageBox.Show("Couldn't wipe playlists " + ex.Message);
            }
        }

        public static bool NameAlreadyExists(string name)
        {
            try
            {
                using (SqliteConnection cnn = new SqliteConnection(LoadConnectionString()))
                {
                    cnn.Open();
                    string sql = "SELECT 1 FROM Playlists WHERE name = @name LIMIT 1";
                    using var command = new SqliteCommand(sql, cnn);
                    command.Parameters.AddWithValue("@name", name);

                    using var reader = command.ExecuteReader();
                    return reader.Read();
                }
            }
            catch (Exception ex)
            {
              //  MessageBox.Show("Could not check name: " + ex.Message);
                return true;
            }
        }
    }
}
