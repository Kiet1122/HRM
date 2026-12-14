from __future__ import annotations

import base64
import json
import os
import secrets
import sqlite3
import threading
import uuid
from contextlib import closing
from pathlib import Path
from typing import Annotated

import cv2
import numpy as np
from cryptography.hazmat.primitives.ciphers.aead import AESGCM
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field


ROOT = Path(__file__).resolve().parent
DATA_DIR = Path(os.environ.get("FACE_SERVICE_DATA_DIR", ROOT / "data"))
MODEL_DIR = Path(os.environ.get("FACE_SERVICE_MODEL_DIR", ROOT / "models"))
DB_PATH = DATA_DIR / "face-vectors.sqlite3"
KEY_PATH = DATA_DIR / "embedding.key"
MODEL_VERSION = "OpenCV-SFace-2021dec-YuNet-2023mar"
COSINE_THRESHOLD = float(os.environ.get("FACE_COSINE_THRESHOLD", "0.363"))
DETECTION_THRESHOLD = float(os.environ.get("FACE_DETECTION_THRESHOLD", "0.65"))
DETECTION_FALLBACK_THRESHOLDS = (DETECTION_THRESHOLD, 0.45, 0.30)
app = FastAPI(title="Local HRM Face Matcher", version="1.0.0", docs_url=None, redoc_url=None)
detector = None
recognizer = None
model_lock = threading.Lock()


class EnrollRequest(BaseModel):
    employeeId: uuid.UUID
    imageDataUrl: Annotated[str, Field(min_length=100, max_length=4_000_000)]


class VerifyRequest(BaseModel):
    employeeId: uuid.UUID
    enrollmentReference: Annotated[str, Field(min_length=16, max_length=160)]
    imageDataUrls: Annotated[list[str], Field(min_length=3, max_length=6)]


def _initialize_storage() -> None:
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    if not KEY_PATH.exists():
        KEY_PATH.write_bytes(AESGCM.generate_key(bit_length=256))
    with closing(sqlite3.connect(DB_PATH)) as db:
        db.execute("""CREATE TABLE IF NOT EXISTS FaceVector (
            Reference TEXT PRIMARY KEY,
            EmployeeId TEXT NOT NULL UNIQUE,
            Nonce BLOB NOT NULL,
            Ciphertext BLOB NOT NULL,
            ModelVersion TEXT NOT NULL,
            CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
        )""")
        db.commit()


def _cipher() -> AESGCM:
    key = KEY_PATH.read_bytes()
    if len(key) != 32:
        raise RuntimeError("Local biometric embedding key is invalid")
    return AESGCM(key)


def _encode_embedding(vector: np.ndarray, employee_id: uuid.UUID) -> tuple[bytes, bytes]:
    nonce = secrets.token_bytes(12)
    payload = json.dumps(vector.astype(float).tolist(), separators=(",", ":")).encode()
    return nonce, _cipher().encrypt(nonce, payload, str(employee_id).encode())


def _decode_embedding(nonce: bytes, ciphertext: bytes, employee_id: uuid.UUID) -> np.ndarray:
    payload = _cipher().decrypt(nonce, ciphertext, str(employee_id).encode())
    vector = np.asarray(json.loads(payload), dtype=np.float32)
    if vector.shape != (128,):
        raise ValueError("Stored face embedding has an invalid shape")
    return vector


def _cosine_similarity(first: np.ndarray, second: np.ndarray) -> float:
    first_norm = float(np.linalg.norm(first))
    second_norm = float(np.linalg.norm(second))
    if first_norm == 0 or second_norm == 0:
        raise ValueError("Cannot compare an empty face embedding")
    return float(np.dot(first, second) / (first_norm * second_norm))


def _image(data_url: str) -> np.ndarray:
    if not data_url.startswith(("data:image/jpeg;base64,", "data:image/png;base64,")):
        raise HTTPException(status_code=422, detail="Ảnh camera không đúng định dạng.")
    try:
        raw = base64.b64decode(data_url.split(",", 1)[1], validate=True)
    except (ValueError, base64.binascii.Error):
        raise HTTPException(status_code=422, detail="Không đọc được ảnh camera.") from None
    if not raw or len(raw) > 2_500_000:
        raise HTTPException(status_code=413, detail="Ảnh camera vượt giới hạn cho phép.")
    image = cv2.imdecode(np.frombuffer(raw, dtype=np.uint8), cv2.IMREAD_COLOR)
    if image is None or image.size == 0:
        raise HTTPException(status_code=422, detail="Ảnh camera bị lỗi.")
    return image


