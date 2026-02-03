import { Component, OnInit, OnDestroy, ViewChild, ElementRef, PLATFORM_ID, Inject, ChangeDetectorRef, NgZone } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import jsQR from 'jsqr';

interface Member {
  id: string;
  fullName: string;
  email: string;
  phone: string;
  membershipType: string;
  startDate: string;
  endDate: string;
  status: 'active' | 'expired' | 'suspended';
  avatarUrl?: string | null;
}

interface CheckInRecord {
  id: string;
  memberId: string;
  memberName: string;
  membershipType: string;
  checkInTime: string;
  status: 'success' | 'denied';
  reason?: string;
  avatarUrl?: string | null;
}

interface ScanResult {
  success: boolean;
  member?: Member;
  message: string;
}

@Component({
  selector: 'app-qr-scanner',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './qr-scanner.component.html',
  styleUrls: ['./qr-scanner.component.css']
})
export class QrScannerComponent implements OnInit, OnDestroy {
  @ViewChild('video', { static: false }) videoElement!: ElementRef<HTMLVideoElement>;
  @ViewChild('canvas', { static: false }) canvasElement!: ElementRef<HTMLCanvasElement>;
  
  isScanning = false;
  scanResult: ScanResult | null = null;
  checkInRecords: CheckInRecord[] = [];
  manualMemberId = '';
  
  // Stats
  todayCheckIns = 0;
  successfulCheckIns = 0;
  deniedCheckIns = 0;

  // Camera
  private stream: MediaStream | null = null;
  private animationFrame: number | null = null;
  private canvasContext: CanvasRenderingContext2D | null = null;

  // Audio
  private successAudio: HTMLAudioElement | null = null;
  private errorAudio: HTMLAudioElement | null = null;

  // Platform check
  private isBrowser: boolean;
  private apiUrl = 'http://localhost:5171/api';

  constructor(
    @Inject(PLATFORM_ID) private platformId: Object,
    private cdr: ChangeDetectorRef,
    private ngZone: NgZone,
    private http: HttpClient
  ) {
    this.isBrowser = isPlatformBrowser(this.platformId);
  }

  ngOnInit(): void {
    if (this.isBrowser) {
      this.loadCheckInHistory();
      this.calculateStats();
      this.initAudio();
      this.loadVoices();
    }
  }

  ngOnDestroy(): void {
    this.stopScanning();
  }

  initAudio(): void {
    if (this.isBrowser) {
      // Create audio elements for success/error sounds
      this.successAudio = new Audio();
      this.errorAudio = new Audio();
    }
  }

  loadVoices(): void {
    if (this.isBrowser && 'speechSynthesis' in window) {
      // Load voices (they may not be available immediately)
      let voices = window.speechSynthesis.getVoices();
      
      if (voices.length === 0) {
        // Voices not loaded yet, wait for them
        window.speechSynthesis.onvoiceschanged = () => {
          voices = window.speechSynthesis.getVoices();
          console.log('Voices loaded:', voices.length);
          console.log('Vietnamese voices:', voices.filter(v => v.lang.includes('vi')));
        };
      } else {
        console.log('Voices already loaded:', voices.length);
        console.log('Vietnamese voices:', voices.filter(v => v.lang.includes('vi')));
      }
    }
  }

  startScanning(): void {
    if (!this.isBrowser) {
      return;
    }

    this.isScanning = true;
    this.scanResult = null;
    
    // Request camera access
    if (navigator.mediaDevices && navigator.mediaDevices.getUserMedia) {
      navigator.mediaDevices.getUserMedia({ 
        video: { facingMode: 'environment' } // Use back camera on mobile
      })
      .then((stream) => {
        this.stream = stream;
        
        // Wait for view to be ready
        setTimeout(() => {
          if (this.videoElement && this.videoElement.nativeElement) {
            const video = this.videoElement.nativeElement;
            video.srcObject = stream;
            video.setAttribute('playsinline', 'true'); // iOS support
            video.play();
            
            // Start scanning
            requestAnimationFrame(() => this.tick());
          }
        }, 100);
      })
      .catch((err) => {
        console.error('Camera error:', err);
        this.showError('Không thể truy cập camera. Vui lòng cho phép quyền camera.');
        this.isScanning = false;
      });
    } else {
      this.showError('Trình duyệt không hỗ trợ camera.');
      this.isScanning = false;
    }
  }

