using System;
using System.Collections.Generic;
using System.IO;
using MySql.Data.MySqlClient;

namespace SmartPhotoGallery
{
    public class IndexSummary
    {
        public int PhotosProcessed { get; set; }
        public int FacesSaved { get; set; }
        public int Errors { get; set; }
    }

    public static class FaceIndexingService
    {
        private class PhotoRow { public long Id; public string Path; }

        public static IndexSummary IndexPending(int batchSize)
        {
            IndexSummary summary = new IndexSummary();
            List<PhotoRow> pending = new List<PhotoRow>();

            using (MySqlConnection c = Db.Open())
            using (MySqlCommand cmd = new MySqlCommand(
                "SELECT PhotoId,RelativePath FROM Photos WHERE IsFaceIndexed=0 ORDER BY PhotoId LIMIT @n", c))
            {
                cmd.Parameters.AddWithValue("@n", batchSize);
                using (MySqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) pending.Add(new PhotoRow { Id = r.GetInt64(0), Path = r.GetString(1) });
            }

            foreach (PhotoRow photo in pending)
            {
                try
                {
                    string full = ArchiveScanner.ResolvePhoto(photo.Path);
                    FaceAnalysisResponse analysis = FaceEngineClient.Analyze(full);
                    using (MySqlConnection c = Db.Open())
                    using (MySqlTransaction tx = c.BeginTransaction())
                    {
                        using (MySqlCommand del = new MySqlCommand("DELETE FROM PhotoFaces WHERE PhotoId=@id", c, tx))
                        {
                            del.Parameters.AddWithValue("@id", photo.Id);
                            del.ExecuteNonQuery();
                        }
                        foreach (DetectedFace face in analysis.faces)
                        {
                            using (MySqlCommand ins = new MySqlCommand(
                                "INSERT INTO PhotoFaces(PhotoId,FaceIndex,Embedding,ModelName) VALUES(@p,@i,@e,@m)", c, tx))
                            {
                                ins.Parameters.AddWithValue("@p", photo.Id);
                                ins.Parameters.AddWithValue("@i", face.face_index);
                                ins.Parameters.Add("@e", MySqlDbType.LongBlob).Value = Embedding.ToBytes(face.embedding);
                                ins.Parameters.AddWithValue("@m", analysis.model);
                                ins.ExecuteNonQuery();
                            }
                            summary.FacesSaved++;
                        }
                        using (MySqlCommand upd = new MySqlCommand("UPDATE Photos SET IsFaceIndexed=1 WHERE PhotoId=@id", c, tx))
                        {
                            upd.Parameters.AddWithValue("@id", photo.Id);
                            upd.ExecuteNonQuery();
                        }
                        tx.Commit();
                    }
                    summary.PhotosProcessed++;
                }
                catch { summary.Errors++; }
            }
            return summary;
        }
    }
}
