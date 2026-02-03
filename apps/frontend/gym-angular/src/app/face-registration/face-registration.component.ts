import { Component, OnInit, AfterViewInit, OnDestroy, ViewChild, ElementRef, inject, PLATFORM_ID, ChangeDetectorRef } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import * as faceapi from 'face-api.js';

type PoseType = 'STRAIGHT' | 'LEFT' | 'RIGHT';

@Component({
  selector: 'app-face-registration',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './face-registration.component.html',
  styleUrls: ['./face-registration.component.css']
})
export class FaceRegistrationComponent implements OnInit, AfterViewInit, OnDestroy {
  @ViewChild('video', { static: false }) videoElement!: ElementRef<HTMLVideoElement>;
  @ViewChild('canvas', { static: false }) canvasElement!: ElementRef<HTMLCanvasElement>;

  private stream: MediaStream | null = null;
  private detectionInterval: any;
  private platformId = inject(PLATFORM_ID);
  private http = inject(HttpClient);
  private router = inject(Router);
  private cdr = inject(ChangeDetectorRef);

  private API_URL = 'http://localhost:5171/api';

  // UI States
  isLoading = false;
  modelsLoaded = false;
  cameraReady = false;
  isProcessing = false;
  statusMessage = '';

  // Guided scanning states
  currentStep = 0; // 0: STRAIGHT, 1: LEFT, 2: RIGHT
  poses: PoseType[] = ['STRAIGHT', 'LEFT', 'RIGHT'];
  currentPose: PoseType = 'STRAIGHT';

  // Timer for 3-second hold
  holdStartTime: number | null = null;
  holdDuration = 0;
  requiredHoldDuration = 3000; // 3 seconds

  // Captured descriptors
  capturedDescriptors: { [key in PoseType]?: Float32Array } = {};

  // Expose for template
  Object = Object;

  // Validation state
  isPoseValid = false;
  validationMessage = '👤 Đưa mặt vào khung hình để bắt đầu';

  // Completion modal
  showCompletionModal = false;
  isRegistering = false;

  // Expose Math for template
  Math = Math;

  // Progress
  get progress(): number {
    return (this.currentStep / 3) * 100;
  }

  get progressText(): string {
    return `${this.currentStep}/3`;
  }

  get holdProgress(): number {
    return Math.min(100, (this.holdDuration / this.requiredHoldDuration) * 100);
  }

  get allPosesCaptured(): boolean {
    return Object.keys(this.capturedDescriptors).length === 3;
  }

  async ngOnInit() {
    if (!isPlatformBrowser(this.platformId)) {
      console.log('⚠️ Not running in browser, skipping initialization');
      return;
    }

    console.log('🚀 Face Registration Component Initialized');
    this.isLoading = false;
  }

  async ngAfterViewInit() {
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    console.log('🔍 ngAfterViewInit - Checking elements...');
    console.log('📹 videoElement exists:', !!this.videoElement);
    console.log('🎨 canvasElement exists:', !!this.canvasElement);

    // Wait longer for view to be fully initialized
    await new Promise(resolve => setTimeout(resolve, 300));

    console.log('🔍 After delay - Checking elements again...');
    console.log('📹 videoElement exists:', !!this.videoElement);
    console.log('🎨 canvasElement exists:', !!this.canvasElement);

    if (this.videoElement && this.canvasElement) {
      await this.startCameraFirst();
    } else {
      console.error('❌ Elements not ready after delay!');
      this.updateStatusMessage('Lỗi: Không thể khởi tạo camera');
    }
  }

  ngOnDestroy() {
    this.stopCamera();
    if (this.detectionInterval) {
      clearInterval(this.detectionInterval);
    }
  }