  stopScanning(): void {
    this.isScanning = false;
    
    // Stop camera stream
    if (this.stream) {
      this.stream.getTracks().forEach(track => track.stop());
      this.stream = null;
    }
    
    // Cancel animation frame
    if (this.animationFrame) {
      cancelAnimationFrame(this.animationFrame);
      this.animationFrame = null;
    }
  }

  private tick(): void {
    if (!this.isScanning) {
      return;
    }

    const video = this.videoElement?.nativeElement;
    const canvas = this.canvasElement?.nativeElement;

    if (video && canvas && video.readyState === video.HAVE_ENOUGH_DATA) {
      // Set canvas size to match video
      canvas.height = video.videoHeight;
      canvas.width = video.videoWidth;

      // Get canvas context
      if (!this.canvasContext) {
        this.canvasContext = canvas.getContext('2d', { willReadFrequently: true });
      }

      if (this.canvasContext) {
        // Draw video frame to canvas
        this.canvasContext.drawImage(video, 0, 0, canvas.width, canvas.height);
        
        // Get image data
        const imageData = this.canvasContext.getImageData(0, 0, canvas.width, canvas.height);
        
        // Try to decode QR code
        const code = jsQR(imageData.data, imageData.width, imageData.height, {
          inversionAttempts: 'dontInvert',
        });

        if (code && code.data) {
          // QR code detected!
          console.log('QR Code detected:', code.data);
          this.handleQRCode(code.data);
          return; // Stop scanning
        }
      }
    }

    // Continue scanning
    this.animationFrame = requestAnimationFrame(() => this.tick());
  }

  private async handleQRCode(qrData: string): Promise<void> {
    console.log('=== QR CODE SCANNED ===');
    console.log('Raw data length:', qrData.length);
    
    try {
      const data = JSON.parse(qrData);
      console.log('Parsed data keys:', Object.keys(data));
      
      // Kiểm tra xem có thông tin hội viên không
      const memberId = data.memberId || data.membershipId || data.id;
      const userId = data.userId;
      const fullName = data.fullName || data.name;
      
      console.log('Extracted - memberId:', memberId, 'userId:', userId, 'fullName:', fullName);
      
      if (memberId) {
        console.log('✓ Valid member QR code detected');
        
        // Fetch member info from API to get latest data
        try {
          const memberInfo: any = await this.http.get(`${this.apiUrl}/Auth/profile/membership/${memberId}`).toPromise();
          
          console.log('API Response:', memberInfo);
          
          // Determine status based on end date, not just API status string
          let memberStatus: 'active' | 'expired' | 'suspended' = 'active';
          
          // Check if explicitly suspended
          if (memberInfo.status?.toLowerCase() === 'suspended') {
            memberStatus = 'suspended';
          } else {
            // Check expiration date
            const endDate = new Date(memberInfo.membershipEndDate || data.endDate);
            endDate.setHours(23, 59, 59, 999);
            const today = new Date();
            today.setHours(0, 0, 0, 0);
            
            if (endDate < today) {
              memberStatus = 'expired';
            } else {
              memberStatus = 'active';
            }
          }
          
          console.log('Calculated status:', memberStatus, 'API status:', memberInfo.status);
          
          const member: Member = {
            id: memberInfo.membershipId || memberId,
            fullName: memberInfo.fullName || fullName,
            email: memberInfo.email || data.email || '',
            phone: memberInfo.phone || data.phone || '',
            membershipType: memberInfo.membershipType || data.membershipType || 'STARTER',
            startDate: memberInfo.membershipStartDate || data.startDate || new Date().toISOString().split('T')[0],
            endDate: memberInfo.membershipEndDate || data.endDate || new Date(Date.now() + 30*24*60*60*1000).toISOString().split('T')[0],
            status: memberStatus,
            avatarUrl: memberInfo.avatarUrl ? `${this.apiUrl.replace('/api', '')}${memberInfo.avatarUrl}` : null // Get avatar from backend
          };
          
          console.log('Member object created from API:', member);
          this.processCheckIn(member);
        } catch (apiError) {
          console.log('API fetch failed, using QR data:', apiError);
          // Fallback to QR data if API fails
          const member: Member = {
            id: memberId,
            fullName: fullName,
            email: data.email || '',
            phone: data.phone || '',
            membershipType: data.membershipType || 'STARTER',
            startDate: data.startDate || new Date().toISOString().split('T')[0],
            endDate: data.endDate || new Date(Date.now() + 30*24*60*60*1000).toISOString().split('T')[0],
            status: 'active',
            avatarUrl: null // No avatar when API fails
          };
          
          console.log('Member object created from QR:', member);
          this.processCheckIn(member);
        }
      } else {
        console.log('✗ Missing required fields - memberId:', memberId);
        console.log('Full data:', data);
        this.showError('Mã QR thiếu thông tin hội viên');
      }
    } catch (e) {
      console.error('✗ Error parsing QR code:', e);
      this.showError('Mã QR không hợp lệ');
    }
    
    // Don't stop scanning - continue immediately
  }

