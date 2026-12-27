using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace SmartPhotoGallery
{
    public class DetectedFace
    {
        public int face_index { get; set; }
        public List<float> embedding { get; set; }
        public List<float> bbox { get; set; }
        public float? confidence { get; set; }
    }

    public class FaceAnalysisResponse
    {
        public string status { get; set; }
        public string model { get; set; }
        public int face_count { get; set; }
        public List<DetectedFace> faces { get; set; }
    }

    public static class FaceEngineClient
    {
        public static FaceAnalysisResponse Analyze(string path)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = Int32.MaxValue;
            byte[] data = Encoding.UTF8.GetBytes(js.Serialize(new { image_path = path }));
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(GalleryConfig.FaceEngineUrl + "/analyze");
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Timeout = 180000;
            req.ReadWriteTimeout = 180000;
            req.ContentLength = data.Length;

            try
            {
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                string text;
                using (HttpWebResponse response = (HttpWebResponse)req.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                    text = reader.ReadToEnd();

                FaceAnalysisResponse result = js.Deserialize<FaceAnalysisResponse>(text);
                if (result == null || result.status != "success")
                    throw new Exception("Face service returned an invalid response.");
                if (result.faces == null) result.faces = new List<DetectedFace>();
                foreach (DetectedFace f in result.faces)
                    if (f.embedding == null || f.embedding.Count != 128)
                        throw new Exception("SFace embedding must contain 128 float values.");
                return result;
            }
            catch (WebException ex)
            {
                string message = ex.Message;
                if (ex.Response != null)
                    using (StreamReader r = new StreamReader(ex.Response.GetResponseStream()))
                        message = r.ReadToEnd();
                throw new Exception("Face service error: " + message, ex);
            }
        }
    }
}