  private async startCameraFirst() {
    try {
      // Don't show "Đang bật camera..." - just start silently
      console.log('📹 Requesting camera access...');

      // Check if video element exists
      if (!this.videoElement) {
        console.error('❌ Video element not found!');
        this.updateStatusMessage('Lỗi: Không tìm thấy video element');
        return;
      }

      this.stream = await navigator.mediaDevices.getUserMedia({
        video: {
          width: { ideal: 1280 },
          height: { ideal: 720 },
          facingMode: 'user'
        }
      });

      console.log('✅ Camera access granted');

      // Wait for video element to be ready
      await new Promise(resolve => setTimeout(resolve, 200));

      if (this.videoElement && this.videoElement.nativeElement) {
        const video = this.videoElement.nativeElement;
        video.srcObject = this.stream;

        // Wait for video to be ready
        await video.play();
        console.log('▶️ Video playback started');

        // Wait for video metadata to load
        await new Promise<void>((resolve) => {
          if (video.readyState >= 2) {
            resolve();
          } else {
            video.addEventListener('loadedmetadata', () => resolve(), { once: true });
          }
        });

        this.cameraReady = true;
        console.log('✅ Camera ready - Video dimensions:', {
          width: video.videoWidth,
          height: video.videoHeight
        });

        // Load Face API models
        await this.initializeFaceAPI();
      }

    } catch (error) {
      console.error('❌ Camera error:', error);
      this.updateStatusMessage('Không thể truy cập camera. Vui lòng cho phép quyền truy cập.');
    }
  }

  private async initializeFaceAPI() {
    try {
      this.updateStatusMessage('Đang tải AI...');
      console.log('🤖 Starting Face API initialization...');

      // Use the official CDN that works
      const MODEL_URL = 'https://justadudewhohacks.github.io/face-api.js/models';
      
      console.log('🔄 Loading models from:', MODEL_URL);
      
      await Promise.race([
        Promise.all([
          faceapi.nets.tinyFaceDetector.loadFromUri(MODEL_URL),
          faceapi.nets.faceLandmark68Net.loadFromUri(MODEL_URL),
          faceapi.nets.faceRecognitionNet.loadFromUri(MODEL_URL)
        ]),
        new Promise((_, reject) =>
          setTimeout(() => reject(new Error('Timeout after 30s')), 30000)
        )
      ]);

      // Verify models are loaded
      if (faceapi.nets.tinyFaceDetector.isLoaded &&
          faceapi.nets.faceLandmark68Net.isLoaded &&
          faceapi.nets.faceRecognitionNet.isLoaded) {
        console.log('✅ Models loaded successfully from:', MODEL_URL);
        this.modelsLoaded = true;
        console.log('🎯 Starting guided face detection...');

        // Start detection immediately
        setTimeout(() => {
          this.startFaceDetection();
        }, 500);
      } else {
        throw new Error('Models not properly loaded');
      }

    } catch (error: any) {
      console.error('❌ Error initializing Face API:', error);
      this.updateStatusMessage('Không thể tải AI. Vui lòng tải lại trang.');
    }
  }

