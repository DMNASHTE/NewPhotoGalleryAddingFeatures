
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace SmartPhotoGallery
{
    public class PersonRow
    {
        public int PersonId { get; set; }
        public string PersonName { get; set; }
        public string Designation { get; set; }
        public DateTime CreatedAt { get; set; }
        public int MatchedPhotos { get; set; }
    }

    public static class PersonService
    {
        private const int MaxImageSize = 5 * 1024 * 1024;

        // REGISTER PERSON THROUGH PYTHON API
        public static int Register(
            string name,
            string designation,
            string uploadedPath)
        {
            if (String.IsNullOrWhiteSpace(name))
                throw new Exception("Person name is required.");

            if (String.IsNullOrWhiteSpace(designation))
                throw new Exception("Designation is required.");

            if (!File.Exists(uploadedPath))
                throw new FileNotFoundException(
                    "Uploaded photograph not found.");

            FileInfo info = new FileInfo(uploadedPath);

            if (info.Length < 10 * 1024)
                throw new Exception(
                    "Photograph must be at least 10 KB.");

            if (info.Length > MaxImageSize)
                throw new Exception(
                    "Photograph must not exceed 5 MB.");

            string extension =
                Path.GetExtension(uploadedPath).ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png")
            {
                throw new Exception(
                    "Only JPG, JPEG and PNG photographs are supported.");
            }

            string baseUrl =
                ConfigurationManager.AppSettings["AIServiceUrl"];

            if (String.IsNullOrWhiteSpace(baseUrl))
                throw new Exception(
                    "AIServiceUrl is missing from Web.config.");

            string url =
                baseUrl.Trim().TrimEnd('/') + "/register-person";

            string boundary =
                "---------------------------" +
                Guid.NewGuid().ToString("N");

            HttpWebRequest request =
                (HttpWebRequest)WebRequest.Create(url);

            request.Method = "POST";
            request.ContentType =
                "multipart/form-data; boundary=" + boundary;

            request.Accept = "application/json";
            request.Timeout = 120000;
            request.ReadWriteTimeout = 120000;
            request.KeepAlive = false;

            using (MemoryStream body = new MemoryStream())
            {
                WriteField(body, boundary,
                    "person_name", name.Trim());

                WriteField(body, boundary,
                    "designation", designation.Trim());

                // The PersonManagement page must ask for
                // explicit consent before calling Register().
                WriteField(body, boundary,
                    "consent", "true");

                string contentType =
                    extension == ".png"
                    ? "image/png"
                    : "image/jpeg";

                string fileHeader =
                    "--" + boundary + "\r\n" +
                    "Content-Disposition: form-data; " +
                    "name=\"photo\"; filename=\"person" +
                    extension + "\"\r\n" +
                    "Content-Type: " + contentType +
                    "\r\n\r\n";

                byte[] header =
                    Encoding.ASCII.GetBytes(fileHeader);

                body.Write(header, 0, header.Length);

                using (FileStream file =
                    File.OpenRead(uploadedPath))
                {
                    file.CopyTo(body);
                }

                byte[] newLine =
                    Encoding.ASCII.GetBytes("\r\n");

                body.Write(newLine, 0, newLine.Length);

                byte[] ending =
                    Encoding.ASCII.GetBytes(
                        "--" + boundary + "--\r\n");

                body.Write(ending, 0, ending.Length);

                request.ContentLength = body.Length;
                body.Position = 0;

                using (Stream requestStream =
                    request.GetRequestStream())
                {
                    body.CopyTo(requestStream);
                }
            }

            string responseText;

            try
            {
                using (HttpWebResponse response =
                    (HttpWebResponse)request.GetResponse())
                {
                    using (Stream responseStream =
                        response.GetResponseStream())
                    using (StreamReader reader =
                        new StreamReader(responseStream))
                    {
                        responseText = reader.ReadToEnd();
                    }
                }
            }
            catch (WebException ex)
            {
                string details = ex.Message;

                if (ex.Response != null)
                {
                    using (Stream responseStream =
                        ex.Response.GetResponseStream())
                    {
                        if (responseStream != null)
                        {
                            using (StreamReader reader =
                                new StreamReader(responseStream))
                            {
                                details = reader.ReadToEnd();
                            }
                        }
                    }
                }

                throw new Exception(
                    "Face service error: " + Shorten(details));
            }

            JavaScriptSerializer serializer =
                new JavaScriptSerializer();

            Dictionary<string, object> result;

            try
            {
                result =
                    serializer.Deserialize<Dictionary<string, object>>(
                        responseText);
            }
            catch
            {
                throw new Exception(
                    "Python returned an invalid response: " +
                    Shorten(responseText));
            }

            if (result == null)
                throw new Exception(
                    "Python returned an empty response.");

            bool success =
                result.ContainsKey("success") &&
                Convert.ToBoolean(result["success"]);

            string message =
                result.ContainsKey("message")
                ? Convert.ToString(result["message"])
                : "Registration failed.";

            if (!success)
                throw new Exception(message);

            if (!result.ContainsKey("person_id"))
                throw new Exception(
                    "Python did not return the registered person ID.");

            return Convert.ToInt32(result["person_id"]);
        }

        private static void WriteField(
            MemoryStream body,
            string boundary,
            string fieldName,
            string value)
        {
            string field =
                "--" + boundary + "\r\n" +
                "Content-Disposition: form-data; name=\"" +
                fieldName + "\"\r\n" +
                "Content-Type: text/plain; charset=utf-8\r\n\r\n" +
                value + "\r\n";

            byte[] bytes =
                Encoding.UTF8.GetBytes(field);

            body.Write(bytes, 0, bytes.Length);
        }

        private static string Shorten(string value)
        {
            if (String.IsNullOrEmpty(value))
                return "No response details returned.";

            value = value.Replace("\r", " ")
                         .Replace("\n", " ");

            if (value.Length > 700)
                value = value.Substring(0, 700) + "...";

            return value;
        }

        // LOAD REGISTERED PEOPLE
        public static List<PersonRow> GetAll()
        {
            List<PersonRow> list = new List<PersonRow>();

            using (MySqlConnection c = Db.Open())
            using (MySqlCommand cmd = new MySqlCommand(
                @"SELECT
                    p.person_id,
                    p.person_name,
                    p.designation,
                    p.created_at,
                    COUNT(DISTINCT
                        CASE
                            WHEN fm.confidence >= @threshold
                            THEN fm.photo_id
                        END
                    ) AS MatchedPhotos
                  FROM gallery_people p
                  LEFT JOIN gallery_face_matches fm
                    ON fm.person_id = p.person_id
                  WHERE p.is_active = 1
                  GROUP BY
                    p.person_id,
                    p.person_name,
                    p.designation,
                    p.created_at
                  ORDER BY p.person_name", c))
            {
                cmd.Parameters.AddWithValue(
                    "@threshold",
                    GalleryConfig.MatchThreshold);

                using (MySqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new PersonRow
                        {
                            PersonId =
                                Convert.ToInt32(r["person_id"]),

                            PersonName =
                                Convert.ToString(r["person_name"]),

                            Designation =
                                r["designation"] == DBNull.Value
                                ? ""
                                : Convert.ToString(r["designation"]),

                            CreatedAt =
                                Convert.ToDateTime(r["created_at"]),

                            MatchedPhotos =
                                Convert.ToInt32(r["MatchedPhotos"])
                        });
                    }
                }
            }

            return list;
        }

        // SOFT DELETE: PRESERVE HISTORICAL MATCHES
        public static void Delete(int id)
        {
            using (MySqlConnection c = Db.Open())
            using (MySqlCommand cmd = new MySqlCommand(
                @"UPDATE gallery_people
                  SET is_active = 0
                  WHERE person_id = @id
                    AND is_active = 1", c))
            {
                cmd.Parameters.AddWithValue("@id", id);

                int affected = cmd.ExecuteNonQuery();

                if (affected == 0)
                    throw new Exception(
                        "Person was not found or is already inactive.");
            }
        }
    }
}
