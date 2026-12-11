using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace MusicCrudApp
{
    #region MusicDbContext Class

    /// <summary>
    /// Контекст базы данных для работы с Entity Framework Core.
    /// </summary>
    public class MusicDbContext : DbContext
    {
        public DbSet<Artist> Artists { get; set; }

        private readonly string _connectionString;

        public MusicDbContext(string connectionString)
        {
            _connectionString = connectionString;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(_connectionString);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Указываем, что таблица называется Artists и первичный ключ ArtistID
            modelBuilder.Entity<Artist>().ToTable("Artists");
            modelBuilder.Entity<Artist>().HasKey(a => a.Id);
            modelBuilder.Entity<Artist>().Property(a => a.Id).HasColumnName("ArtistID");
            modelBuilder.Entity<Artist>().Property(a => a.Name).HasColumnName("ArtistName");
        }
    }

    #endregion

    #region EfCoreRepository Class

    public class EfCoreRepository
    {
        #region Fields & Constructor

        private readonly string _connectionString;

        public EfCoreRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        #endregion

        #region CRUD Methods

        /// <summary>
        /// CREATE: Добавляет исполнителя через EF Core.
        /// </summary>
        public void AddArtist(string name, string country)
        {
            using var context = new MusicDbContext(_connectionString);
            var artist = new Artist { Name = name, Country = country };

            context.Artists.Add(artist);
            context.SaveChanges();

            Console.WriteLine($"[EF Core] Добавлен исполнитель. Новый ID: {artist.Id}");
        }

        /// <summary>
        /// READ: Выводит на экран всех исполнителей.
        /// </summary>
        public void PrintAllArtists()
        {
            using var context = new MusicDbContext(_connectionString);
            var artists = context.Artists.ToList();

            Console.WriteLine("[EF Core] Список исполнителей:");
            foreach (var a in artists)
            {
                Console.WriteLine($" - ID: {a.Id}, Имя: {a.Name}, Страна: {a.Country}");
            }
        }

        /// <summary>
        /// UPDATE: Обновляет страну исполнителя.
        /// </summary>
        public void UpdateArtistCountry(int artistId, string newCountry)
        {
            using var context = new MusicDbContext(_connectionString);
            var artist = context.Artists.Find(artistId);
            
            if (artist != null)
            {
                artist.Country = newCountry;
                context.SaveChanges();
                Console.WriteLine($"[EF Core] Обновлена страна для ID {artistId}");
            }
        }

        /// <summary>
        /// DELETE: Удаляет исполнителя по ID.
        /// </summary>
        public void DeleteArtist(int artistId)
        {
            using var context = new MusicDbContext(_connectionString);
            var artist = context.Artists.Find(artistId);
            
            if (artist != null)
            {
                context.Artists.Remove(artist);
                context.SaveChanges();
                Console.WriteLine($"[EF Core] Удален исполнитель с ID {artistId}");
            }
        }

        #endregion
    }

    #endregion
}