  private startFaceDetection() {
    if (this.detectionInterval || !this.modelsLoaded) {
      console.warn('⚠️ Cannot start detection:', {
        alreadyRunning: !!this.detectionInterval,
        modelsLoaded: this.modelsLoaded
      });
      return;
    }

    // Check if elements exist
    if (!this.videoElement || !this.videoElement.nativeElement) {
      console.error('❌ Video element not available for detection');
      return;
    }

    if (!this.canvasElement || !this.canvasElement.nativeElement) {
      console.error('❌ Canvas element not available for detection');
      return;
    }

    const video = this.videoElement.nativeElement;
    const canvas = this.canvasElement.nativeElement;

    canvas.width = video.videoWidth;
    canvas.height = video.videoHeight;

    console.log('✅ Face detection started - guided mode');
    console.log('📹 Video dimensions:', { width: video.videoWidth, height: video.videoHeight });
    console.log('🎯 Current pose:', this.currentPose);

    let detectionCount = 0;
    let faceFoundCount = 0;

    this.detectionInterval = setInterval(async () => {
      detectionCount++;

      if (!this.cameraReady || !this.modelsLoaded || this.isProcessing || this.showCompletionModal) {
        if (detectionCount % 50 === 0) { // Log every 5 seconds
          console.log('⏸️ Detection paused:', {
            cameraReady: this.cameraReady,
            modelsLoaded: this.modelsLoaded,
            isProcessing: this.isProcessing,
            showCompletionModal: this.showCompletionModal
          });
        }
        return;
      }

      try {
        const detection = await faceapi
          .detectSingleFace(video, new faceapi.TinyFaceDetectorOptions())
          .withFaceLandmarks()
          .withFaceDescriptor();

        const ctx = canvas.getContext('2d');
        if (ctx) {
          ctx.clearRect(0, 0, canvas.width, canvas.height);
        }

        if (detection && ctx) {
          faceFoundCount++;

          if (faceFoundCount % 10 === 0) { // Log every 1 second when face is found
            console.log(`👤 Face detected (${faceFoundCount} times)`);
          }

          const dims = faceapi.matchDimensions(canvas, video, true);
          const resizedDetection = faceapi.resizeResults(detection, dims);
          const box = resizedDetection.detection.box;

          // Calculate head pose
          const headPose = this.calculateHeadPose(detection.landmarks);
          const yaw = headPose.yaw;

          // Log pose angle every 10 detections
          if (faceFoundCount % 10 === 0) {
            console.log(`📐 Yaw angle: ${yaw.toFixed(1)}° (Required: ${this.currentPose})`);
          }

          // Validate pose
          const validation = this.validatePose(yaw, this.currentPose);
          this.isPoseValid = validation.isValid;

          // Update validation message and log it
          const oldMessage = this.validationMessage;
          this.validationMessage = validation.message;

          // Force Angular to check for changes
          this.cdr.markForCheck();

          if (oldMessage !== this.validationMessage) {
            console.log(`🔄 validationMessage updated: "${oldMessage}" → "${this.validationMessage}"`);
          }

          // Log validation result when it changes
          if (faceFoundCount % 10 === 0) {
            console.log(`${validation.isValid ? '✅' : '❌'} Pose validation:`, validation.message);
            console.log(`📝 Current validationMessage property:`, this.validationMessage);
          }

          // Draw box with color based on validation
          const boxColor = validation.isValid ? '#4CAF50' : '#E57373'; // Green or Red
          ctx.strokeStyle = boxColor;
          ctx.lineWidth = 4;
          ctx.strokeRect(box.x, box.y, box.width, box.height);

          // Update status message
          if (validation.isValid) {
            // Start or continue timer
            if (!this.holdStartTime) {
              this.holdStartTime = Date.now();
              console.log('⏱️ Timer started for', this.currentPose);
            }

            this.holdDuration = Date.now() - this.holdStartTime;

            // Log progress every 500ms
            if (Math.floor(this.holdDuration / 500) !== Math.floor((this.holdDuration - 100) / 500)) {
              console.log(`⏱️ Hold progress: ${(this.holdDuration / 1000).toFixed(1)}s / 3s`);
            }

            // Check if held for 3 seconds
            if (this.holdDuration >= this.requiredHoldDuration) {
              console.log('✅ 3 seconds completed! Capturing pose:', this.currentPose);
              await this.captureCurrentPose(detection.descriptor);
            }
          } else {
            // Reset timer
            if (this.holdStartTime !== null) {
              console.log('❌ Timer reset - pose invalid');
            }
            this.holdStartTime = null;
            this.holdDuration = 0;
            this.updateStatusMessage(validation.message);
          }

        } else {
          // No face detected
          if (detectionCount % 50 === 0) { // Log every 5 seconds
            console.log('❌ No face detected');
          }
          this.isPoseValid = false;
          this.holdStartTime = null;
          this.holdDuration = 0;
          this.updateStatusMessage('👤 Đưa mặt vào khung hình');
        }

      } catch (error) {
        console.error('❌ Detection error:', error);
      }
    }, 100); // Check every 100ms for smooth progress
  }

