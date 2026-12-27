using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SmartPhotoGallery
{
    public class MatchRow
    {
        public string PersonName { get; set; }
        public string Designation { get; set; }
        public string YearName { get; set; }
        public string EventName { get; set; }
        public string RelativePath { get; set; }
        public double Similarity { get; set; }
    }

    public static class PhotoSearchService
    {
        public static List<MatchRow> Search(string query)
        {
            List<MatchRow> rows = new List<MatchRow>();
            using (MySqlConnection c = Db.Open())
            using (MySqlCommand cmd = new MySqlCommand(
                @"SELECT p.PersonName,p.Designation,e.YearName,e.EventName,ph.RelativePath,fm.Similarity
                  FROM FaceMatches fm
                  JOIN Persons p ON p.PersonId=fm.PersonId
                  JOIN Photos ph ON ph.PhotoId=fm.PhotoId
                  JOIN Events e ON e.EventId=ph.EventId
                  WHERE (p.PersonName LIKE @q OR p.Designation LIKE @q)
                    AND fm.Similarity >= @threshold
                  ORDER BY fm.Similarity DESC, e.YearName DESC", c))
            {
                cmd.Parameters.AddWithValue("@q", "%" + (query ?? "").Trim() + "%");
                cmd.Parameters.AddWithValue("@threshold", GalleryConfig.MatchThreshold);
                using (MySqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) rows.Add(new MatchRow {
                        PersonName = r.GetString(0),
                        Designation = r.IsDBNull(1) ? "" : r.GetString(1),
                        YearName = r.GetString(2),
                        EventName = r.GetString(3),
                        RelativePath = r.GetString(4),
                        Similarity = r.GetDouble(5)
                    });
            }
            return rows;
        }
    }
}
