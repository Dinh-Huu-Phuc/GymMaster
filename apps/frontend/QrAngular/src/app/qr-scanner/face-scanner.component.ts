import { Component, OnInit, OnDestroy, ViewChild, ElementRef, inject, PLATFORM_ID } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpClientModule } from '@angular/common/http';
import * as faceapi from 'face-api.js';

interface User {
  userId: number;
  fullName: string;
  membershipId: string;
  membershipType: string;
  avatarUrl: string | null;
  descriptor: number[];
}

interface Staff {
  staffId: number;
  fullName: string;
  role: string;
  avatarUrl: string | null;
  descriptor: number[];
}

@Component({
  selector: 'app-face-scanner',
  standalone: true,
  imports: [CommonModule, HttpClientModule],
  templateUrl: './face-scanner.component.html',
  styleUrls: ['./face-scanner.component.css']
})
export class FaceScannerComponent implements OnInit, OnDestroy {
  @ViewChild('video') videoElement!: ElementRef<HTMLVideoElement>;
  @ViewChild('canvas') canvasElement!: ElementRef<HTMLCanvasElement>;

  private stream: MediaStream | null = null;
  private detectionInterval: any;
  
  isLoading = true;
  isScanning = false;
  modelsLoaded = false;
  cameraReady = false;
  isProcessing = false;
  
  scannedUser: any = null;
  errorMessage = '';
  statusMessage = 'Đang khởi tạo...';
  lastDetectionInfo = '';
  scanProgress = 0;
  holdProgress = 0; // Progress for hold bar (0-100%)
  
  // Multi-angle verification - BALANCED: Front + 1 side angle
  anglesDetected: Set<string> = new Set(); // Track detected angles (made public for template)
  readonly REQUIRED_ANGLES = 2; // BALANCED: Need 2 angles (front + either left or right)
  consecutiveCorrectFrames = 0; // Made public for template
  private readonly REQUIRED_FRAMES_PER_ANGLE = 2; // FAST: 2 frames * 0.5s = 1 second
  currentBestMatch: { userId: number; distance: number; fullName: string } | null = null; // Made public for template
  private lastCheckInTime = 0;
  private readonly CHECK_IN_COOLDOWN = 2000; // FASTER: 2 seconds cooldown (was 3)
  
  // Track failed match attempts after angles captured
  private failedMatchAttempts = 0;
  private readonly MAX_FAILED_ATTEMPTS = 4; // 4 frames * 0.5s = 2 seconds of no match
  
  // Track which angles have been captured - BALANCED: Center + one side
  capturedAngles: { [key: string]: boolean } = {
    'center': false,
    'side': false  // Either left or right
  };
  
  // Current instruction for user
  currentInstruction = '';
  currentAngleNeeded = '';
  angleIcon = '';
  
  registeredFaces: User[] = [];
  registeredStaff: Staff[] = [];
  isStaffMode: boolean = false; // Toggle between User and Staff mode
  private API_URL = 'http://localhost:5171/api';
  private platformId = inject(PLATFORM_ID);
  
  // Auto-reset countdown
  autoResetCountdown: number = 3;

  constructor(private http: HttpClient) {}

  async ngOnInit() {
    // Only run in browser, not on server
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    // Check URL to determine mode (optional - can be set via toggle button)
    const currentUrl = window.location.href;
    if (currentUrl.includes('staff-scanner') || currentUrl.includes('staff-face')) {
      this.isStaffMode = true;
      console.log('🔧 Staff mode enabled from URL');
    }

    // ✅ Hide loading spinner immediately - show camera UI right away
    this.isLoading = false;
    
    // Start camera FIRST (instant), then load models in background
    await this.startCameraFirst();
  }

  ngOnDestroy() {
    this.stopCamera();
    if (this.detectionInterval) {
      clearInterval(this.detectionInterval);
    }
  }

