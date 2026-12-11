using System;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace MusicCrudApp
{
    #region Program Class

    public class Program
    {
        public static void Main(string[] args)
        {
            #region Config Setup

            /// Загрузка конфигурации из appsettings.json
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            var config = builder.Build();
            var connectionString = config.GetConnectionString("DefaultConnection");

            if (string.IsNullOrEmpty(connectionString))
            {
                Console.WriteLine("Ошибка: Строка подключения не найдена!");
                return;
            }

            #endregion

            #region ADO.NET Test

            Console.WriteLine("### ТЕСТ ADO.NET ###");
            var adoRepo = new AdoNetRepository(connectionString);

            adoRepo.AddArtist("Metallica", "USA");
            var artistsAdo = adoRepo.GetArtists();
            Console.WriteLine($"Всего исполнителей (ADO): {artistsAdo.Count}");
            
            var testIdAdo = artistsAdo[^1].Id;
            adoRepo.UpdateArtistCountry(testIdAdo, "UK");
            adoRepo.DeleteArtist(testIdAdo);

            #endregion

            #region EF Core Test

            Console.WriteLine("\n### ТЕСТ ENTITY FRAMEWORK CORE ###");
            var efRepo = new EfCoreRepository(connectionString);

            efRepo.AddArtist("Aria", "Russia");
            efRepo.PrintAllArtists();

            #endregion
        }
    }

    #endregion
}