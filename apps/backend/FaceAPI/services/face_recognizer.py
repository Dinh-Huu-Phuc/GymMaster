"""
Face Recognition Service using FaceNet
"""
import torch
import numpy as np
from facenet_pytorch import InceptionResnetV1, MTCNN
from typing import List, Dict, Tuple, Optional
import os
import json
import httpx

from .face_detector import FaceDetector

class FaceRecognizer:
    def __init__(self):
        self.face_detector = FaceDetector()
        self.device = torch.device('cuda' if torch.cuda.is_available() and os.getenv("USE_GPU", "False") == "True" else 'cpu')
        
        # Models will be loaded on startup
        self.mtcnn = None
        self.resnet = None
        self.loaded = False
        
        # Face database (in-memory cache)
        self.face_database: Dict[int, Dict] = {}
        
        # Threshold for face matching (cosine similarity)
        self.match_threshold = float(os.getenv("FACE_MATCH_THRESHOLD", 0.8))
        
        # C# API URL
        self.csharp_api_url = os.getenv("CSHARP_API_URL", "http://localhost:5171/api")
    
    async def load_models(self):
        """Load FaceNet models"""
        try:
            print("📦 Loading MTCNN face detector...")
            self.mtcnn = MTCNN(
                image_size=160,
                margin=0,
                min_face_size=20,
                thresholds=[0.6, 0.7, 0.7],
                factor=0.709,
                post_process=True,
                device=self.device
            )
            
            print("📦 Loading InceptionResnetV1 (FaceNet)...")
            self.resnet = InceptionResnetV1(pretrained='vggface2').eval().to(self.device)
            
            self.loaded = True
            print(f"✅ Models loaded successfully on {self.device}")
            
            # Load existing face database from C# backend
            await self.sync_face_database()
            
        except Exception as e:
            print(f"❌ Error loading models: {e}")
            self.loaded = False
            raise
    
    def is_loaded(self) -> bool:
        """Check if models are loaded"""
        return self.loaded
    
    async def sync_face_database(self):
        """Sync face database from C# backend"""
        try:
            async with httpx.AsyncClient() as client:
                response = await client.post(
                    f"{self.csharp_api_url}/FaceRecognition/recognize",
                    json={"descriptor": []},
                    timeout=10.0
                )
                
                if response.status_code == 200:
                    data = response.json()
                    faces = data.get("faces", [])
                    
                    # Update in-memory database
                    self.face_database = {}
                    for face in faces:
                        user_id = face["userId"]
                        self.face_database[user_id] = {
                            "user_id": user_id,
                            "full_name": face["fullName"],
                            "descriptor": np.array(face["descriptor"], dtype=np.float32),
                            "membership_id": face.get("membershipId"),
                            "membership_type": face.get("membershipType")
                        }
                    
                    print(f"✅ Synced {len(self.face_database)} faces from C# backend")
                else:
                    print(f"⚠️ Failed to sync face database: {response.status_code}")
        
        except Exception as e:
            print(f"⚠️ Error syncing face database: {e}")
    
    def extract_face_embedding(self, image: np.ndarray) -> Optional[np.ndarray]:
        """
        Extract 512-dimensional face embedding using FaceNet
        """
        if not self.loaded:
            raise Exception("Models not loaded")
        
        try:
            # Detect and align face using MTCNN
            face_tensor = self.mtcnn(image)
            
            if face_tensor is None:
                return None
            
            # Add batch dimension
            face_tensor = face_tensor.unsqueeze(0).to(self.device)
            
            # Extract embedding
            with torch.no_grad():
                embedding = self.resnet(face_tensor)
            
            # Convert to numpy
            embedding_np = embedding.cpu().numpy().flatten()
            
            # Normalize
            embedding_np = embedding_np / np.linalg.norm(embedding_np)
            
            return embedding_np
        
        except Exception as e:
            print(f"Error extracting embedding: {e}")
            return None
    
    async def register_face(self, user_id: int, frames: List[str]) -> Tuple[List[float], float]:
        """
        Register face from multiple angles
        
        Args:
            user_id: User ID
            frames: List of 3 base64 encoded images (center, left, right)
        
        Returns:
            Tuple of (averaged_descriptor, quality_score)
        """
        if not self.loaded:
            raise Exception("Models not loaded")
        
        if len(frames) != 3:
            raise ValueError("Exactly 3 frames required")
        
        embeddings = []
        
        for frame_b64 in frames:
            # Convert base64 to image
            image = self.face_detector.base64_to_image(frame_b64)
            
            # Extract embedding
            embedding = self.extract_face_embedding(image)
            
            if embedding is None:
                raise Exception("Could not extract face embedding from one or more frames")
            
            embeddings.append(embedding)
        
        # Average embeddings from all 3 angles
        avg_embedding = np.mean(embeddings, axis=0)
        
        # Normalize
        avg_embedding = avg_embedding / np.linalg.norm(avg_embedding)
        
        # Calculate quality score (based on consistency across angles)
        similarities = []
        for i in range(len(embeddings)):
            for j in range(i + 1, len(embeddings)):
                sim = np.dot(embeddings[i], embeddings[j])
                similarities.append(sim)
        
        quality_score = float(np.mean(similarities))
        
        # Store in database
        self.face_database[user_id] = {
            "user_id": user_id,
            "descriptor": avg_embedding,
            "quality_score": quality_score
        }
        
        # Send to C# backend for persistent storage
        await self.save_to_csharp_backend(user_id, avg_embedding.tolist())
        
        return avg_embedding.tolist(), quality_score
    
    async def save_to_csharp_backend(self, user_id: int, descriptor: List[float]):
        """Save face descriptor to C# backend"""
        try:
            async with httpx.AsyncClient() as client:
                response = await client.post(
                    f"{self.csharp_api_url}/FaceRecognition/register",
                    json={
                        "userId": user_id,
                        "descriptor": descriptor
                    },
                    timeout=10.0
                )
                
                if response.status_code == 200:
                    print(f"✅ Saved face descriptor for user {user_id} to C# backend")
                else:
                    print(f"⚠️ Failed to save to C# backend: {response.status_code}")
        
        except Exception as e:
            print(f"⚠️ Error saving to C# backend: {e}")
    
    async def recognize_face(self, frame: str) -> Dict:
        """
        Recognize face from a single frame
        
        Args:
            frame: Base64 encoded image
        
        Returns:
            Dict with recognition result
        """
        if not self.loaded:
            raise Exception("Models not loaded")
        
        if not self.face_database:
            return {
                "success": False,
                "confidence": 0.0,
                "message": "No faces registered in database"
            }
        
        # Convert base64 to image
        image = self.face_detector.base64_to_image(frame)
        
        # Extract embedding
        embedding = self.extract_face_embedding(image)
        
        if embedding is None:
            return {
                "success": False,
                "confidence": 0.0,
                "message": "Could not detect face in frame"
            }
        
        # Find best match
        best_match_id = None
        best_similarity = 0.0
        
        for user_id, user_data in self.face_database.items():
            stored_descriptor = user_data["descriptor"]
            
            # Calculate cosine similarity
            similarity = float(np.dot(embedding, stored_descriptor))
            
            if similarity > best_similarity:
                best_similarity = similarity
                best_match_id = user_id
        
        # Check if similarity exceeds threshold
        if best_similarity >= self.match_threshold:
            user_data = self.face_database[best_match_id]
            return {
                "success": True,
                "user_id": best_match_id,
                "full_name": user_data.get("full_name", "Unknown"),
                "confidence": best_similarity,
                "message": f"Match found: {user_data.get('full_name', 'Unknown')}"
            }
        else:
            return {
                "success": False,
                "confidence": best_similarity,
                "message": f"No match found (best similarity: {best_similarity:.3f}, threshold: {self.match_threshold})"
            }
    
    async def delete_face(self, user_id: int) -> bool:
        """Delete face data for a user"""
        if user_id in self.face_database:
            del self.face_database[user_id]
            return True
        return False
    
    async def get_stats(self) -> Dict:
        """Get system statistics"""
        return {
            "total_faces": len(self.face_database),
            "models_loaded": self.loaded,
            "device": str(self.device),
            "match_threshold": self.match_threshold
        }
