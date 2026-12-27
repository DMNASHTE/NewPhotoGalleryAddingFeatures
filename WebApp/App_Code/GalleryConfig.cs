
using System;
using System.Configuration;
using System.Globalization;
using System.IO;


namespace SmartPhotoGallery
{
    public static class GalleryConfig
    {
        public static string PhotoRoot
        {
            get
            {
                return ConfigurationManager.AppSettings["PhotoRoot"];
            }
        }

        public static string FaceEngineUrl
        {
            get
            {
                return ConfigurationManager.AppSettings["AIServiceUrl"];
            }
        }

        public static double MatchThreshold
        {
            get
            {
                double threshold;

                if (!Double.TryParse(
                    ConfigurationManager.AppSettings["MatchThreshold"],
                    out threshold))
                {
                    return 0.363;
                }

                if (threshold < 0 || threshold > 1)
                    return 0.363;

                return threshold;
            }
        }

        public static string ReferencePhotoRoot
        {
            get
            {
                string path = ConfigurationManager.AppSettings["ReferencePhotoRoot"];

                if (String.IsNullOrWhiteSpace(path))
                {
                    path = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "ReferencePhotos"
                    );
                }

                return path;
            }
        }
    }
}