  private showSuccessMessage(data: any): void {
    this.scanResult = {
      success: true,
      member: {
        id: data.memberId,
        fullName: data.fullName,
        email: data.email,
        phone: data.phone,
        membershipType: data.membershipType,
        startDate: data.startDate,
        endDate: data.endDate,
        status: 'active'
      },
      message: `Chào mừng ${data.fullName}! Quét mã thành công 🎉\nThẻ hạn: ${data.endDate}`
    };

    this.playSuccessSound();
  }

  resetScanner(): void {
    this.scanResult = null;
    this.isScanning = false;
  }

  checkManualId(): void {
    if (!this.manualMemberId.trim()) {
      return;
    }

    const member = this.getMemberById(this.manualMemberId.trim());
    if (!member) {
      this.showError('Không tìm thấy hội viên với ID: ' + this.manualMemberId);
      return;
    }

    this.processCheckIn(member);
    this.manualMemberId = '';
  }

  processCheckIn(member: Member): void {
    console.log('processCheckIn called for:', member);
    const checkResult = this.checkMembershipStatus(member);
    console.log('Check result:', checkResult);
    
    if (checkResult.allowed) {
      console.log('Entry allowed');
      this.allowEntry(member);
    } else {
      console.log('Entry denied:', checkResult.reason);
      this.denyEntry(member, checkResult.reason || 'Không xác định');
    }
  }

  getMemberById(memberId: string): Member | null {
    if (!this.isBrowser) {
      return null;
    }
    // Get from gym-angular localStorage
    const members = JSON.parse(localStorage.getItem('gym_members') || '[]');
    return members.find((m: Member) => m.id === memberId) || null;
  }

  checkMembershipStatus(member: Member): { allowed: boolean; reason?: string } {
    if (member.status === 'suspended') {
      return { allowed: false, reason: 'Thẻ đã bị tạm ngưng' };
    }

    // Parse end date and set to end of day (23:59:59)
    const endDate = new Date(member.endDate);
    endDate.setHours(23, 59, 59, 999);
    
    // Get today at start of day (00:00:00)
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    
    console.log('=== MEMBERSHIP CHECK ===');
    console.log('Member:', member.fullName);
    console.log('End Date String:', member.endDate);
    console.log('End Date Parsed:', endDate.toISOString());
    console.log('Today:', today.toISOString());
    console.log('Status:', member.status);
    console.log('Comparison: endDate >= today?', endDate >= today);
    
    // Check if membership is expired
    if (endDate < today || member.status === 'expired') {
      console.log('❌ DENIED: Membership expired');
      return { allowed: false, reason: 'Thẻ đã hết hạn' };
    }

    console.log('✅ ALLOWED: Membership valid');
    return { allowed: true };
  }

  allowEntry(member: Member): void {
    console.log('allowEntry called');
    
    // Run inside Angular zone to ensure change detection
    this.ngZone.run(() => {
      const record: CheckInRecord = {
        id: 'CI' + Date.now(),
        memberId: member.id,
        memberName: member.fullName,
        membershipType: member.membershipType,
        checkInTime: new Date().toISOString(),
        status: 'success',
        avatarUrl: member.avatarUrl
      };

      console.log('Saving check-in record:', record);
      
      // Save to localStorage first
      this.saveCheckInRecord(record);
      
      // Add to array immediately at the beginning
      this.checkInRecords.unshift(record);
      
      // Update stats immediately
      this.successfulCheckIns++;
      this.todayCheckIns++;
      
      console.log('✅ Check-in successful for:', member.fullName);
      console.log('📊 Updated stats - Success:', this.successfulCheckIns, 'Denied:', this.deniedCheckIns);
      console.log('📋 History count:', this.checkInRecords.length);
      console.log('📋 First 3 records:', this.checkInRecords.slice(0, 3).map(r => r.memberName));
      
      // Force change detection
      this.cdr.markForCheck();
      this.cdr.detectChanges();
    });
    
    // Play success beep
    this.playSuccessSound();
    
    // Speak welcome message
    setTimeout(() => {
      this.speakMessage(`Chào mừng ${member.fullName}, quét mã thành công`);
    }, 600);
    
    // Continue scanning immediately (don't stop camera)
    setTimeout(() => {
      // Just restart the scanning loop without stopping camera
      if (this.isScanning) {
        requestAnimationFrame(() => this.tick());
      }
    }, 1500);
  }

