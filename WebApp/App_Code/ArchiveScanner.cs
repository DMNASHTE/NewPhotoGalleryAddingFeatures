
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Globalization;
using MySql.Data.MySqlClient;

namespace SmartPhotoGallery
{
    public class ScanSummary
    {
        public int Events { get; set; }
        public int Photos { get; set; }
        public int Changed { get; set; }
        public List<string> Errors { get; set; }

        public ScanSummary()
        {
            Events = 0;
            Photos = 0;
            Changed = 0;
            Errors = new List<string>();
        }
    }

    public static class ArchiveScanner
    {
        private static readonly string[] Extensions =
        {
            ".jpg", ".jpeg", ".png", ".bmp",
            ".gif", ".tif", ".tiff"
        };

        public static ScanSummary Sync()
        {
            ScanSummary result = new ScanSummary();

            string root = Path.GetFullPath(
                GalleryConfig.PhotoRoot
            );

            if (!Directory.Exists(root))
            {
                throw new DirectoryNotFoundException(
                    "Photo archive folder not found: " + root
                );
            }

            foreach (string yearDir in Directory.GetDirectories(root))
            {
                string yearName = Path.GetFileName(yearDir);

                int year;

                if (yearName.Length != 4 ||
                    !Int32.TryParse(yearName, out year))
                {
                    continue;
                }

                foreach (string eventDir in Directory.GetDirectories(yearDir))
                {
                    try
                    {
                        SyncEvent(
                            root,
                            year,
                            eventDir,
                            result
                        );
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(
                            eventDir + ": " + ex.Message
                        );
                    }
                }
            }

            return result;
        }

        private static void SyncEvent(
            string root,
            int year,
            string eventDir,
            ScanSummary summary)
        {
            string relativeEvent = Relative(root, eventDir);

            string eventName = CleanEventName(
                Path.GetFileName(eventDir)
            );

            if (String.IsNullOrWhiteSpace(eventName))
            {
                eventName = Path.GetFileName(eventDir);
            }

            int eventId;

            using (MySqlConnection c = Db.Open())
            {
                string insertEvent = @"
                    INSERT INTO gallery_events
                    (
                        event_year,
                        event_name,
                        event_path
                    )
                    VALUES
                    (
                        @year,
                        @name,
                        @path
                    )
                    ON DUPLICATE KEY UPDATE
                        event_id = LAST_INSERT_ID(event_id),
                        event_name = @name,
                        event_year = @year,
                        event_path = @path;
                ";

                using (MySqlCommand cmd =
                    new MySqlCommand(insertEvent, c))
                {
                    cmd.Parameters.AddWithValue("@year", year);
                    cmd.Parameters.AddWithValue("@name", eventName);
                    cmd.Parameters.AddWithValue("@path", relativeEvent);

                    cmd.ExecuteNonQuery();

                    eventId = Convert.ToInt32(
                        cmd.LastInsertedId
                    );
                }

                if (eventId <= 0)
                {
                    throw new Exception(
                        "Unable to get event ID for " + eventName
                    );
                }

                foreach (string file in Directory.GetFiles(
                    eventDir,
                    "*.*",
                    SearchOption.AllDirectories))
                {
                    string extension =
                        Path.GetExtension(file).ToLowerInvariant();

                    if (Array.IndexOf(Extensions, extension) < 0)
                    {
                        continue;
                    }

                    try
                    {
                        SyncPhoto(
                            c,
                            eventId,
                            root,
                            file,
                            summary
                        );
                    }
                    catch (Exception ex)
                    {
                        summary.Errors.Add(
                            file + ": " + ex.Message
                        );
                    }
                }
            }

            summary.Events++;
        }

        private static void SyncPhoto(
            MySqlConnection c,
            int eventId,
            string root,
            string file,
            ScanSummary summary)
        {
            FileInfo fi = new FileInfo(file);

            string relative = Relative(root, file);

            if (relative.Length > 500)
            {
                throw new Exception(
                    "Relative photo path exceeds 500 characters."
                );
            }

            string hash = Sha256(file);

            string sql = @"
                INSERT INTO gallery_photos
                (
                    event_id,
                    photo_name,
                    photo_path,
                    file_hash,
                    file_size,
                    file_modified_at,
                    scan_status
                )
                VALUES
                (
                    @eventId,
                    @photoName,
                    @photoPath,
                    @hash,
                    @size,
                    @modified,
                    'pending'
                )
                ON DUPLICATE KEY UPDATE

                    scan_status =
                        IF(
                            file_hash IS NULL OR file_hash <> @hash,
                            'pending',
                            scan_status
                        ),

                    event_id = @eventId,
                    photo_name = @photoName,
                    file_hash = @hash,
                    file_size = @size,
                    file_modified_at = @modified;
            ";

            using (MySqlCommand cmd =
                new MySqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue(
                    "@eventId",
                    eventId
                );

                cmd.Parameters.AddWithValue(
                    "@photoName",
                    fi.Name
                );

                cmd.Parameters.AddWithValue(
                    "@photoPath",
                    relative
                );

                cmd.Parameters.AddWithValue(
                    "@hash",
                    hash
                );

                cmd.Parameters.AddWithValue(
                    "@size",
                    fi.Length
                );

                cmd.Parameters.AddWithValue(
                    "@modified",
                    fi.LastWriteTime
                );

                cmd.ExecuteNonQuery();
            }

            summary.Photos++;
        }

        public static string ResolvePhoto(string relative)
        {
            if (String.IsNullOrWhiteSpace(relative))
            {
                throw new ArgumentException(
                    "Photo path is empty."
                );
            }

            string root = Path.GetFullPath(
                GalleryConfig.PhotoRoot
            );

            relative = relative.Replace(
                '/',
                Path.DirectorySeparatorChar
            );

            if (Path.IsPathRooted(relative))
            {
                throw new UnauthorizedAccessException(
                    "Invalid photo path."
                );
            }

            string fullPath = Path.GetFullPath(
                Path.Combine(root, relative)
            );

            string rootWithSeparator =
                root.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar
                ) + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(
                rootWithSeparator,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    "Invalid archive path."
                );
            }

            return fullPath;
        }

        private static string Relative(
            string root,
            string path)
        {
            string fullRoot = Path.GetFullPath(root)
                .TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar
                ) + Path.DirectorySeparatorChar;

            string fullPath = Path.GetFullPath(path);

            if (!fullPath.StartsWith(
                fullRoot,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    "File is outside the photo archive."
                );
            }

            return fullPath.Substring(fullRoot.Length)
                .Replace('\\', '/');
        }

        private static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);

                return BitConverter.ToString(hash)
                    .Replace("-", "")
                    .ToLowerInvariant();
            }
        }

        private static DateTime? ParseDate(string name)
        {
            if (name.Length >= 8)
            {
                DateTime dt;

                if (DateTime.TryParseExact(
                    name.Substring(0, 8),
                    "ddMMyyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out dt))
                {
                    return dt;
                }
            }

            return null;
        }

        private static string CleanEventName(string name)
        {
            if (name.Length >= 8 && ParseDate(name).HasValue)
            {
                return name.Substring(8)
                    .Trim(' ', '-', '_');
            }

            return name;
        }
    }
}
