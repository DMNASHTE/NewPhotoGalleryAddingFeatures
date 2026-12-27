
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace SmartPhotoGallery
{
    public class MatchSummary
    {
        public int TotalPhotos { get; set; }
        public int PhotosProcessed { get; set; }
        public int PhotosFailed { get; set; }
        public int Matches { get; set; }
        public int RegisteredTemplates { get; set; }
        public double SimilarityThreshold { get; set; }
        public string Message { get; set; }
    }

    public static class FaceMatchingService
    {
        public static MatchSummary RebuildMatches()
        {
            string baseUrl =
                ConfigurationManager.AppSettings["AIServiceUrl"];

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new Exception(
                    "AIServiceUrl is missing in Web.config.");
            }

            string apiUrl =
                baseUrl.TrimEnd('/') + "/match-persons";

            HttpWebRequest request =
                (HttpWebRequest)WebRequest.Create(apiUrl);

            request.Method = "POST";
            request.ContentType = "application/json";
            request.ContentLength = 0;
            request.Timeout = 1800000;
            request.ReadWriteTimeout = 1800000;

            try
            {
                using (HttpWebResponse response =
                    (HttpWebResponse)request.GetResponse())
                using (StreamReader reader =
                    new StreamReader(response.GetResponseStream()))
                {
                    string json = reader.ReadToEnd();

                    JavaScriptSerializer serializer =
                        new JavaScriptSerializer();

                    Dictionary<string, object> data =
                        serializer.Deserialize<
                            Dictionary<string, object>>(json);

                    bool success =
                        Convert.ToBoolean(data["success"]);

                    if (!success)
                    {
                        string message =
                            data.ContainsKey("message")
                            ? Convert.ToString(data["message"])
                            : "Python matching failed.";

                        throw new Exception(message);
                    }

                    MatchSummary result = new MatchSummary();

                    result.TotalPhotos =
                        Convert.ToInt32(data["total_photos"]);

                    result.PhotosProcessed =
                        Convert.ToInt32(data["photos_completed"]);

                    result.PhotosFailed =
                        Convert.ToInt32(data["photos_failed"]);

                    result.Matches =
                        Convert.ToInt32(data["matches_inserted"]);

                    result.RegisteredTemplates =
                        Convert.ToInt32(data["registered_templates"]);

                    result.SimilarityThreshold =
                        Convert.ToDouble(data["similarity_threshold"]);

                    result.Message =
                        Convert.ToString(data["message"]);

                    return result;
                }
            }
            catch (WebException ex)
            {
                string errorMessage = ex.Message;

                if (ex.Response != null)
                {
                    using (StreamReader reader =
                        new StreamReader(
                            ex.Response.GetResponseStream()))
                    {
                        errorMessage = reader.ReadToEnd();
                    }
                }

                throw new Exception(
                    "Unable to call Python AI service: " +
                    errorMessage, ex);
            }
        }
    }
}