  private calculateHeadPose(landmarks: any): { yaw: number } {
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

    return { yaw };
  }

  private validatePose(yaw: number, requiredPose: PoseType): { isValid: boolean; message: string } {
    const remaining = Math.ceil((this.requiredHoldDuration - this.holdDuration) / 1000);

    switch (requiredPose) {
      case 'STRAIGHT':
        if (Math.abs(yaw) <= 15) {
          return { isValid: true, message: `✅ Đúng rồi! Giữ nguyên ${remaining}s` };
        } else if (yaw < -15) {
          return { isValid: false, message: '❌ Xoay PHẢI lại!' };
        } else {
          return { isValid: false, message: '❌ Xoay TRÁI lại!' };
        }

      case 'LEFT':
        // Relaxed: -50° to -15° (was -45 to -25)
        if (yaw >= -50 && yaw <= -15) {
          return { isValid: true, message: `✅ Đúng rồi! Giữ nguyên ${remaining}s` };
        } else if (yaw > -15) {
          return { isValid: false, message: '❌ Xoay TRÁI thêm!' };
        } else {
          return { isValid: false, message: '❌ Xoay PHẢI một chút!' };
        }

      case 'RIGHT':
        // Relaxed: +15° to +50° (was +25 to +45)
        if (yaw >= 15 && yaw <= 50) {
          return { isValid: true, message: `✅ Đúng rồi! Giữ nguyên ${remaining}s` };
        } else if (yaw < 15) {
          return { isValid: false, message: '❌ Xoay PHẢI thêm!' };
        } else {
          return { isValid: false, message: '❌ Xoay TRÁI một chút!' };
        }

      default:
        return { isValid: false, message: '❌ Lỗi không xác định' };
    }
  }

  getPoseInstruction(pose: PoseType): string {
    const instructions = {
      'STRAIGHT': '👤 Chuẩn bị mặt trước, nhìn thẳng vào camera và giữ nguyên',
      'LEFT': '⬅️ Xoay mặt sang TRÁI và giữ nguyên',
      'RIGHT': '➡️ Xoay mặt sang PHẢI và giữ nguyên'
    };

    const instruction = instructions[pose];
    console.log(`📝 getPoseInstruction(${pose}) returning: "${instruction}"`);
    return instruction;
  }

  private updateStatusMessage(message: string) {
    setTimeout(() => {
      this.statusMessage = message;
    }, 0);
  }

  private async captureCurrentPose(descriptor: Float32Array) {
    console.log(`✅ Captured ${this.currentPose} pose - Descriptor length: ${descriptor.length}`);

    // Save descriptor
    this.capturedDescriptors[this.currentPose] = descriptor;
    console.log(`💾 Saved descriptor for ${this.currentPose}`);
    console.log(`📊 Total captured: ${Object.keys(this.capturedDescriptors).length}/3`);

    // Reset timer
    this.holdStartTime = null;
    this.holdDuration = 0;

    // Move to next pose
    this.currentStep++;
    console.log(`📈 currentStep is now: ${this.currentStep}`);

    if (this.currentStep < 3) {
      this.currentPose = this.poses[this.currentStep];
      console.log(`➡️ Moving to next pose: ${this.currentPose} (Step ${this.currentStep + 1}/3)`);

      // Set validation message immediately for new pose
      this.validationMessage = this.getPoseInstruction(this.currentPose);

      // Force Angular to update tab highlighting and message
      this.cdr.markForCheck();

      // Brief pause before next pose
      this.isProcessing = true;
      setTimeout(() => {
        this.isProcessing = false;
        console.log(`▶️ Ready for ${this.currentPose} pose`);
      }, 1000);
    } else {
      // All poses captured - show completion modal
      console.log('🎉 All 3 poses captured successfully!');
      console.log('🔄 Setting showCompletionModal to TRUE');

      // Stop processing and show modal
      this.isProcessing = false;
      this.isPoseValid = false;
      this.showCompletionModal = true;

      console.log('✅ showCompletionModal is now:', this.showCompletionModal);
      this.updateStatusMessage('✅ Hoàn thành!');
      console.log('👀 Modal should be visible now!');

      // CRITICAL: Force Angular change detection NOW
      console.log('🔄 Forcing change detection...');
      this.cdr.detectChanges();
      console.log('✅ detectChanges() called! Modal must render!');
    }
  }

