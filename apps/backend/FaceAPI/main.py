"""
FastAPI Backend for Advanced Face Recognition with Liveness Detection
"""
from fastapi import FastAPI, HTTPException, UploadFile, File, Form
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from pydantic import BaseModel
from typing import Optional, List
import uvicorn
import os
from dotenv import load_dotenv

from services.face_detector import FaceDetector
from services.liveness_detector import LivenessDetector
from services.face_recognizer import FaceRecognizer

# Load environment variables
load_dotenv()

# Initialize FastAPI app
app = FastAPI(
    title="Advanced Face Recognition API",
    description="Face recognition with liveness detection for gym check-in system",
    version="1.0.0"
)

# CORS Configuration
origins = os.getenv("CORS_ORIGINS", "http://localhost:4200,http://localhost:4201").split(",")
app.add_middleware(
    CORSMiddleware,
    allow_origins=origins,
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Initialize services
face_detector = FaceDetector()
liveness_detector = LivenessDetector()
face_recognizer = FaceRecognizer()

# Pydantic Models
class HealthResponse(BaseModel):
    status: str
    message: str
    models_loaded: bool

class LivenessRequest(BaseModel):
    frames: List[str]  # Base64 encoded images

class LivenessResponse(BaseModel):
    is_live: bool
    confidence: float
    method: str
    message: str

class RegisterFaceRequest(BaseModel):
    user_id: int
    frames: List[str]  # Base64 encoded images from 3 angles

class RegisterFaceResponse(BaseModel):
    success: bool
    message: str
    user_id: int
    descriptor_length: int
    quality_score: float

class RecognizeFaceRequest(BaseModel):
    frame: str  # Base64 encoded image

class RecognizeFaceResponse(BaseModel):
    success: bool
    user_id: Optional[int]
    full_name: Optional[str]
    confidence: float
    message: str

# API Endpoints

@app.get("/", response_model=HealthResponse)
async def root():
    """Health check endpoint"""
    return {
        "status": "ok",
        "message": "Advanced Face Recognition API is running",
        "models_loaded": face_recognizer.is_loaded()
    }

@app.get("/health", response_model=HealthResponse)
async def health_check():
    """Detailed health check"""
    return {
        "status": "ok",
        "message": "All services operational",
        "models_loaded": face_recognizer.is_loaded()
    }

@app.post("/api/face/verify-liveness", response_model=LivenessResponse)
async def verify_liveness(request: LivenessRequest):
    """
    Verify if the face in the frames is from a live person
    Uses eye blink detection
    """
    try:
        if not request.frames or len(request.frames) < 3:
            raise HTTPException(
                status_code=400,
                detail="At least 3 frames required for liveness detection"
            )
        
        result = await liveness_detector.detect_liveness(request.frames)
        
        return {
            "is_live": result["is_live"],
            "confidence": result["confidence"],
            "method": result["method"],
            "message": result["message"]
        }
    
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Liveness detection failed: {str(e)}")

@app.post("/api/face/register", response_model=RegisterFaceResponse)
async def register_face(request: RegisterFaceRequest):
    """
    Register a face with multi-angle capture
    Expects 3 frames: center, left 45°, right 45°
    """
    try:
        if not request.frames or len(request.frames) != 3:
            raise HTTPException(
                status_code=400,
                detail="Exactly 3 frames required (center, left, right)"
            )
        
        # First, verify liveness
        liveness_result = await liveness_detector.detect_liveness(request.frames)
        if not liveness_result["is_live"]:
            raise HTTPException(
                status_code=400,
                detail=f"Liveness check failed: {liveness_result['message']}"
            )
        
        # Extract face descriptors from all 3 angles
        descriptor, quality_score = await face_recognizer.register_face(
            request.user_id,
            request.frames
        )
        
        return {
            "success": True,
            "message": "Face registered successfully with liveness verification",
            "user_id": request.user_id,
            "descriptor_length": len(descriptor),
            "quality_score": quality_score
        }
    
    except HTTPException:
        raise
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Face registration failed: {str(e)}")

@app.post("/api/face/recognize", response_model=RecognizeFaceResponse)
async def recognize_face(request: RecognizeFaceRequest):
    """
    Recognize a face from a single frame
    Returns user info if match found
    """
    try:
        if not request.frame:
            raise HTTPException(status_code=400, detail="Frame is required")
        
        # Verify liveness first
        liveness_result = await liveness_detector.detect_liveness([request.frame])
        if not liveness_result["is_live"]:
            return {
                "success": False,
                "user_id": None,
                "full_name": None,
                "confidence": 0.0,
                "message": f"Liveness check failed: {liveness_result['message']}"
            }
        
        # Recognize face
        result = await face_recognizer.recognize_face(request.frame)
        
        return {
            "success": result["success"],
            "user_id": result.get("user_id"),
            "full_name": result.get("full_name"),
            "confidence": result["confidence"],
            "message": result["message"]
        }
    
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Face recognition failed: {str(e)}")

@app.delete("/api/face/user/{user_id}")
async def delete_face(user_id: int):
    """Delete face data for a user"""
    try:
        success = await face_recognizer.delete_face(user_id)
        if success:
            return {"success": True, "message": f"Face data deleted for user {user_id}"}
        else:
            raise HTTPException(status_code=404, detail="User not found")
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Delete failed: {str(e)}")

@app.get("/api/face/stats")
async def get_stats():
    """Get system statistics"""
    try:
        stats = await face_recognizer.get_stats()
        return stats
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Failed to get stats: {str(e)}")

# Startup event
@app.on_event("startup")
async def startup_event():
    """Load models on startup"""
    print("🚀 Starting Advanced Face Recognition API...")
    print("📦 Loading AI models...")
    await face_recognizer.load_models()
    print("✅ Models loaded successfully!")
    print(f"🌐 API running on http://{os.getenv('API_HOST', '0.0.0.0')}:{os.getenv('API_PORT', '8000')}")

if __name__ == "__main__":
    uvicorn.run(
        "main:app",
        host=os.getenv("API_HOST", "0.0.0.0"),
        port=int(os.getenv("API_PORT", 8000)),
        reload=os.getenv("DEBUG", "True") == "True"
    )