  private async startCameraFirst() {
    try {
      this.statusMessage = 'Đang bật camera...';
      
      this.stream = await navigator.mediaDevices.getUserMedia({
        video: {
          width: { ideal: 1280 },
          height: { ideal: 720 },
          facingMode: 'user'
        }
      });

      // Show camera immediately
      setTimeout(() => {
        if (this.videoElement) {
          const video = this.videoElement.nativeElement;
          video.srcObject = this.stream;
          video.play();

          video.addEventListener('loadeddata', () => {
            this.cameraReady = true;
            this.statusMessage = 'Camera đã sẵn sàng! Đang tải AI models...';
            console.log('✅ Camera ready');
            
            // Now load AI models in background
            this.initializeFaceAPI();
          });
        }
      }, 100);

    } catch (error) {
      console.error('❌ Camera error:', error);
      this.errorMessage = 'Không thể truy cập camera. Vui lòng cho phép quyền truy cập camera.';
    }
  }

  private async initializeFaceAPI() {
    try {
      this.statusMessage = 'Camera đã sẵn sàng! Đang tải AI models...';
      
      // Load models from CDN
      const MODEL_URL = 'https://cdn.jsdelivr.net/npm/@vladmandic/face-api/model';
      
      console.log('🔄 Loading face-api models from:', MODEL_URL);
      
      // Add timeout to prevent infinite loading (30 seconds)
      const loadModelsWithTimeout = Promise.race([
        Promise.all([
          faceapi.nets.tinyFaceDetector.loadFromUri(MODEL_URL),
          faceapi.nets.faceLandmark68Net.loadFromUri(MODEL_URL),
          faceapi.nets.faceRecognitionNet.loadFromUri(MODEL_URL)
        ]),
        new Promise((_, reject) => 
          setTimeout(() => reject(new Error('Model loading timeout')), 30000)
        )
      ]);

      await loadModelsWithTimeout;

      this.modelsLoaded = true;
      this.statusMessage = 'AI models đã sẵn sàng!';
      console.log('✅ Face API models loaded');

      // Load registered faces from backend
      await this.loadRegisteredFaces();

      // Start face detection
      this.startFaceDetection();
      
    } catch (error: any) {
      console.error('❌ Error initializing Face API:', error);
      
      if (error.message === 'Model loading timeout') {
        this.errorMessage = 'Tải AI models quá lâu. Camera vẫn hoạt động nhưng không thể detect face.';
      } else {
        this.errorMessage = 'Không thể tải AI models. Camera vẫn hoạt động nhưng không thể detect face.';
      }
    }
  }

  private async loadRegisteredFaces() {
    try {
      this.statusMessage = 'Đang tải dữ liệu khuôn mặt...';
      
      if (this.isStaffMode) {
        // Load Staff faces
        const response: any = await this.http.get(`${this.API_URL}/FaceRecognition/staff-faces`).toPromise();
        this.registeredStaff = response.faces || [];
        console.log(`✅ Loaded ${this.registeredStaff.length} registered staff faces`);
        this.statusMessage = `Đã tải ${this.registeredStaff.length} khuôn mặt staff`;
      } else {
        // Load User faces
        const response: any = await this.http.get(`${this.API_URL}/FaceRecognition/faces`).toPromise();
        this.registeredFaces = response.faces || [];
        console.log(`✅ Loaded ${this.registeredFaces.length} registered user faces`);
        this.statusMessage = `Đã tải ${this.registeredFaces.length} khuôn mặt`;
      }
      
    } catch (error: any) {
      console.error('❌ Error loading faces:', error);
      
      // Don't show error - just continue with empty faces
      this.registeredFaces = [];
      this.registeredStaff = [];
      this.statusMessage = this.isStaffMode ? 'Chưa có staff nào được đăng ký' : 'Chưa có khuôn mặt nào được đăng ký';
      
      // Log detailed error for debugging
      if (error.status === 404) {
        console.warn('⚠️ API endpoint not found. Check if backend is running and FaceRecognitionController is registered.');
      } else if (error.status === 405) {
        console.warn('⚠️ Method Not Allowed. Using GET endpoint.');
      }
    }
  }

  private async startCamera() {
    try {
      this.statusMessage = 'Đang bật camera...';
      
      this.stream = await navigator.mediaDevices.getUserMedia({
        video: {
          width: { ideal: 1280 },
          height: { ideal: 720 },
          facingMode: 'user'
        }
      });

      // Wait for video element to be ready
      setTimeout(() => {
        if (this.videoElement) {
          const video = this.videoElement.nativeElement;
          video.srcObject = this.stream;
          video.play();

          video.addEventListener('loadeddata', () => {
            this.cameraReady = true;
            this.isLoading = false;
            this.isScanning = true;
            this.statusMessage = 'Nhìn vào camera để check-in';
            console.log('✅ Camera ready');
            
            // Start face detection
            this.startFaceDetection();
          });
        }
      }, 100);

    } catch (error) {
      console.error('❌ Camera error:', error);
      this.errorMessage = 'Không thể truy cập camera. Vui lòng cho phép quyền truy cập camera.';
      this.isLoading = false;
    }
  }

