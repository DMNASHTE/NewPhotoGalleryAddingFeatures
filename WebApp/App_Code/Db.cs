using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace SmartPhotoGallery
{
    public static class Db
    {
        private static readonly string Cs = GetCs();
        private static string GetCs()
        {
            ConnectionStringSettings s = ConfigurationManager.ConnectionStrings["PhotoGalleryDb"];
            if (s == null || String.IsNullOrWhiteSpace(s.ConnectionString))
                throw new ConfigurationErrorsException("PhotoGalleryDb connection string is missing.");
            return s.ConnectionString;
        }
        public static MySqlConnection Open()
        {
            MySqlConnection c = new MySqlConnection(Cs);
            c.Open();
            return c;
        }
    }
}
