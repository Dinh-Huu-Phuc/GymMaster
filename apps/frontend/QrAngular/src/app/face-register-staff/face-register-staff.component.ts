import { Component, OnInit, ViewChild, ElementRef, PLATFORM_ID, inject } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpClientModule } from '@angular/common/http';

interface StaffRegistration {
  staffId: number;
  fullName: string;
  username: string;
}

@Component({
  selector: 'app-face-register-staff',
  standalone: true,
  imports: [CommonModule, HttpClientModule],
  templateUrl: './face-register-staff.component.html',
  styleUrls: ['./face-register-staff.component.css']
})
export class FaceRegisterStaffComponent implements OnInit {
  @ViewChild('videoElement') videoElement!: ElementRef<HTMLVideoElement>;
  @ViewChild('canvasElement') canvasElement!: ElementRef<HTMLCanvasElement>;

  staffInfo: StaffRegistration | null = null;
  stream: MediaStream | null = null;
  isCapturing = false;
  capturedImages: string[] = [];
  currentStep = 1;
  totalSteps = 3;
  message = '';
  isProcessing = false;
  isSuccess = false;

  private API_URL = 'http://localhost:5171/api';
  private FACE_API_URL = 'http://localhost:8000';
  private platformId = inject(PLATFORM_ID);

  stepInstructions = [
    '📸 Bước 1: Nhìn thẳng vào camera',
    '📸 Bước 2: Quay mặt sang trái',
    '📸 Bước 3: Quay mặt sang phải'
  ];

  constructor(private http: HttpClient) {}

  async ngOnInit() {
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    // Get staff info from sessionStorage
    const staffData = sessionStorage.getItem('staff_registration');
    if (staffData) {
      this.staffInfo = JSON.parse(staffData);
      console.log('Staff info loaded:', this.staffInfo);
    } else {
      this.message = '❌ Không tìm thấy thông tin Staff. Vui lòng quay lại trang PT Info.';
      return;
    }

    await this.startCamera();
  }

  async startCamera() {
    try {
      this.stream = await navigator.mediaDevices.getUserMedia({
        video: {
          width: { ideal: 1280 },
          height: { ideal: 720 },
          facingMode: 'user'
        }
      });

      if (this.videoElement) {
        this.videoElement.nativeElement.srcObject = this.stream;
      }

      this.message = this.stepInstructions[0];
    } catch (error) {
      console.error('Error accessing camera:', error);
      this.message = '❌ Không thể truy cập camera. Vui lòng cho phép quyền truy cập camera.';
    }
  }

  async captureImage() {
    if (this.isCapturing || !this.videoElement || !this.canvasElement) {
      return;
    }

    this.isCapturing = true;
    const video = this.videoElement.nativeElement;
    const canvas = this.canvasElement.nativeElement;
    const context = canvas.getContext('2d');

    if (!context) {
      this.isCapturing = false;
      return;
    }

    // Set canvas size to match video
    canvas.width = video.videoWidth;
    canvas.height = video.videoHeight;

    // Draw video frame to canvas
    context.drawImage(video, 0, 0, canvas.width, canvas.height);

    // Convert to base64
    const imageData = canvas.toDataURL('image/jpeg', 0.9);
    this.capturedImages.push(imageData);

    console.log(`Captured image ${this.currentStep}/${this.totalSteps}`);

    // Move to next step
    if (this.currentStep < this.totalSteps) {
      this.currentStep++;
      this.message = this.stepInstructions[this.currentStep - 1];
      
      // Wait 2 seconds before allowing next capture
      setTimeout(() => {
        this.isCapturing = false;
      }, 2000);
    } else {
      // All images captured, process registration
      this.message = '✅ Đã chụp đủ 3 ảnh! Đang xử lý...';
      await this.registerFaceID();
    }
  }

  async registerFaceID() {
    if (!this.staffInfo || this.capturedImages.length !== 3) {
      return;
    }

    this.isProcessing = true;
    this.message = '⏳ Đang đăng ký Face ID...';

    try {
      // Step 1: Extract face descriptors from all 3 images
      const descriptors: number[][] = [];

      for (let i = 0; i < this.capturedImages.length; i++) {
        const base64Image = this.capturedImages[i].split(',')[1];
        
        const extractResponse: any = await this.http.post(
          `${this.FACE_API_URL}/extract-descriptor`,
          { image: base64Image }
        ).toPromise();

        if (extractResponse.descriptor) {
          descriptors.push(extractResponse.descriptor);
        } else {
          throw new Error(`Không thể trích xuất descriptor từ ảnh ${i + 1}`);
        }
      }

      console.log('Extracted descriptors:', descriptors.length);

      // Step 2: Average the descriptors
      const avgDescriptor = this.averageDescriptors(descriptors);

      // Step 3: Save to backend
      const token = localStorage.getItem('staff_token');
      if (!token) {
        throw new Error('Không tìm thấy token. Vui lòng đăng nhập lại.');
      }

      const saveResponse: any = await this.http.post(
        `${this.API_URL}/FaceRecognition/register-staff`,
        {
          staffId: this.staffInfo.staffId,
          faceDescriptor: avgDescriptor
        },
        {
          headers: {
            'Authorization': `Bearer ${token}`
          }
        }
      ).toPromise();

      console.log('Registration response:', saveResponse);

      this.isSuccess = true;
      this.message = `✅ Đăng ký Face ID thành công cho ${this.staffInfo.fullName}!`;
      
      // Stop camera
      this.stopCamera();

      // Redirect back to PT Info after 3 seconds
      setTimeout(() => {
        window.location.href = 'http://localhost:4200/admin/pt-info';
      }, 3000);

    } catch (error: any) {
      console.error('Error registering Face ID:', error);
      this.message = `❌ Lỗi: ${error.error?.message || error.message || 'Không thể đăng ký Face ID'}`;
      this.isProcessing = false;
    }
  }

  averageDescriptors(descriptors: number[][]): number[] {
    const numDescriptors = descriptors.length;
    const descriptorLength = descriptors[0].length;
    const avgDescriptor: number[] = new Array(descriptorLength).fill(0);

    for (let i = 0; i < descriptorLength; i++) {
      let sum = 0;
      for (let j = 0; j < numDescriptors; j++) {
        sum += descriptors[j][i];
      }
      avgDescriptor[i] = sum / numDescriptors;
    }

    return avgDescriptor;
  }

  stopCamera() {
    if (this.stream) {
      this.stream.getTracks().forEach(track => track.stop());
      this.stream = null;
    }
  }

  reset() {
    this.capturedImages = [];
    this.currentStep = 1;
    this.isCapturing = false;
    this.isProcessing = false;
    this.isSuccess = false;
    this.message = this.stepInstructions[0];
  }

  cancel() {
    this.stopCamera();
    window.location.href = 'http://localhost:4200/admin/pt-info';
  }

  ngOnDestroy() {
    this.stopCamera();
  }
}
