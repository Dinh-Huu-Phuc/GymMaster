"""
Face Detection Service using MediaPipe
"""
import cv2
import numpy as np
from typing import Optional, Tuple, List
import base64

try:
    # Try new MediaPipe API (0.10.30+)
    import mediapipe as mp
    from mediapipe.tasks import python
    from mediapipe.tasks.python import vision
    USE_NEW_API = True
except (ImportError, AttributeError):
    # Fallback to old API
    import mediapipe as mp
    USE_NEW_API = False

class FaceDetector:
    def __init__(self):
        if USE_NEW_API:
            # New MediaPipe API (0.10.30+)
            # For now, we'll use OpenCV's Haar Cascade as a simple alternative
            # since the new MediaPipe API requires model files
            self.use_opencv = True
            self.face_cascade = cv2.CascadeClassifier(
                cv2.data.haarcascades + 'haarcascade_frontalface_default.xml'
            )
            self.eye_cascade = cv2.CascadeClassifier(
                cv2.data.haarcascades + 'haarcascade_eye.xml'
            )
            print("⚠️ Using OpenCV Haar Cascade for face detection (MediaPipe 0.10.30+ requires model files)")
        else:
            # Old MediaPipe API
            self.use_opencv = False
            self.mp_face_detection = mp.solutions.face_detection
            self.mp_face_mesh = mp.solutions.face_mesh
            
            # Initialize face detection
            self.face_detection = self.mp_face_detection.FaceDetection(
                model_selection=1,
                min_detection_confidence=0.5
            )
            
            # Initialize face mesh for landmarks
            self.face_mesh = self.mp_face_mesh.FaceMesh(
                static_image_mode=True,
                max_num_faces=1,
                refine_landmarks=True,
                min_detection_confidence=0.5,
                min_tracking_confidence=0.5
            )
    
    def base64_to_image(self, base64_string: str) -> np.ndarray:
        """Convert base64 string to OpenCV image"""
        # Remove data URL prefix if present
        if ',' in base64_string:
            base64_string = base64_string.split(',')[1]
        
        # Decode base64
        img_data = base64.b64decode(base64_string)
        nparr = np.frombuffer(img_data, np.uint8)
        img = cv2.imdecode(nparr, cv2.IMREAD_COLOR)
        
        return img
    
    def detect_face(self, image: np.ndarray) -> Optional[Tuple[int, int, int, int]]:
        """
        Detect face in image and return bounding box
        Returns: (x, y, width, height) or None
        """
        if self.use_opencv:
            # Use OpenCV Haar Cascade
            gray = cv2.cvtColor(image, cv2.COLOR_BGR2GRAY)
            faces = self.face_cascade.detectMultiScale(
                gray,
                scaleFactor=1.1,
                minNeighbors=5,
                minSize=(30, 30)
            )
            
            if len(faces) == 0:
                return None
            
            # Return first face
            x, y, w, h = faces[0]
            return (int(x), int(y), int(w), int(h))
        else:
            # Use old MediaPipe API
            image_rgb = cv2.cvtColor(image, cv2.COLOR_BGR2RGB)
            results = self.face_detection.process(image_rgb)
            
            if not results.detections:
                return None
            
            detection = results.detections[0]
            bbox = detection.location_data.relative_bounding_box
            
            h, w, _ = image.shape
            x = int(bbox.xmin * w)
            y = int(bbox.ymin * h)
            width = int(bbox.width * w)
            height = int(bbox.height * h)
            
            return (x, y, width, height)
    
    def get_face_landmarks(self, image: np.ndarray) -> Optional[np.ndarray]:
        """
        Get face landmarks
        Returns: numpy array with landmark coordinates
        """
        if self.use_opencv:
            # Use OpenCV to detect eyes for basic landmarks
            gray = cv2.cvtColor(image, cv2.COLOR_BGR2GRAY)
            faces = self.face_cascade.detectMultiScale(gray, 1.1, 5)
            
            if len(faces) == 0:
                return None
            
            # Get first face
            (x, y, w, h) = faces[0]
            roi_gray = gray[y:y+h, x:x+w]
            
            # Detect eyes
            eyes = self.eye_cascade.detectMultiScale(roi_gray, 1.1, 5)
            
            if len(eyes) < 2:
                # Return basic face landmarks (corners and center)
                landmarks = np.array([
                    [x, y, 0],  # Top-left
                    [x + w, y, 0],  # Top-right
                    [x + w//2, y + h//2, 0],  # Center
                    [x, y + h, 0],  # Bottom-left
                    [x + w, y + h, 0],  # Bottom-right
                ])
                return landmarks
            
            # Create landmarks from eyes
            landmarks = []
            for (ex, ey, ew, eh) in eyes[:2]:
                # Eye center
                eye_center_x = x + ex + ew//2
                eye_center_y = y + ey + eh//2
                landmarks.append([eye_center_x, eye_center_y, 0])
                
                # Eye corners (approximate)
                landmarks.append([x + ex, y + ey + eh//2, 0])
                landmarks.append([x + ex + ew, y + ey + eh//2, 0])
            
            return np.array(landmarks)
        else:
            # Use old MediaPipe API
            image_rgb = cv2.cvtColor(image, cv2.COLOR_BGR2RGB)
            results = self.face_mesh.process(image_rgb)
            
            if not results.multi_face_landmarks:
                return None
            
            face_landmarks = results.multi_face_landmarks[0]
            
            h, w, _ = image.shape
            landmarks = []
            for landmark in face_landmarks.landmark:
                landmarks.append([
                    landmark.x * w,
                    landmark.y * h,
                    landmark.z * w
                ])
            
            return np.array(landmarks)
    
    def crop_face(self, image: np.ndarray, bbox: Tuple[int, int, int, int], padding: float = 0.2) -> np.ndarray:
        """
        Crop face from image with padding
        """
        x, y, w, h = bbox
        
        # Add padding
        pad_w = int(w * padding)
        pad_h = int(h * padding)
        
        x1 = max(0, x - pad_w)
        y1 = max(0, y - pad_h)
        x2 = min(image.shape[1], x + w + pad_w)
        y2 = min(image.shape[0], y + h + pad_h)
        
        return image[y1:y2, x1:x2]
    
    def __del__(self):
        """Cleanup"""
        if not self.use_opencv:
            if hasattr(self, 'face_detection'):
                self.face_detection.close()
            if hasattr(self, 'face_mesh'):
                self.face_mesh.close()
