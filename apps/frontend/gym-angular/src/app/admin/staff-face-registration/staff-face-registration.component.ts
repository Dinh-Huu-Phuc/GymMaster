import { Component, OnInit, AfterViewInit, OnDestroy, ViewChild, ElementRef, inject, PLATFORM_ID, ChangeDetectorRef } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import * as faceapi from 'face-api.js';

type PoseType = 'STRAIGHT' | 'LEFT' | 'RIGHT';

@Component({
  selector: 'app-staff-face-registration',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './staff-face-registration.component.html',
  styleUrls: ['./staff-face-registration.component.css']
})
export class StaffFaceRegistrationComponent implements OnInit, AfterViewInit, OnDestroy {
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

    console.log('🚀 Staff Face Registration Component Initialized');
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

      await new Promise(resolve => setTimeout(resolve, 200));

      if (this.videoElement && this.videoElement.nativeElement) {
        const video = this.videoElement.nativeElement;
        video.srcObject = this.stream;

        await video.play();
        console.log('▶️ Video playback started');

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

      // Use jsdelivr CDN for face-api.js models
      const MODEL_URL = 'https://cdn.jsdelivr.net/npm/face-api.js@0.22.2/weights';

      console.log('🔄 Loading face-api models from:', MODEL_URL);

      await Promise.race([
        Promise.all([
          faceapi.nets.tinyFaceDetector.loadFromUri(MODEL_URL),
          faceapi.nets.faceLandmark68Net.loadFromUri(MODEL_URL),
          faceapi.nets.faceRecognitionNet.loadFromUri(MODEL_URL)
        ]),
        new Promise((_, reject) =>
          setTimeout(() => reject(new Error('Model loading timeout after 30s')), 30000)
        )
      ]);

      console.log('✅ Face API models loaded successfully');

      if (!faceapi.nets.tinyFaceDetector.isLoaded ||
        !faceapi.nets.faceLandmark68Net.isLoaded ||
        !faceapi.nets.faceRecognitionNet.isLoaded) {
        throw new Error('Models not properly loaded');
      }

      this.modelsLoaded = true;
      console.log('🎯 Starting guided face detection...');

      setTimeout(() => {
        this.startFaceDetection();
      }, 500);

    } catch (error: any) {
      console.error('❌ Error initializing Face API:', error);
      this.updateStatusMessage('Không thể tải AI. Đang thử lại...');

      setTimeout(() => {
        console.log('🔄 Retrying model loading...');
        this.initializeFaceAPI();
      }, 2000);
    }
  }

  private startFaceDetection() {
    if (this.detectionInterval || !this.modelsLoaded) {
      console.warn('⚠️ Cannot start detection');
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

    this.detectionInterval = setInterval(async () => {
      if (!this.cameraReady || !this.modelsLoaded || this.isProcessing || this.showCompletionModal) {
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
          const dims = faceapi.matchDimensions(canvas, video, true);
          const resizedDetection = faceapi.resizeResults(detection, dims);
          const box = resizedDetection.detection.box;

          const headPose = this.calculateHeadPose(detection.landmarks);
          const yaw = headPose.yaw;

          const validation = this.validatePose(yaw, this.currentPose);
          this.isPoseValid = validation.isValid;
          this.validationMessage = validation.message;

          this.cdr.markForCheck();

          const boxColor = validation.isValid ? '#4CAF50' : '#E57373';
          ctx.strokeStyle = boxColor;
          ctx.lineWidth = 4;
          ctx.strokeRect(box.x, box.y, box.width, box.height);

          if (validation.isValid) {
            if (!this.holdStartTime) {
              this.holdStartTime = Date.now();
            }

            this.holdDuration = Date.now() - this.holdStartTime;

            if (this.holdDuration >= this.requiredHoldDuration) {
              await this.captureCurrentPose(detection.descriptor);
            }
          } else {
            this.holdStartTime = null;
            this.holdDuration = 0;
            this.updateStatusMessage(validation.message);
          }

        } else {
          this.isPoseValid = false;
          this.holdStartTime = null;
          this.holdDuration = 0;
          this.updateStatusMessage('👤 Đưa mặt vào khung hình');
        }

      } catch (error) {
        console.error('❌ Detection error:', error);
      }
    }, 100);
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
        if (yaw >= -50 && yaw <= -15) {
          return { isValid: true, message: `✅ Đúng rồi! Giữ nguyên ${remaining}s` };
        } else if (yaw > -15) {
          return { isValid: false, message: '❌ Xoay TRÁI thêm!' };
        } else {
          return { isValid: false, message: '❌ Xoay PHẢI một chút!' };
        }

      case 'RIGHT':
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

    return instructions[pose];
  }

  private updateStatusMessage(message: string) {
    setTimeout(() => {
      this.statusMessage = message;
    }, 0);
  }

  private async captureCurrentPose(descriptor: Float32Array) {
    console.log(`✅ Captured ${this.currentPose} pose`);

    this.capturedDescriptors[this.currentPose] = descriptor;

    this.holdStartTime = null;
    this.holdDuration = 0;

    this.currentStep++;

    if (this.currentStep < 3) {
      this.currentPose = this.poses[this.currentStep];
      this.validationMessage = this.getPoseInstruction(this.currentPose);
      this.cdr.markForCheck();

      this.isProcessing = true;
      setTimeout(() => {
        this.isProcessing = false;
      }, 1000);
    } else {
      console.log('🎉 All 3 poses captured successfully!');

      this.isProcessing = false;
      this.isPoseValid = false;
      this.showCompletionModal = true;

      this.updateStatusMessage('✅ Hoàn thành!');
      this.cdr.detectChanges();
    }
  }

  async confirmRegistration() {
    console.log('🚀 confirmRegistration() called for Staff!');

    this.isRegistering = true;

    try {
      console.log('🧮 Averaging 3 descriptors...');
      const avgDescriptor = this.averageDescriptors([
        this.capturedDescriptors.STRAIGHT!,
        this.capturedDescriptors.LEFT!,
        this.capturedDescriptors.RIGHT!
      ]);

      // Use staff_token for authentication
      const token = localStorage.getItem('staff_token');
      console.log('🔑 Staff token exists:', !!token);
      if (!token) {
        throw new Error('No staff authentication token found');
      }

      const payload = { descriptor: Array.from(avgDescriptor) };
      console.log('📡 Sending to API:', `${this.API_URL}/FaceRecognition/register-staff`);

      const response: any = await this.http.post(
        `${this.API_URL}/FaceRecognition/register-staff`,
        payload,
        { headers: { Authorization: `Bearer ${token}` } }
      ).toPromise();

      console.log('✅ Staff Face ID registered successfully:', response);

      // Redirect back to PT Info page
      console.log('🔄 Navigating back to /admin/pt-info...');
      this.router.navigate(['/admin/pt-info'], {
        state: { reloadFaceId: true }
      });

    } catch (error: any) {
      console.error('❌ Registration error:', error);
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
    this.router.navigate(['/admin/pt-info']);
  }

  private stopCamera() {
    if (this.stream) {
      this.stream.getTracks().forEach(track => track.stop());
      this.stream = null;
    }
    this.cameraReady = false;
  }
}