  private startFaceDetection() {
    // Don't start if already running or models not loaded
    if (this.detectionInterval || !this.modelsLoaded) {
      console.log('⚠️ Detection not started: interval exists or models not loaded');
      return;
    }

    const video = this.videoElement.nativeElement;
    const canvas = this.canvasElement.nativeElement;
    
    // Match canvas size to video
    canvas.width = video.videoWidth;
    canvas.height = video.videoHeight;

    this.isScanning = true;
    this.updateInstructionForNextAngle();
    console.log('✅ Face detection started - continuous mode');

    // Detect faces every 500ms
    this.detectionInterval = setInterval(async () => {
      if (!this.isScanning || !this.cameraReady || !this.modelsLoaded || this.isProcessing) return;

      try {
        // Detect face with landmarks and descriptor
        const detection = await faceapi
          .detectSingleFace(video, new faceapi.TinyFaceDetectorOptions())
          .withFaceLandmarks()
          .withFaceDescriptor();

        // Clear canvas
        const ctx = canvas.getContext('2d');
        if (ctx) {
          ctx.clearRect(0, 0, canvas.width, canvas.height);
        }

        if (detection) {
          // Check if face is within circular frame
          const dims = faceapi.matchDimensions(canvas, video, true);
          const resizedDetection = faceapi.resizeResults(detection, dims);
          const box = resizedDetection.detection.box;
          
          // Calculate face center
          const faceCenterX = box.x + box.width / 2;
          const faceCenterY = box.y + box.height / 2;
          
          // Calculate canvas center (where the circular frame is)
          const canvasCenterX = canvas.width / 2;
          const canvasCenterY = canvas.height / 2;
          
          // Calculate distance from face center to canvas center
          const distance = Math.sqrt(
            Math.pow(faceCenterX - canvasCenterX, 2) + 
            Math.pow(faceCenterY - canvasCenterY, 2)
          );
          
          // Circular frame radius (250px in the actual display, scaled to canvas)
          const frameRadius = 250 * (canvas.width / video.offsetWidth);
          
          // Check if face is within the circular frame
          const isWithinFrame = distance < frameRadius * 0.8; // 80% of radius for better UX
          
          if (ctx) {
            if (isWithinFrame) {
              // Face is in frame - proceed with angle detection
              const headPose = this.calculateHeadPose(detection.landmarks);
              const angleCategory = this.categorizeAngle(headPose.yaw);
              
              // Draw box color based on angles collected
              const boxColor = this.anglesDetected.size >= this.REQUIRED_ANGLES ? '#00ff00' : '#ffaa00';
              this.drawDetectionBox(ctx, box, boxColor);
              this.drawAngleInfo(ctx, headPose, angleCategory);
              
              // Match with registered faces
              await this.matchFaceWithAngles(detection.descriptor, angleCategory);
            } else {
              // Face detected but NOT in frame
              this.drawDetectionBox(ctx, box, '#E57373'); // Soft red box
              this.statusMessage = '❌ Đưa mặt vào trong khung tròn!';
              this.consecutiveCorrectFrames = 0;
              this.currentBestMatch = null;
              this.anglesDetected.clear();
            }
          }
        } else {
          // No face detected - just wait silently
          this.consecutiveCorrectFrames = 0;
          this.currentBestMatch = null;
          this.anglesDetected.clear();
          this.statusMessage = '👤 Đưa mặt vào khung tròn...';
        }

      } catch (error) {
        console.error('Detection error:', error);
      }
    }, 500);
  }

