
from flask import Flask, jsonify, request
import os
import cv2
import numpy as np
import mysql.connector

import threading
import time
import urllib.request
import urllib.error
from config import DB_CONFIG, PHOTO_ROOT, SIMILARITY_THRESHOLD


app = Flask(__name__)

app.config["MAX_CONTENT_LENGTH"] = 5 * 1024 * 1024

BASE_DIR = os.path.dirname(os.path.abspath(__file__))

YUNET_MODEL = os.path.join(
    BASE_DIR,
    "models",
    "face_detection_yunet_2023mar.onnx"
)

SFACE_MODEL = os.path.join(
    BASE_DIR,
    "models",
    "face_recognition_sface_2021dec.onnx"
)

MODEL_NAME = "OpenCV-SFace-2021dec"


# ---------------------------------------------------------
# LOAD AI MODELS
# ---------------------------------------------------------

if not os.path.isfile(YUNET_MODEL):
    raise FileNotFoundError(
        "YuNet model not found: " + YUNET_MODEL
    )

if not os.path.isfile(SFACE_MODEL):
    raise FileNotFoundError(
        "SFace model not found: " + SFACE_MODEL
    )


detector = cv2.FaceDetectorYN_create(
    YUNET_MODEL,
    "",
    (320, 320),
    0.9,
    0.3,
    5000
)

recognizer = cv2.FaceRecognizerSF_create(
    SFACE_MODEL,
    ""
)


# ---------------------------------------------------------
# HOME API
# ---------------------------------------------------------

@app.route("/", methods=["GET"])
def home():

    return jsonify({
        "message": "Smart Photo Gallery AI Service",
        "status": "running"
    })


# ---------------------------------------------------------
# HEALTH CHECK API
# ---------------------------------------------------------

@app.route("/health", methods=["GET"])
def health():

    mysql_status = False

    connection = None

    try:
        connection = mysql.connector.connect(**DB_CONFIG)

        mysql_status = connection.is_connected()

    except Exception:
        app.logger.exception("MySQL health check failed")

    finally:
        if connection:
            connection.close()

    checks = {
        "yunet_model": os.path.isfile(YUNET_MODEL),
        "sface_model": os.path.isfile(SFACE_MODEL),
        "photo_archive": os.path.isdir(PHOTO_ROOT),
        "mysql_connection": mysql_status
    }

    healthy = all(checks.values())

    return jsonify({
        "service": "Smart Photo Gallery AI",
        "status": "healthy" if healthy else "not_ready",
        "checks": checks
    })


# ---------------------------------------------------------
# COMMON IMAGE PROCESSING FUNCTIONS
# ---------------------------------------------------------

def decode_uploaded_image(image_bytes):

    image_array = np.frombuffer(
        image_bytes,
        dtype=np.uint8
    )

    image = cv2.imdecode(
        image_array,
        cv2.IMREAD_COLOR
    )

    return image


def extract_face_feature(image):

    if image is None:
        raise ValueError("Invalid or unreadable image.")

    height, width = image.shape[:2]

    detector.setInputSize((width, height))

    _, faces = detector.detect(image)

    if faces is None or len(faces) == 0:
        return []

    features = []

    for face in faces:

        aligned_face = recognizer.alignCrop(
            image,
            face
        )

        feature = recognizer.feature(
            aligned_face
        )

        if feature is None or feature.size == 0:
            continue

        feature = np.asarray(
            feature,
            dtype=np.float32
        ).reshape(-1)

        if feature.size != 128:
            continue

        if not np.all(np.isfinite(feature)):
            continue

        features.append(feature)

    return features


def cosine_similarity(feature1, feature2):

    feature1 = np.asarray(
        feature1,
        dtype=np.float32
    ).reshape(-1)

    feature2 = np.asarray(
        feature2,
        dtype=np.float32
    ).reshape(-1)

    if feature1.size != feature2.size:
        return -1.0

    norm1 = np.linalg.norm(feature1)
    norm2 = np.linalg.norm(feature2)

    if norm1 == 0 or norm2 == 0:
        return -1.0

    similarity = np.dot(
        feature1,
        feature2
    ) / (norm1 * norm2)

    return float(similarity)


def get_safe_photo_path(stored_path):

    stored_path = os.path.expandvars(
        str(stored_path)
    )

    if not os.path.isabs(stored_path):

        stored_path = os.path.join(
            PHOTO_ROOT,
            stored_path
        )

    full_path = os.path.abspath(stored_path)

    root_path = os.path.abspath(PHOTO_ROOT)

    try:

        common_path = os.path.commonpath([
            root_path,
            full_path
        ])

    except ValueError:

        raise ValueError("Invalid photograph path.")

    if os.path.normcase(common_path) != os.path.normcase(root_path):

        raise ValueError(
            "Photograph is outside the configured archive."
        )

    return full_path


# ---------------------------------------------------------
# REGISTER PERSON API
# ---------------------------------------------------------