  denyEntry(member: Member, reason: string): void {
    console.log('denyEntry called with reason:', reason);
    
    // Run inside Angular zone to ensure change detection
    this.ngZone.run(() => {
      const record: CheckInRecord = {
        id: 'CI' + Date.now(),
        memberId: member.id,
        memberName: member.fullName,
        membershipType: member.membershipType,
        checkInTime: new Date().toISOString(),
        status: 'denied',
        reason: reason,
        avatarUrl: member.avatarUrl
      };

      console.log('Saving denied check-in record:', record);
      
      // Save to localStorage first
      this.saveCheckInRecord(record);
      
      // Add to array immediately at the beginning
      this.checkInRecords.unshift(record);
      
      // Update stats immediately
      this.deniedCheckIns++;
      this.todayCheckIns++;
      
      console.log('❌ Check-in denied for:', member.fullName, 'Reason:', reason);
      console.log('📊 Updated stats - Success:', this.successfulCheckIns, 'Denied:', this.deniedCheckIns);
      console.log('📋 History count:', this.checkInRecords.length);
      console.log('📋 First 3 records:', this.checkInRecords.slice(0, 3).map(r => r.memberName));
      
      // Force change detection
      this.cdr.markForCheck();
      this.cdr.detectChanges();
    });
    
    // Play error beep
    this.playErrorSound();
    
    // Speak denial message
    setTimeout(() => {
      this.speakMessage(`${member.fullName}, ${reason}`);
    }, 600);
    
    // Continue scanning immediately (don't stop camera)
    setTimeout(() => {
      // Just restart the scanning loop without stopping camera
      if (this.isScanning) {
        requestAnimationFrame(() => this.tick());
      }
    }, 1500);
  }

  showError(message: string): void {
    // Don't show popup - just play sound and speak
    console.log('❌ Error:', message);
    
    // Play error beep
    this.playErrorSound();
    
    // Speak error message
    setTimeout(() => {
      this.speakMessage('Quét mã thất bại, vui lòng kiểm tra lại');
    }, 600);

    // Continue scanning immediately (don't stop camera)
    setTimeout(() => {
      // Just restart the scanning loop without stopping camera
      if (this.isScanning) {
        requestAnimationFrame(() => this.tick());
      }
    }, 1500);
  }

  loadCheckInHistory(): void {
    if (!this.isBrowser) {
      return;
    }
    const stored = localStorage.getItem('gym_checkins');
    if (stored) {
      const allRecords = JSON.parse(stored);
      const today = new Date().toISOString().split('T')[0];
      this.checkInRecords = allRecords.filter((r: CheckInRecord) => 
        r.checkInTime.startsWith(today)
      );
    }
  }

  saveCheckInRecord(record: CheckInRecord): void {
    if (!this.isBrowser) {
      return;
    }
    const stored = localStorage.getItem('gym_checkins');
    const allRecords = stored ? JSON.parse(stored) : [];
    allRecords.unshift(record);
    
    // Keep only last 1000 records
    if (allRecords.length > 1000) {
      allRecords.splice(1000);
    }
    
    localStorage.setItem('gym_checkins', JSON.stringify(allRecords));
  }

  calculateStats(): void {
    this.todayCheckIns = this.checkInRecords.length;
    this.successfulCheckIns = this.checkInRecords.filter(r => r.status === 'success').length;
    this.deniedCheckIns = this.checkInRecords.filter(r => r.status === 'denied').length;
  }

  formatTime(isoString: string): string {
    const date = new Date(isoString);
    return date.toLocaleTimeString('vi-VN', { 
      hour: '2-digit', 
      minute: '2-digit' 
    });
  }