  async confirmRegistration() {
    console.log('🚀 confirmRegistration() called!');
    console.log('📋 Current state:', {
      showCompletionModal: this.showCompletionModal,
      isRegistering: this.isRegistering,
      capturedDescriptors: Object.keys(this.capturedDescriptors)
    });

    this.isRegistering = true;
    console.log('📤 Starting Face ID registration...');

    try {
      // Average the 3 descriptors for better accuracy
      console.log('🧮 Averaging 3 descriptors...');
      const avgDescriptor = this.averageDescriptors([
        this.capturedDescriptors.STRAIGHT!,
        this.capturedDescriptors.LEFT!,
        this.capturedDescriptors.RIGHT!
      ]);
      console.log('✅ Averaged descriptor length:', avgDescriptor.length);

      // Check which token is available - staff_token or gym_token
      const staffToken = localStorage.getItem('staff_token');
      const gymToken = localStorage.getItem('gym_token');

      let token: string;
      let apiEndpoint: string;
      let redirectPath: string;

      if (staffToken) {
        // Staff registration - use client endpoint (works for both)
        token = staffToken;
        apiEndpoint = `${this.API_URL}/FaceRecognition/register`;
        redirectPath = '/profile';
        console.log('🔑 Using staff_token with client endpoint');
      } else if (gymToken) {
        // Client registration
        token = gymToken;
        apiEndpoint = `${this.API_URL}/FaceRecognition/register`;
        redirectPath = '/profile';
        console.log('🔑 Using gym_token for Client registration');
      } else {
        throw new Error('No authentication token found');
      }

      const payload = { descriptor: Array.from(avgDescriptor) };
      console.log('📡 Sending to API:', apiEndpoint);
      console.log('📦 Payload descriptor length:', payload.descriptor.length);

      const response: any = await this.http.post(
        apiEndpoint,
        payload,
        { headers: { Authorization: `Bearer ${token}` } }
      ).toPromise();

      console.log('✅ Backend response:', response);
      console.log('✅ Face ID registered successfully:', response);

      // Redirect to appropriate page
      console.log('🔄 Navigating to', redirectPath);
      this.router.navigate([redirectPath], {
        state: { reloadFaceId: true }
      });

    } catch (error: any) {
      console.error('❌ Registration error:', error);
      console.error('Error details:', {
        status: error.status,
        statusText: error.statusText,
        message: error.message,
        error: error.error
      });
      this.updateStatusMessage('❌ Lỗi khi đăng ký Face ID. Thử lại!');
      this.isRegistering = false;
      this.showCompletionModal = false;
    }
  }

  private averageDescriptors(descriptors: Float32Array[]): Float32Array {
    const avg = new Float32Array(128);
    for (let i = 0; i < 128; i++) {
      let sum = 0;
      for (const desc of descriptors) {
        sum += desc[i];
      }
      avg[i] = sum / descriptors.length;
    }
    return avg;
  }

  skipRegistration() {
    this.router.navigate(['/profile']);
  }

  private stopCamera() {
    if (this.stream) {
      this.stream.getTracks().forEach(track => track.stop());
      this.stream = null;
    }
    this.cameraReady = false;
  }
}