@app.route("/register-person", methods=["POST"])
def register_person():

    connection = None
    cursor = None

    try:

        # Read person information.

        person_name = request.form.get(
            "person_name",
            ""
        ).strip()

        designation = request.form.get(
            "designation",
            ""
        ).strip()

        consent = request.form.get(
            "consent",
            ""
        ).lower()

        if not person_name:

            return jsonify({
                "success": False,
                "message": "Person name is required."
            }), 400

        if len(person_name) > 200:

            return jsonify({
                "success": False,
                "message": "Person name is too long."
            }), 400

        if len(designation) > 150:

            return jsonify({
                "success": False,
                "message": "Designation is too long."
            }), 400

        if consent != "true":

            return jsonify({
                "success": False,
                "message": "Permission confirmation is required."
            }), 400

        if "photo" not in request.files:

            return jsonify({
                "success": False,
                "message": "Please upload one photograph."
            }), 400

        photo = request.files["photo"]

        if not photo.filename:

            return jsonify({
                "success": False,
                "message": "Please select a photograph."
            }), 400

        extension = os.path.splitext(
            photo.filename
        )[1].lower()

        if extension not in [".jpg", ".jpeg", ".png"]:

            return jsonify({
                "success": False,
                "message": "Only JPG, JPEG and PNG are allowed."
            }), 400

        image_bytes = photo.read()

        if not image_bytes:

            return jsonify({
                "success": False,
                "message": "The selected image is empty."
            }), 400

        if len(image_bytes) > 5 * 1024 * 1024:

            return jsonify({
                "success": False,
                "message": "Image must not exceed 5 MB."
            }), 400

        # Decode uploaded photograph in memory.
        # Original uploaded image is not saved.

        image = decode_uploaded_image(image_bytes)

        if image is None:

            return jsonify({
                "success": False,
                "message": "Invalid or unreadable image."
            }), 400

        height, width = image.shape[:2]

        if width < 100 or height < 100:

            return jsonify({
                "success": False,
                "message": "Please upload a higher-resolution image."
            }), 400

        # Detect and extract one face.

        features = extract_face_feature(image)

        if len(features) == 0:

            return jsonify({
                "success": False,
                "message": "No face detected. Upload a clear face photograph."
            }), 400

        if len(features) != 1:

            return jsonify({
                "success": False,
                "message": "Please upload a photograph containing exactly one face."
            }), 400

        feature = features[0]

        # Save 128 float32 values as binary data.

        embedding_blob = feature.tobytes()

        connection = mysql.connector.connect(
            **DB_CONFIG
        )

        connection.start_transaction()

        cursor = connection.cursor()

        cursor.execute(
            """
            INSERT INTO gallery_people
                (person_name, designation, is_active)
            VALUES (%s, %s, 1)
            """,
            (
                person_name,
                designation
            )
        )

        person_id = cursor.lastrowid

        cursor.execute(
            """
            INSERT INTO gallery_person_face_templates
                (person_id, face_embedding, model_name)
            VALUES (%s, %s, %s)
            """,
            (
                person_id,
                embedding_blob,
                MODEL_NAME
            )
        )

        template_id = cursor.lastrowid

        connection.commit()

        return jsonify({
            "success": True,
            "message": "Person registered successfully.",
            "person_id": person_id,
            "template_id": template_id,
            "person_name": person_name,
            "designation": designation,
            "face_detection": "One face detected by YuNet",
            "face_recognition": "SFace template generated"
        }), 201

    except Exception:

        if connection:
            connection.rollback()

        app.logger.exception(
            "Person registration failed"
        )

        return jsonify({
            "success": False,
            "message": "Registration failed. Check the Python server log."
        }), 500

    finally:

        if cursor:
            cursor.close()

        if connection:
            connection.close()


# ---------------------------------------------------------
# LOAD REGISTERED PEOPLE AND FACE TEMPLATES
# ---------------------------------------------------------

def load_registered_templates(cursor):

    cursor.execute(
        """
        SELECT
            p.person_id,
            p.person_name,
            t.face_embedding,
            t.model_name
        FROM gallery_people p
        INNER JOIN gallery_person_face_templates t
            ON p.person_id = t.person_id
        WHERE p.is_active = 1
          AND t.model_name = %s
        """,
        (MODEL_NAME,)
    )

    rows = cursor.fetchall()

    templates = []

    for row in rows:

        embedding_blob = row["face_embedding"]

        if embedding_blob is None:
            continue

        feature = np.frombuffer(
            bytes(embedding_blob),
            dtype=np.float32
        )

        if feature.size != 128:
            app.logger.warning(
                "Invalid face template for person_id %s",
                row["person_id"]
            )
            continue

        if not np.all(np.isfinite(feature)):
            continue

        templates.append({
            "person_id": row["person_id"],
            "person_name": row["person_name"],
            "feature": feature
        })

    return templates


# ---------------------------------------------------------
# MATCH REGISTERED PEOPLE WITH ARCHIVE PHOTOGRAPHS
# ---------------------------------------------------------

