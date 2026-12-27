
import mysql.connector
from config import DB_CONFIG


def get_connection():
    return mysql.connector.connect(**DB_CONFIG)


def test_connection():
    try:
        connection = get_connection()

        if connection.is_connected():
            print("MySQL connected successfully!")

            cursor = connection.cursor()
            cursor.execute("SHOW TABLES")

            print("\nAvailable database tables:")

            for table in cursor.fetchall():
                print("-", table[0])

            cursor.close()
            connection.close()

    except mysql.connector.Error as error:
        print("Database connection failed:", error)


if __name__ == "__main__":
    test_connection()