  private calculateHeadPose(landmarks: any): { yaw: number, pitch: number, roll: number } {
    const positions = landmarks.positions;
    
    const noseTip = positions[30];
    const leftEye = positions[36];
    const rightEye = positions[45];
    const leftMouth = positions[48];
    const rightMouth = positions[54];
    
    const eyeCenter = {
      x: (leftEye.x + rightEye.x) / 2,
      y: (leftEye.y + rightEye.y) / 2
    };
    
    const mouthCenter = {
      x: (leftMouth.x + rightMouth.x) / 2,
      y: (leftMouth.y + rightMouth.y) / 2
    };
    
    const faceCenter = {
      x: (eyeCenter.x + mouthCenter.x) / 2,
      y: (eyeCenter.y + mouthCenter.y) / 2
    };
    
    const noseOffset = noseTip.x - faceCenter.x;
    const faceWidth = Math.abs(rightEye.x - leftEye.x);
    const yaw = (noseOffset / faceWidth) * 90;
    
    const eyeMouthDistance = Math.abs(eyeCenter.y - mouthCenter.y);
    const noseEyeDistance = Math.abs(noseTip.y - eyeCenter.y);
    const pitch = ((noseEyeDistance / eyeMouthDistance) - 0.5) * 60;
    
    const eyeAngle = Math.atan2(rightEye.y - leftEye.y, rightEye.x - leftEye.x);
    const roll = eyeAngle * (180 / Math.PI);
    
    return { yaw, pitch, roll };
  }

  private categorizeAngle(yaw: number): string {
    // Match the same thresholds as registration
    if (Math.abs(yaw) <= 15) return 'center'; // STRAIGHT: -15° to +15°
    if (yaw < -15 && yaw >= -45) return 'left'; // LEFT: -45° to -15° (FIXED: was -45 to -25)
    if (yaw > 15 && yaw <= 45) return 'right'; // RIGHT: +15° to +45° (FIXED: was 25 to 45)
    return 'unknown';
  }

  private drawDetectionBox(ctx: CanvasRenderingContext2D, box: any, color: string) {
    const { x, y, width, height } = box;
    ctx.strokeStyle = color;
    ctx.lineWidth = 3;
    ctx.strokeRect(x, y, width, height);
  }

  private drawAngleInfo(ctx: CanvasRenderingContext2D, pose: { yaw: number, pitch: number }, angleCategory: string) {
    ctx.fillStyle = '#00ff00';
    ctx.font = 'bold 16px Arial';
    ctx.fillText(`Yaw: ${pose.yaw.toFixed(1)}° (${angleCategory})`, 10, 30);
    ctx.fillText(`Góc đã quét: ${this.anglesDetected.size}/${this.REQUIRED_ANGLES}`, 10, 55);
    
    // Show collected angles with checkmarks
    const angleStatus = [
      `THẲNG: ${this.capturedAngles['center'] ? '✓' : '✗'}`,
      `TRÁI: ${this.capturedAngles['left'] ? '✓' : '✗'}`,
      `PHẢI: ${this.capturedAngles['right'] ? '✓' : '✗'}`
    ].join(' | ');
    ctx.fillText(angleStatus, 10, 80);
    
    // Show progress if matching
    if (this.currentBestMatch) {
      ctx.fillText(`Đang khớp: ${this.consecutiveCorrectFrames}/${this.REQUIRED_FRAMES_PER_ANGLE}`, 10, 105);
    }
  }