@app.route("/match-persons", methods=["POST"])
def match_persons():

    connection = None
    cursor = None

    photos_completed = 0
    photos_failed = 0
    matches_inserted = 0

    try:

        connection = mysql.connector.connect(
            **DB_CONFIG
        )

        cursor = connection.cursor(
            dictionary=True
        )

        # Step 1: Load registered people.

        templates = load_registered_templates(
            cursor
        )

        if not templates:

            return jsonify({
                "success": False,
                "message": "No valid registered face templates found."
            }), 400

        # Step 2: Load all indexed photographs.

        cursor.execute(
            """
            SELECT
                photo_id,
                photo_path
            FROM gallery_photos
            ORDER BY photo_id
            """
        )

        photos = cursor.fetchall()

        if not photos:

            return jsonify({
                "success": False,
                "message": "No indexed photographs found."
            }), 404

        # Step 3: Process each photograph.

        for photo in photos:

            photo_id = photo["photo_id"]

            try:

                cursor.execute(
                    """
                    UPDATE gallery_photos
                    SET scan_status = 'processing',
                        last_error = NULL
                    WHERE photo_id = %s
                    """,
                    (photo_id,)
                )

                connection.commit()

                # Read photograph.

                photo_path = get_safe_photo_path(
                    photo["photo_path"]
                )

                if not os.path.isfile(photo_path):

                    raise FileNotFoundError(
                        "Photograph does not exist: " + photo_path
                    )

                image = cv2.imread(
                    photo_path,
                    cv2.IMREAD_COLOR
                )

                if image is None:

                    raise ValueError(
                        "Unable to read photograph."
                    )

                # Detect and extract all faces.

                features = extract_face_feature(
                    image
                )

                # Store the highest similarity score for each person.

                person_scores = {}

                for feature in features:

                    for template in templates:

                        similarity = cosine_similarity(
                            feature,
                            template["feature"]
                        )

                        person_id = template["person_id"]

                        if similarity >= SIMILARITY_THRESHOLD:

                            if (
                                person_id not in person_scores
                                or similarity > person_scores[person_id]
                            ):

                                person_scores[person_id] = similarity

                # Step 4: Save matching records.

                connection.start_transaction()

                # Replace previous matches for this successfully
                # processed photograph.

                cursor.execute(
                    """
                    DELETE FROM gallery_face_matches
                    WHERE photo_id = %s
                    """,
                    (photo_id,)
                )

                for person_id, confidence in person_scores.items():

                    cursor.execute(
                        """
                        INSERT INTO gallery_face_matches
                            (person_id, photo_id, confidence)
                        VALUES (%s, %s, %s)
                        """,
                        (
                            person_id,
                            photo_id,
                            confidence
                        )
                    )

                    matches_inserted += 1

                cursor.execute(
                    """
                    UPDATE gallery_photos
                    SET scan_status = 'completed',
                        scanned_at = NOW(),
                        last_error = NULL
                    WHERE photo_id = %s
                    """,
                    (photo_id,)
                )

                connection.commit()

                photos_completed += 1

            except Exception as photo_error:

                connection.rollback()

                app.logger.exception(
                    "Matching failed for photo_id %s",
                    photo_id
                )

                cursor.execute(
                    """
                    UPDATE gallery_photos
                    SET scan_status = 'failed',
                        last_error = %s
                    WHERE photo_id = %s
                    """,
                    (
                        str(photo_error)[:2000],
                        photo_id
                    )
                )

                connection.commit()

                photos_failed += 1

        return jsonify({
            "success": True,
            "message": "Photo matching process completed.",
            "total_photos": len(photos),
            "photos_completed": photos_completed,
            "photos_failed": photos_failed,
            "matches_inserted": matches_inserted,
            "registered_templates": len(templates),
            "similarity_threshold": SIMILARITY_THRESHOLD
        }), 200

    except Exception:

        if connection:
            connection.rollback()

        app.logger.exception(
            "Photo matching process failed"
        )

        return jsonify({
            "success": False,
            "message": "Matching process failed. Check Python server log."
        }), 500

    finally:

        if cursor:
            cursor.close()

        if connection:
            connection.close()


# ---------------------------------------------------------
# FILE TOO LARGE ERROR
# ---------------------------------------------------------

@app.errorhandler(413)
def file_too_large(error):

    return jsonify({
        "success": False,
        "message": "Image must not exceed 5 MB."
    }), 413


# ---------------------------------------------------------
# START PYTHON SERVICE
# ---------------------------------------------------------

if __name__ == "__main__":

    print("Starting Smart Photo Gallery AI Service...")

    print("API: http://127.0.0.1:5005")

    print("Health: http://127.0.0.1:5005/health")

    print("Register: http://127.0.0.1:5005/register-person")

    print("Match: http://127.0.0.1:5005/match-persons")

    app.run(
        host="127.0.0.1",
        port=5005,
        debug=False,
        use_reloader=False,
        threaded=True
    )
