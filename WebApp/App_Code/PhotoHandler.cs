
using System;
using System.IO;
using System.Web;

namespace SmartPhotoGallery
{
    public class PhotoHandler : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            string relativePath = context.Request.QueryString["path"];

            if (String.IsNullOrWhiteSpace(relativePath))
            {
                context.Response.StatusCode = 400;
                context.Response.Write("Photo path is missing.");
                return;
            }

            try
            {
                string root = Path.GetFullPath(GalleryConfig.PhotoRoot);

                if (!Directory.Exists(root))
                    throw new DirectoryNotFoundException(
                        "Photo archive folder does not exist.");

                relativePath = relativePath.Replace(
                    '/', Path.DirectorySeparatorChar);

                if (Path.IsPathRooted(relativePath))
                {
                    context.Response.StatusCode = 403;
                    context.Response.Write("Invalid photo path.");
                    return;
                }

                string fullPath = Path.GetFullPath(
                    Path.Combine(root, relativePath));

                string rootPrefix = root.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;

                if (!fullPath.StartsWith(
                    rootPrefix,
                    StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = 403;
                    context.Response.Write("Access denied.");
                    return;
                }

                if (!File.Exists(fullPath))
                {
                    context.Response.StatusCode = 404;
                    context.Response.Write("Photo file not found.");
                    return;
                }

                string extension =
                    Path.GetExtension(fullPath).ToLowerInvariant();

                string contentType;

                switch (extension)
                {
                    case ".jpg":
                    case ".jpeg":
                        contentType = "image/jpeg";
                        break;

                    case ".png":
                        contentType = "image/png";
                        break;

                    case ".gif":
                        contentType = "image/gif";
                        break;

                    case ".bmp":
                        contentType = "image/bmp";
                        break;

                    case ".webp":
                        contentType = "image/webp";
                        break;

                    default:
                        contentType = "application/octet-stream";
                        break;
                }

                context.Response.Clear();
                context.Response.ContentType = contentType;
                context.Response.Cache.SetCacheability(
                    HttpCacheability.NoCache);

                context.Response.TransmitFile(fullPath);
                context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "PhotoHandler: " + ex.ToString());

                context.Response.Clear();
                context.Response.StatusCode = 500;
                context.Response.ContentType = "text/plain";
                //context.Response.Write("Unable to load photo: " +
                //    HttpUtility.HtmlEncode(ex.Message));
                //context.Response.Clear();
                //context.Response.ContentType = "text/plain";
                context.Response.Write("PhotoHandler is working");
                context.ApplicationInstance.CompleteRequest();
            }
        }

        public bool IsReusable
        {
            get { return true; }
        }
    }
}

