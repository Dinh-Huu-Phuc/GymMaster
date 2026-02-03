"""
Liveness Detection Service using Eye Blink Detection
"""
import cv2
import numpy as np
from typing import List, Dict
from scipy.spatial import distance as dist
import os

from .face_detector import FaceDetector

class LivenessDetector:
    def __init__(self):
        self.face_detector = FaceDetector()
        
        # Eye landmarks indices (for OpenCV-based detection)
        # Simplified eye detection using basic landmarks
        self.EAR_THRESHOLD = float(os.getenv("LIVENESS_THRESHOLD", 0.25))
        self.BLINK_FRAMES_THRESHOLD = 2
        
        # Eye cascade for OpenCV
        self.eye_cascade = cv2.CascadeClassifier(
            cv2.data.haarcascades + 'haarcascade_eye.xml'
        )
    
    def calculate_ear(self, eye_landmarks: np.ndarray) -> float:
        """
        Calculate Eye Aspect Ratio (EAR)
        Simplified version for basic landmarks
        """
        if len(eye_landmarks) < 3:
            return 0.3  # Default open eye value
        
        # For simplified landmarks, use distance-based approximation
        # Vertical distance
        if len(eye_landmarks) >= 6:
            A = dist.euclidean(eye_landmarks[1], eye_landmarks[5])
            B = dist.euclidean(eye_landmarks[2], eye_landmarks[4])
            C = dist.euclidean(eye_landmarks[0], eye_landmarks[3])
            ear = (A + B) / (2.0 * C)
        else:
            # Very simplified - just use first 3 points
            A = dist.euclidean(eye_landmarks[0], eye_landmarks[1])
            B = dist.euclidean(eye_landmarks[1], eye_landmarks[2])
            ear = A / (B + 0.001)  # Avoid division by zero
        
        return ear
    
    def detect_blink_opencv(self, image: np.ndarray) -> Dict:
        """
        Detect eye blink using OpenCV
        """
        gray = cv2.cvtColor(image, cv2.COLOR_BGR2GRAY)
        
        # Detect eyes
        eyes = self.eye_cascade.detectMultiScale(
            gray,
            scaleFactor=1.1,
            minNeighbors=5,
            minSize=(20, 20)
        )
        
        if len(eyes) < 2:
            return {
                "blink_detected": False,
                "left_ear": 0.0,
                "right_ear": 0.0,
                "avg_ear": 0.0,
                "eyes_detected": len(eyes)
            }
        
        # Calculate EAR for detected eyes
        ear_values = []
        for (ex, ey, ew, eh) in eyes[:2]:
            # Simple EAR approximation based on eye dimensions
            ear = eh / (ew + 0.001)
            ear_values.append(ear)
        
        avg_ear = np.mean(ear_values)
        blink_detected = avg_ear < self.EAR_THRESHOLD
        
        return {
            "blink_detected": blink_detected,
            "left_ear": float(ear_values[0]) if len(ear_values) > 0 else 0.0,
            "right_ear": float(ear_values[1]) if len(ear_values) > 1 else 0.0,
            "avg_ear": float(avg_ear),
            "eyes_detected": len(eyes)
        }
    
    def detect_blink(self, landmarks: np.ndarray) -> Dict:
        """
        Detect eye blink from face landmarks
        Returns: dict with blink status and EAR values
        """
        if landmarks is None or len(landmarks) < 6:
            return {
                "blink_detected": False,
                "left_ear": 0.0,
                "right_ear": 0.0,
                "avg_ear": 0.0
            }
        
        # For simplified landmarks, use basic calculation
        # Assume first half are left eye, second half are right eye
        mid = len(landmarks) // 2
        left_eye = landmarks[:mid]
        right_eye = landmarks[mid:]
        
        # Calculate EAR for both eyes
        left_ear = self.calculate_ear(left_eye)
        right_ear = self.calculate_ear(right_eye)
        avg_ear = (left_ear + right_ear) / 2.0
        
        # Detect blink (EAR below threshold)
        blink_detected = avg_ear < self.EAR_THRESHOLD
        
        return {
            "blink_detected": blink_detected,
            "left_ear": float(left_ear),
            "right_ear": float(right_ear),
            "avg_ear": float(avg_ear)
        }
    
    async def detect_liveness(self, frames: List[str]) -> Dict:
        """
        Detect liveness from multiple frames using eye blink detection
        
        Args:
            frames: List of base64 encoded images
        
        Returns:
            Dict with liveness result
        """
        if not frames or len(frames) < 3:
            return {
                "is_live": False,
                "confidence": 0.0,
                "method": "eye_blink",
                "message": "Insufficient frames for liveness detection"
            }
        
        blink_count = 0
        ear_values = []
        frames_with_face = 0
        eyes_detected_count = 0
        
        for frame_b64 in frames:
            try:
                # Convert base64 to image
                image = self.face_detector.base64_to_image(frame_b64)
                
                # Try OpenCV-based eye detection first
                blink_result = self.detect_blink_opencv(image)
                
                if blink_result["eyes_detected"] >= 2:
                    frames_with_face += 1
                    eyes_detected_count += 1
                    ear_values.append(blink_result["avg_ear"])
                    
                    if blink_result["blink_detected"]:
                        blink_count += 1
                else:
                    # Fallback to landmarks if available
                    landmarks = self.face_detector.get_face_landmarks(image)
                    
                    if landmarks is not None:
                        frames_with_face += 1
                        blink_result = self.detect_blink(landmarks)
                        ear_values.append(blink_result["avg_ear"])
                        
                        if blink_result["blink_detected"]:
                            blink_count += 1
            
            except Exception as e:
                print(f"Error processing frame: {e}")
                continue
        
        # Check if we have enough valid frames
        if frames_with_face < 2:
            return {
                "is_live": False,
                "confidence": 0.0,
                "method": "eye_blink",
                "message": "Could not detect face/eyes in enough frames"
            }
        
        # Calculate EAR variance (live faces have more variance)
        ear_variance = float(np.var(ear_values)) if ear_values else 0.0
        
        # Liveness criteria (relaxed for OpenCV-based detection):
        # 1. At least one blink detected OR
        # 2. Moderate EAR variance (indicating movement)
        is_live = blink_count >= 1 or ear_variance > 0.005
        
        # Calculate confidence
        confidence = min(1.0, (blink_count * 0.4 + ear_variance * 20 + (eyes_detected_count / len(frames)) * 0.3))
        
        message = "Live person detected"
        if not is_live:
            if blink_count == 0:
                message = "No eye blink detected - possible photo/video"
            else:
                message = "Insufficient eye movement - possible static image"
        
        return {
            "is_live": is_live,
            "confidence": float(confidence),
            "method": "eye_blink_opencv",
            "message": message,
            "details": {
                "blink_count": blink_count,
                "ear_variance": float(ear_variance),
                "frames_processed": frames_with_face,
                "eyes_detected_frames": eyes_detected_count
            }
        }
    
    def detect_head_movement(self, frames: List[str]) -> Dict:
        """
        Alternative liveness detection using head movement
        (Not implemented yet - placeholder for future enhancement)
        """
        return {
            "is_live": False,
            "confidence": 0.0,
            "method": "head_movement",
            "message": "Head movement detection not implemented yet"
        }
