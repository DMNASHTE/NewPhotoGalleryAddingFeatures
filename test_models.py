
import cv2
import os
from config import (
    FACE_DETECTION_MODEL,
    FACE_RECOGNITION_MODEL
)

print("OpenCV Version:", cv2.__version__)

# Check model files
for model in [FACE_DETECTION_MODEL, FACE_RECOGNITION_MODEL]:
    if not os.path.isfile(model):
        raise FileNotFoundError("Model not found: " + model)

print("Both model files found.")

# Load YuNet
detector = cv2.FaceDetectorYN_create(
    FACE_DETECTION_MODEL,
    "",
    (320, 320)
)

print("YuNet loaded successfully.")

# Load SFace
recognizer = cv2.FaceRecognizerSF_create(
    FACE_RECOGNITION_MODEL,
    ""
)

print("SFace loaded successfully.")

print("\nAI MODEL TEST PASSED!")
