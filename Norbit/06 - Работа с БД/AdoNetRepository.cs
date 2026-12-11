using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace MusicCrudApp
{
    #region Artist Model

    public class Artist
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Country { get; set; }
    }

    #endregion

    #region AdoNetRepository Class

    public class AdoNetRepository
    {
        #region Fields & Constructor

        private readonly string _connectionString;

        public AdoNetRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        #endregion

        #region CRUD Methods

        /// <summary>
        /// CREATE: Добавляет нового исполнителя в базу данных.
        /// </summary>
        public void AddArtist(string name, string country)
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();
            
            using var command = new SqlCommand("INSERT INTO Artists (ArtistName, Country, IsVerified) VALUES (@Name, @Country, 0)", connection);
            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@Country", country);

            var rowsAffected = command.ExecuteNonQuery();
            Console.WriteLine($"[ADO.NET] Добавлен исполнитель. Строк затронуто: {rowsAffected}");
        }

        /// <summary>
        /// READ: Возвращает список всех исполнителей.
        /// </summary>
        public List<Artist> GetArtists()
        {
            var artists = new List<Artist>();
            
            using var connection = new SqlConnection(_connectionString);
            connection.Open();
            
            using var command = new SqlCommand("SELECT ArtistID, ArtistName, Country FROM Artists", connection);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                artists.Add(new Artist
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Country = reader.IsDBNull(2) 
                        ? null 
                        : reader.GetString(2)
                });
            }
            
            return artists;
        }

        /// <summary>
        /// UPDATE: Обновляет страну исполнителя по его ID.
        /// </summary>
        public void UpdateArtistCountry(int artistId, string newCountry)
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();
            
            using var command = new SqlCommand("UPDATE Artists SET Country = @Country WHERE ArtistID = @Id", connection);
            command.Parameters.AddWithValue("@Country", newCountry);
            command.Parameters.AddWithValue("@Id", artistId);

            command.ExecuteNonQuery();
            Console.WriteLine($"[ADO.NET] Обновлена страна для ID {artistId}");
        }

        /// <summary>
        /// DELETE: Удаляет исполнителя по его ID.
        /// </summary>
        public void DeleteArtist(int artistId)
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();
            
            using var command = new SqlCommand("DELETE FROM Artists WHERE ArtistID = @Id", connection);
            command.Parameters.AddWithValue("@Id", artistId);

            command.ExecuteNonQuery();
            Console.WriteLine($"[ADO.NET] Удалён исполнитель с ID {artistId}");
        }

        #endregion
    }

    #endregion
}