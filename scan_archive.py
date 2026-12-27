
import os
from pathlib import Path
from datetime import datetime

import mysql.connector
from config import PHOTO_ROOT, DB_CONFIG


SUPPORTED_EXTENSIONS = {".jpg", ".jpeg", ".png"}


def connect_database():
    return mysql.connector.connect(**DB_CONFIG)


def scan_archive():
    root = Path(PHOTO_ROOT)

    if not root.exists() or not root.is_dir():
        print("ERROR: Photo archive folder does not exist:")
        print(root)
        return

    print("=" * 55)
    print("SMART PHOTO GALLERY - ARCHIVE SCANNER")
    print("=" * 55)
    print("Scanning folder:", root)
    print("Please wait...\n")

    connection = None
    cursor = None

    total_events = 0
    total_photos = 0
    skipped_files = 0
    errors = 0

    try:
        connection = connect_database()
        cursor = connection.cursor()

        # Read folders in this structure:
        # PhotoArchive / Year / Event / Images

        for year_folder in sorted(root.iterdir()):

            if not year_folder.is_dir():
                continue

            if not year_folder.name.isdigit() or len(year_folder.name) != 4:
                continue

            event_year = int(year_folder.name)

            for event_folder in sorted(year_folder.iterdir()):

                if not event_folder.is_dir():
                    continue

                event_name = event_folder.name
                event_path = str(event_folder)

                try:
                    # Insert event if it does not already exist.
                    cursor.execute(
                        """
                        INSERT INTO gallery_events
                        (event_year, event_name, event_path)
                        VALUES (%s, %s, %s)
                        ON DUPLICATE KEY UPDATE
                            event_path = VALUES(event_path)
                        """,
                        (event_year, event_name, event_path)
                    )

                    # Get the event ID.
                    cursor.execute(
                        """
                        SELECT event_id
                        FROM gallery_events
                        WHERE event_year = %s
                          AND event_name = %s
                        """,
                        (event_year, event_name)
                    )

                    result = cursor.fetchone()

                    if result is None:
                        raise Exception("Could not retrieve event ID.")

                    event_id = result[0]
                    total_events += 1

                    print(
                        "\nEvent:",
                        event_year,
                        "-",
                        event_name
                    )

                    # Recursively find photographs inside this event.
                    for current_folder, folders, files in os.walk(event_path):

                        for file_name in files:

                            extension = Path(file_name).suffix.lower()

                            if extension not in SUPPORTED_EXTENSIONS:
                                skipped_files += 1
                                continue

                            photo_path = os.path.join(
                                current_folder,
                                file_name
                            )

                            try:
                                file_size = os.path.getsize(photo_path)

                                modified_timestamp = os.path.getmtime(
                                    photo_path
                                )

                                modified_at = datetime.fromtimestamp(
                                    modified_timestamp
                                )

                                # Insert new photograph or update
                                # its existing file information.
                                cursor.execute(
                                    """
                                    INSERT INTO gallery_photos
                                    (
                                        event_id,
                                        photo_name,
                                        photo_path,
                                        file_size,
                                        file_modified_at
                                    )
                                    VALUES (%s, %s, %s, %s, %s)

                                    ON DUPLICATE KEY UPDATE
                                        event_id = VALUES(event_id),
                                        photo_name = VALUES(photo_name),
                                        file_size = VALUES(file_size),
                                        file_modified_at =
                                            VALUES(file_modified_at)
                                    """,
                                    (
                                        event_id,
                                        file_name,
                                        photo_path,
                                        file_size,
                                        modified_at
                                    )
                                )

                                total_photos += 1

                            except Exception as photo_error:
                                errors += 1
                                print(
                                    "Photo error:",
                                    photo_path,
                                    "-",
                                    str(photo_error)
                                )

                    # Save each event's records.
                    connection.commit()

                except Exception as event_error:
                    connection.rollback()
                    errors += 1

                    print(
                        "Event error:",
                        event_name,
                        "-",
                        str(event_error)
                    )

        print("\n" + "=" * 55)
        print("ARCHIVE SCANNING COMPLETED")
        print("=" * 55)
        print("Events processed :", total_events)
        print("Photos processed :", total_photos)
        print("Skipped files    :", skipped_files)
        print("Errors           :", errors)
        print("=" * 55)

    except Exception as error:
        if connection:
            connection.rollback()

        print("\nDATABASE / SCANNER ERROR:")
        print(str(error))

    finally:
        if cursor:
            cursor.close()

        if connection:
            connection.close()


if __name__ == "__main__":
    scan_archive()