  private async matchFaceWithAngles(descriptor: Float32Array, angleCategory: string) {
    const facesDatabase = this.isStaffMode ? this.registeredStaff : this.registeredFaces;
    
    if (facesDatabase.length === 0) {
      this.statusMessage = this.isStaffMode ? '❌ Chưa có staff nào được đăng ký' : '❌ Chưa có khuôn mặt nào được đăng ký';
      this.lastDetectionInfo = '❌ Database trống';
      return;
    }

    // Prevent multiple processing
    if (this.isProcessing) {
      return;
    }

    // Check cooldown
    const now = Date.now();
    if (now - this.lastCheckInTime < this.CHECK_IN_COOLDOWN) {
      const remaining = Math.ceil((this.CHECK_IN_COOLDOWN - (now - this.lastCheckInTime)) / 1000);
      this.statusMessage = `⏰ Vui lòng đợi ${remaining}s...`;
      return;
    }

    // BALANCED: Track center + one side angle (left OR right)
    if (angleCategory === 'center' && !this.capturedAngles['center']) {
      this.anglesDetected.add('center');
      this.capturedAngles['center'] = true;
      console.log(`✅ Captured center angle (${this.anglesDetected.size}/${this.REQUIRED_ANGLES})`);
      this.updateInstructionForNextAngle();
    } else if ((angleCategory === 'left' || angleCategory === 'right') && !this.capturedAngles['side']) {
      this.anglesDetected.add(angleCategory);
      this.capturedAngles['side'] = true;
      console.log(`✅ Captured ${angleCategory} angle (${this.anglesDetected.size}/${this.REQUIRED_ANGLES})`);
      this.updateInstructionForNextAngle();
    }

    // ⚠️ ONLY DO FACE MATCHING AFTER 2 ANGLES ARE CAPTURED
    if (this.anglesDetected.size < this.REQUIRED_ANGLES) {
      // Still collecting angles - don't match yet
      this.consecutiveCorrectFrames = 0;
      this.currentBestMatch = null;
      return;
    }

    // ✅ 2 ANGLES CAPTURED - NOW START FACE MATCHING
    // Find best match
    let bestMatch: any | null = null;
    let bestDistance = 1.0;

    for (const face of facesDatabase) {
      const distance = faceapi.euclideanDistance(descriptor, face.descriptor);
      
      if (distance < bestDistance) {
        bestDistance = distance;
        bestMatch = face;
      }
    }
    
    // Update UI with detection info
    if (bestMatch) {
      this.lastDetectionInfo = `${bestMatch.fullName}: ${bestDistance.toFixed(3)} ${bestDistance < 0.5 ? '✅' : '❌'}`;
    }

    // Threshold: 0.5 (stricter matching)
    if (bestMatch && bestDistance < 0.5) {
      // Reset failed attempts counter on successful match
      this.failedMatchAttempts = 0;
      
      // Get the ID field based on mode
      const matchId = this.isStaffMode ? (bestMatch as Staff).staffId : (bestMatch as User).userId;
      const currentMatchId = this.currentBestMatch ? this.currentBestMatch.userId : null;
      
      // Check if same person across frames
      if (this.currentBestMatch && currentMatchId === matchId) {
        this.consecutiveCorrectFrames++;
        
        const progress = Math.min(100, (this.consecutiveCorrectFrames / this.REQUIRED_FRAMES_PER_ANGLE) * 100);
        this.holdProgress = progress; // Update hold progress bar
        this.statusMessage = `✅ Đang xác thực ${bestMatch.fullName}... ${progress.toFixed(0)}%`;
        
        // FAST: Need only 2 consecutive frames (1 second)
        if (this.consecutiveCorrectFrames >= this.REQUIRED_FRAMES_PER_ANGLE) {
          console.log(`✅ Match confirmed: ${bestMatch.fullName} with 2 angles`);
          
          // Start processing
          this.isProcessing = true;
          this.statusMessage = `🎯 Đang check-in ${bestMatch.fullName}...`;
          
          // Animate progress bar
          await this.animateProgress();
          
          // Check-in
          await this.checkIn(bestMatch);
        }
      } else {
        // New person detected, reset counter
        this.consecutiveCorrectFrames = 1;
        this.holdProgress = (1 / this.REQUIRED_FRAMES_PER_ANGLE) * 100;
        this.currentBestMatch = {
          userId: matchId, // Store the ID (works for both User and Staff)
          distance: bestDistance,
          fullName: bestMatch.fullName
        };
        this.statusMessage = `👤 Phát hiện ${bestMatch.fullName}... Giữ nguyên`;
      }
    } else {
      // No match or distance too high - increment failed attempts
      this.failedMatchAttempts++;
      this.consecutiveCorrectFrames = 0;
      this.holdProgress = 0;
      this.currentBestMatch = null;
      
      // Check if we've failed too many times after capturing angles
      if (this.failedMatchAttempts >= this.MAX_FAILED_ATTEMPTS) {
        console.log(`❌ Failed to match after ${this.failedMatchAttempts} attempts`);
        
        // Show failure message
        this.statusMessage = '❌ Quét thất bại, vui lòng thử lại';
        
        // 🎤 Voice notification: "Quét thất bại"
        this.speakVietnamese('Quét thất bại, vui lòng thử lại');
        
        // Reset after 2 seconds
        setTimeout(() => {
          console.log('🔄 Resetting after failed match...');
          this.anglesDetected.clear();
          this.capturedAngles = {
            'center': false,
            'side': false
          };
          this.failedMatchAttempts = 0;
          this.consecutiveCorrectFrames = 0;
          this.holdProgress = 0;
          this.currentBestMatch = null;
          this.updateInstructionForNextAngle();
        }, 2000);
      } else {
        this.statusMessage = '👤 Không nhận diện được, vui lòng giữ nguyên...';
      }
    }
  }