def _face(image: np.ndarray) -> tuple[np.ndarray, float]:
    if detector is None or recognizer is None:
        raise HTTPException(status_code=503, detail="Model nhận diện khuôn mặt chưa được tải.")
    with model_lock:
        detector.setInputSize((image.shape[1], image.shape[0]))
        faces = None
        for threshold in DETECTION_FALLBACK_THRESHOLDS:
            detector.setScoreThreshold(threshold)
            _, candidate_faces = detector.detect(image)
            if candidate_faces is not None and len(candidate_faces) > 0:
                faces = candidate_faces
                break
        detector.setScoreThreshold(DETECTION_THRESHOLD)

        if faces is None or len(faces) == 0:
            raise HTTPException(status_code=422, detail="Không tìm thấy khuôn mặt. Hãy đưa mặt vào khung hình, nhìn thẳng camera và bảo đảm đủ sáng.")
        if len(faces) != 1:
            raise HTTPException(status_code=422, detail="Chỉ để một người trong khung hình khi quét khuôn mặt.")
        face = faces[0]
        aligned = recognizer.alignCrop(image, face)
        feature = recognizer.feature(aligned).reshape(-1).astype(np.float32)
        norm = float(np.linalg.norm(feature))
        if norm == 0 or feature.shape != (128,):
            raise HTTPException(status_code=422, detail="Không tạo được embedding từ ảnh. Hãy chụp lại.")
        # YuNet landmark slot 2 is the nose tip; normalize against eye distance
        # so that small head yaw is comparable across the camera frames.
        left_eye = face[4:6]
        right_eye = face[6:8]
        nose = face[8:10]
        eye_distance = max(float(np.linalg.norm(right_eye - left_eye)), 1.0)
        pose = float((nose[0] - (left_eye[0] + right_eye[0]) / 2.0) / eye_distance)
        return feature / norm, pose


@app.on_event("startup")
def startup() -> None:
    global detector, recognizer
    _initialize_storage()
    yunet = MODEL_DIR / "yunet.onnx"
    sface = MODEL_DIR / "sface.onnx"
    if not yunet.exists() or not sface.exists():
        return
    detector = cv2.FaceDetectorYN.create(str(yunet), "", (320, 320), DETECTION_THRESHOLD, 0.3, 5000)
    recognizer = cv2.FaceRecognizerSF.create(str(sface), "")


@app.get("/health")
def health() -> dict[str, object]:
    return {"ready": detector is not None and recognizer is not None, "providerVersion": MODEL_VERSION}


@app.post("/enroll")
def enroll(request: EnrollRequest) -> dict[str, object]:
    vector, _ = _face(_image(request.imageDataUrl))
    reference = "face-v1-" + secrets.token_urlsafe(28)
    nonce, ciphertext = _encode_embedding(vector, request.employeeId)
    try:
        with closing(sqlite3.connect(DB_PATH)) as db:
            db.execute(
                "INSERT INTO FaceVector(Reference, EmployeeId, Nonce, Ciphertext, ModelVersion) VALUES(?,?,?,?,?)",
                (reference, str(request.employeeId), nonce, ciphertext, MODEL_VERSION),
            )
            db.commit()
    except sqlite3.IntegrityError:
        raise HTTPException(status_code=409, detail="Nhân viên đã có vector khuôn mặt đăng ký.") from None
    return {"accepted": True, "reference": reference, "providerVersion": MODEL_VERSION}


@app.post("/verify")
def verify(request: VerifyRequest) -> dict[str, object]:
    with closing(sqlite3.connect(DB_PATH)) as db:
        stored = db.execute(
            "SELECT Nonce, Ciphertext, ModelVersion FROM FaceVector WHERE Reference=? AND EmployeeId=?",
            (request.enrollmentReference, str(request.employeeId)),
        ).fetchone()
    if stored is None:
        raise HTTPException(status_code=409, detail="Mẫu khuôn mặt chưa được đăng ký trong dịch vụ nhận diện này.")
    try:
        enrolled = _decode_embedding(stored[0], stored[1], request.employeeId)
    except Exception:
        raise HTTPException(status_code=500, detail="Không giải mã được vector khuôn mặt đã lưu.") from None
    samples: list[np.ndarray] = []
    poses: list[float] = []
    for data_url in request.imageDataUrls:
        vector, pose = _face(_image(data_url))
        samples.append(vector)
        poses.append(pose)
    cosine_scores = [_cosine_similarity(enrolled, vector) for vector in samples]
    score = float(np.mean(cosine_scores))
    # Basic prompted head-motion check; this is a demo liveness signal, not
    # presentation-attack detection suitable for production identity proofing.
    pose_span = max(poses) - min(poses)
    liveness_score = min(pose_span / 0.12, 1.0)
    liveness_passed = pose_span >= 0.035
    return {
        "matched": score >= COSINE_THRESHOLD,
        "livenessPassed": liveness_passed,
        "reference": request.enrollmentReference,
        "matchScore": round(score, 4),
        "livenessScore": round(liveness_score, 4),
        "decisionThreshold": COSINE_THRESHOLD,
        "providerVersion": f"{MODEL_VERSION};cosine-v1",
    }
