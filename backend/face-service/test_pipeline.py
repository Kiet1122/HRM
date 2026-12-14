import os
import tempfile
import unittest
import uuid
from pathlib import Path

import numpy as np

_test_data = tempfile.TemporaryDirectory(prefix="hrm-face-test-")
os.environ["FACE_SERVICE_DATA_DIR"] = _test_data.name
os.environ.setdefault("FACE_SERVICE_MODEL_DIR", str(Path(__file__).parent / "models"))

import app


class FacePipelineTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        app.startup()

    def test_opencv_models_load(self):
        self.assertTrue(app.health()["ready"])

    def test_encrypted_embedding_round_trip(self):
        employee_id = uuid.uuid4()
        vector = np.arange(1, 129, dtype=np.float32)
        vector /= np.linalg.norm(vector)
        nonce, ciphertext = app._encode_embedding(vector, employee_id)
        self.assertFalse(np.array_equal(ciphertext, vector.tobytes()))
        np.testing.assert_allclose(vector, app._decode_embedding(nonce, ciphertext, employee_id))

    def test_embedding_cannot_be_decrypted_for_another_employee(self):
        nonce, ciphertext = app._encode_embedding(np.ones(128, dtype=np.float32), uuid.uuid4())
        with self.assertRaises(Exception):
            app._decode_embedding(nonce, ciphertext, uuid.uuid4())

    def test_cosine_similarity_distinguishes_same_and_opposite_embeddings(self):
        same = np.zeros(128, dtype=np.float32)
        same[0] = 1
        opposite = -same
        self.assertAlmostEqual(1.0, app._cosine_similarity(same, same))
        self.assertAlmostEqual(-1.0, app._cosine_similarity(same, opposite))

    def test_blank_frame_is_rejected_instead_of_accepting(self):
        blank = np.zeros((480, 640, 3), dtype=np.uint8)
        with self.assertRaises(Exception) as error:
            app._face(blank)
        self.assertEqual(422, error.exception.status_code)


if __name__ == "__main__":
    unittest.main()