  // Helper method to update instruction based on missing angles - BALANCED
  private updateInstructionForNextAngle() {
    if (!this.capturedAngles['center']) {
      this.currentInstruction = 'Nhìn thẳng vào camera';
      this.currentAngleNeeded = 'center';
      this.angleIcon = '👤';
      this.statusMessage = `${this.angleIcon} ${this.currentInstruction} (${this.anglesDetected.size}/${this.REQUIRED_ANGLES})`;
    } else if (!this.capturedAngles['side']) {
      this.currentInstruction = 'Xoay mặt sang trái HOẶC phải';
      this.currentAngleNeeded = 'side';
      this.angleIcon = '↔️';
      this.statusMessage = `${this.angleIcon} ${this.currentInstruction} (${this.anglesDetected.size}/${this.REQUIRED_ANGLES})`;
    } else {
      this.currentInstruction = 'Giữ nguyên để xác thực';
      this.currentAngleNeeded = 'verifying';
      this.angleIcon = '✅';
      this.statusMessage = `✅ Đã quét đủ 2 góc (${this.anglesDetected.size}/${this.REQUIRED_ANGLES})`;
    }
  }

  private async animateProgress(): Promise<void> {
    return new Promise<void>((resolve) => {
      this.scanProgress = 0;
      const interval = setInterval(() => {
        this.scanProgress += 10;
        if (this.scanProgress >= 100) {
          clearInterval(interval);
          resolve();
        }
      }, 50); // 500ms total
    });
  }

  private async checkIn(person: User | Staff) {
    // Temporarily stop scanning during check-in
    this.isScanning = false;
    this.isProcessing = true;
    this.statusMessage = `Đang check-in ${person.fullName}...`;

    try {
      let response: any;
      
      if (this.isStaffMode) {
        // Staff check-in
        const staff = person as Staff;
        response = await this.http.post(`${this.API_URL}/FaceRecognition/staff-checkin`, {
          staffId: staff.staffId
        }).toPromise();
        
        console.log('✅ Staff check-in successful:', response);
        
        // Update last check-in time for cooldown
        this.lastCheckInTime = Date.now();
        
        // 🎤 Voice notification: "Quét thành công, xin mời vào [Tên PT]"
        this.speakVietnamese(`Quét thành công, xin mời vào ${staff.fullName}`);
        
        // Show success message briefly (1 second only)
        this.statusMessage = `✅ Check-in thành công: ${staff.fullName}`;
      } else {
        // User check-in
        const user = person as User;
        response = await this.http.post(`${this.API_URL}/FaceRecognition/checkin`, {
          userId: user.userId
        }).toPromise();
        
        console.log('✅ Check-in successful:', response);
        
        // Update last check-in time for cooldown
        this.lastCheckInTime = Date.now();
        
        // 🎤 Voice notification: "Quét thành công, xin mời vào [Tên user]"
        this.speakVietnamese(`Quét thành công, xin mời vào ${person.fullName}`);
        
        // Show success message briefly (1 second only)
        this.statusMessage = `✅ Check-in thành công: ${person.fullName}`;
      }
      
      // ✅ TIẾP TỤC QUÉT NHANH sau 1 giây (không dừng camera)
      setTimeout(() => {
        console.log('🔄 Ready for next person...');
        this.isProcessing = false;
        this.isScanning = true;
        this.anglesDetected.clear();
        this.capturedAngles = {
          'center': false,
          'side': false
        };
        this.consecutiveCorrectFrames = 0;
        this.holdProgress = 0;
        this.currentBestMatch = null;
        this.failedMatchAttempts = 0; // Reset failed attempts
        this.updateInstructionForNextAngle();
      }, 1000); // FASTER: 1 second instead of 2

    } catch (error: any) {
      console.error('❌ Check-in error:', error);
      
      // 🎤 Voice notification: "Check-in thất bại"
      this.speakVietnamese('Check-in thất bại, vui lòng thử lại');
      
      // Show error message briefly (1 second only)
      this.statusMessage = `❌ Check-in thất bại: ${error.error?.message || 'Lỗi không xác định'}`;
      
      // ✅ TIẾP TỤC QUÉT NHANH sau 1 giây (không dừng camera)
      setTimeout(() => {
        console.log('🔄 Ready for next person after error...');
        this.isProcessing = false;
        this.isScanning = true;
        this.anglesDetected.clear();
        this.capturedAngles = {
          'center': false,
          'side': false
        };
        this.consecutiveCorrectFrames = 0;
        this.holdProgress = 0;
        this.currentBestMatch = null;
        this.failedMatchAttempts = 0; // Reset failed attempts
        this.updateInstructionForNextAngle();
      }, 1000); // FASTER: 1 second instead of 2
    }
  }

