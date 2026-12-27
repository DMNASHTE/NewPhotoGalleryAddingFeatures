using System;
using System.Web;

namespace SmartPhotoGallery
{
    public static class PhotoUrl
    {
        public static string Build(string relativePath)
        {
            return VirtualPathUtility.ToAbsolute("~/Photo.ashx") +
                "?path=" + HttpUtility.UrlEncode(relativePath ?? "");
        }
    }
}