  playSuccessSound(): void {
    if (!this.isBrowser) {
      return;
    }
    try {
      // Play success beep - 3 beeps
      const audioContext = new (window.AudioContext || (window as any).webkitAudioContext)();
      
      // First beep
      const osc1 = audioContext.createOscillator();
      const gain1 = audioContext.createGain();
      osc1.connect(gain1);
      gain1.connect(audioContext.destination);
      osc1.frequency.value = 800;
      osc1.type = 'sine';
      gain1.gain.setValueAtTime(0.3, audioContext.currentTime);
      gain1.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.1);
      osc1.start(audioContext.currentTime);
      osc1.stop(audioContext.currentTime + 0.1);
      
      // Second beep
      const osc2 = audioContext.createOscillator();
      const gain2 = audioContext.createGain();
      osc2.connect(gain2);
      gain2.connect(audioContext.destination);
      osc2.frequency.value = 1000;
      osc2.type = 'sine';
      gain2.gain.setValueAtTime(0.3, audioContext.currentTime + 0.15);
      gain2.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.25);
      osc2.start(audioContext.currentTime + 0.15);
      osc2.stop(audioContext.currentTime + 0.25);
      
      // Third beep
      const osc3 = audioContext.createOscillator();
      const gain3 = audioContext.createGain();
      osc3.connect(gain3);
      gain3.connect(audioContext.destination);
      osc3.frequency.value = 1200;
      osc3.type = 'sine';
      gain3.gain.setValueAtTime(0.3, audioContext.currentTime + 0.3);
      gain3.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.5);
      osc3.start(audioContext.currentTime + 0.3);
      osc3.stop(audioContext.currentTime + 0.5);
      
      console.log('Success sound played');
    } catch (e) {
      console.error('Error playing success sound:', e);
    }
  }

  playErrorSound(): void {
    if (!this.isBrowser) {
      return;
    }
    try {
      // Play error beep - 2 low beeps
      const audioContext = new (window.AudioContext || (window as any).webkitAudioContext)();
      
      // First beep
      const osc1 = audioContext.createOscillator();
      const gain1 = audioContext.createGain();
      osc1.connect(gain1);
      gain1.connect(audioContext.destination);
      osc1.frequency.value = 200;
      osc1.type = 'sawtooth';
      gain1.gain.setValueAtTime(0.3, audioContext.currentTime);
      gain1.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.2);
      osc1.start(audioContext.currentTime);
      osc1.stop(audioContext.currentTime + 0.2);
      
      // Second beep
      const osc2 = audioContext.createOscillator();
      const gain2 = audioContext.createGain();
      osc2.connect(gain2);
      gain2.connect(audioContext.destination);
      osc2.frequency.value = 150;
      osc2.type = 'sawtooth';
      gain2.gain.setValueAtTime(0.3, audioContext.currentTime + 0.25);
      gain2.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.5);
      osc2.start(audioContext.currentTime + 0.25);
      osc2.stop(audioContext.currentTime + 0.5);
      
      console.log('Error sound played');
    } catch (e) {
      console.error('Error playing error sound:', e);
    }
  }

  speakMessage(message: string): void {
    if (!this.isBrowser) {
      return;
    }
    try {
      // Use Web Speech API for text-to-speech
      if ('speechSynthesis' in window) {
        // Cancel any ongoing speech
        window.speechSynthesis.cancel();
        
        // Wait a bit for voices to load
        setTimeout(() => {
          const utterance = new SpeechSynthesisUtterance(message);
          utterance.rate = 0.9; // Slightly slower for clarity
          utterance.pitch = 1.0; // Normal pitch
          utterance.volume = 1.0; // Full volume
          
          // Get all available voices
          const voices = window.speechSynthesis.getVoices();
          console.log('Total voices available:', voices.length);
          
          // Find Vietnamese voices
          const vietnameseVoices = voices.filter(v => 
            v.lang.includes('vi-VN') || v.lang.includes('vi')
          );
          console.log('Vietnamese voices found:', vietnameseVoices.map(v => v.name));
          
          // Priority: Google tiếng Việt > Microsoft Linh > any Vietnamese
          let selectedVoice = vietnameseVoices.find(v => v.name.includes('Google')) ||
                             vietnameseVoices.find(v => v.name.includes('Microsoft')) ||
                             vietnameseVoices[0];
          
          if (selectedVoice) {
            utterance.voice = selectedVoice;
            utterance.lang = selectedVoice.lang;
            console.log('✓ Using voice:', selectedVoice.name, '(' + selectedVoice.lang + ')');
          } else {
            utterance.lang = 'vi-VN';
            console.log('⚠ No Vietnamese voice found, using default vi-VN');
          }
          
          window.speechSynthesis.speak(utterance);
          console.log('🔊 Speaking:', message);
        }, 100);
      } else {
        console.log('Speech synthesis not supported');
      }
    } catch (e) {
      console.error('Error speaking message:', e);
    }
  }
}