  private speakVietnamese(text: string) {
    if (!isPlatformBrowser(this.platformId)) return;
    
    try {
      // Check if browser supports Speech Synthesis
      if ('speechSynthesis' in window) {
        // Cancel any ongoing speech
        window.speechSynthesis.cancel();
        
        const utterance = new SpeechSynthesisUtterance(text);
        
        // ⚠️ IMPORTANT: Voices need to be loaded first
        const speakWithVoice = () => {
          const voices = window.speechSynthesis.getVoices();
          
          // Try to find Vietnamese voice
          const vietnameseVoice = voices.find(voice => 
            voice.lang.includes('vi-VN') || 
            voice.lang.includes('vi_VN') ||
            voice.name.toLowerCase().includes('vietnam')
          );
          
          if (vietnameseVoice) {
            utterance.voice = vietnameseVoice;
            console.log('🎤 Using Vietnamese voice:', vietnameseVoice.name);
          } else {
            console.log('⚠️ No Vietnamese voice found. Available voices:', voices.map(v => `${v.name} (${v.lang})`).join(', '));
            console.log('💡 Tip: Install Vietnamese voice in Windows Settings → Time & Language → Speech');
          }
          
          utterance.lang = 'vi-VN';
          utterance.rate = 0.9; // Slightly slower for better clarity
          utterance.pitch = 1.0; // Normal pitch
          utterance.volume = 1.0; // Full volume
          
          console.log('🎤 Speaking:', text);
          window.speechSynthesis.speak(utterance);
        };
        
        // Check if voices are already loaded
        const voices = window.speechSynthesis.getVoices();
        if (voices.length > 0) {
          speakWithVoice();
        } else {
          // Wait for voices to load
          window.speechSynthesis.onvoiceschanged = () => {
            speakWithVoice();
          };
        }
      } else {
        console.warn('⚠️ Speech Synthesis not supported in this browser');
      }
    } catch (error) {
      console.error('❌ Speech error:', error);
    }
  }

  resetScanner() {
    this.scannedUser = null;
    this.errorMessage = '';
    this.isScanning = true;
    this.isProcessing = false;
    this.scanProgress = 0;
    this.holdProgress = 0;
    this.autoResetCountdown = 3;
    
    // Reset angle tracking - BALANCED: 2 angles
    this.anglesDetected.clear();
    this.capturedAngles = {
      'center': false,
      'side': false
    };
    this.consecutiveCorrectFrames = 0;
    this.holdProgress = 0;
    this.currentBestMatch = null;
    this.failedMatchAttempts = 0; // Reset failed attempts
    
    // Update instruction for first angle
    this.updateInstructionForNextAngle();
    
    // Restart face detection if not already running
    if (!this.detectionInterval) {
      this.startFaceDetection();
    }
  }

  private stopCamera() {
    if (this.stream) {
      this.stream.getTracks().forEach(track => track.stop());
      this.stream = null;
    }
    this.cameraReady = false;
  }

  // Manual reload
  async reloadFaces() {
    this.statusMessage = 'Đang tải lại...';
    await this.loadRegisteredFaces();
    this.statusMessage = this.isStaffMode ? 'Nhìn vào camera để check-in (Staff)' : 'Nhìn vào camera để check-in';
  }

  // Toggle between User and Staff mode
  toggleMode() {
    this.isStaffMode = !this.isStaffMode;
    console.log(`🔧 Mode switched to: ${this.isStaffMode ? 'Staff' : 'User'}`);
    
    // Reset scanner state
    this.resetScanner();
    
    // Reload faces for new mode
    this.reloadFaces();
  }
}
