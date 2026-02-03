import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth';

@Component({
  selector: 'app-registration-success',
  imports: [CommonModule, RouterModule],
  templateUrl: './registration-success.html',
  styleUrl: './registration-success.css',
})
export class RegistrationSuccess implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private authService = inject(AuthService);

  memberName = 'Thành viên mới';
  memberEmail = 'example@gmail.com';
  memberId = 'GM-2024-001';
  selectedPlan = 'ELITE PRO';
  startDate = '';
  endDate = '';
  currentYear = new Date().getFullYear();
  paymentStatus: 'success' | 'pending' | 'failed' = 'pending';
  paymentMethod = '';

  ngOnInit(): void {
    // Get query parameters
    this.route.queryParams.subscribe(params => {
      this.memberName = params['name'] || 'Thành viên mới';
      this.selectedPlan = this.getPlanName(params['plan'] || 'elite');
      
      // Check payment callback
      if (params['resultCode'] !== undefined || params['vnp_ResponseCode'] !== undefined) {
        this.processPaymentCallback(params);
      } else {
        // No payment params - assume direct registration (cash/free)
        this.paymentStatus = 'success';
      }
    });

    // Set dates
    const today = new Date();
    const nextYear = new Date(today.getFullYear() + 1, today.getMonth(), today.getDate());
    
    this.startDate = today.toLocaleDateString('vi-VN');
    this.endDate = nextYear.toLocaleDateString('vi-VN');

    // Generate member ID
    this.memberId = this.generateMemberId();

    // Get current user info if available
    const currentUser = this.authService.getCurrentUser();
    if (currentUser) {
      this.memberEmail = currentUser.email || 'example@gmail.com';
      this.memberId = currentUser.membershipId || this.memberId;
    }

    // Create confetti effect
    setTimeout(() => this.createConfetti(), 500);

    // Auto redirect after 30 seconds
    setTimeout(() => {
      if (confirm('Bạn có muốn chuyển đến Dashboard không?')) {
        this.router.navigate(['/member/dashboard']);
      }
    }, 30000);
  }

  private getPlanName(planId: string): string {
    const plans: { [key: string]: string } = {
      'starter': 'STARTER',
      'elite': 'ELITE PRO',
      'royal': 'ROYAL VIP'
    };
    return plans[planId] || 'ELITE PRO';
  }

  private processPaymentCallback(params: any): void {
    // MoMo callback
    if (params['resultCode'] !== undefined) {
      this.paymentMethod = params['paymentMethod'] || 'momo';
      if (params['resultCode'] === '0') {
        this.paymentStatus = 'success';
      } else {
        this.paymentStatus = 'failed';
      }
    }
    
    // VNPay callback
    if (params['vnp_ResponseCode'] !== undefined) {
      this.paymentMethod = params['paymentMethod'] || 'vnpay';
      if (params['vnp_ResponseCode'] === '00') {
        this.paymentStatus = 'success';
      } else {
        this.paymentStatus = 'failed';
      }
    }
  }

  private generateMemberId(): string {
    const year = new Date().getFullYear();
    const randomNum = Math.floor(Math.random() * 9999).toString().padStart(4, '0');
    return `GM-${year}-${randomNum}`;
  }

  private createConfetti(): void {
    const colors = ['#ccff00', '#00f0ff', '#ff0055'];
    for (let i = 0; i < 50; i++) {
      const confetti = document.createElement('div');
      confetti.style.cssText = `
        position: fixed;
        width: 10px;
        height: 10px;
        background: ${colors[Math.floor(Math.random() * colors.length)]};
        top: -10px;
        left: ${Math.random() * 100}vw;
        z-index: 9999;
        pointer-events: none;
        animation: confettiFall ${2 + Math.random() * 3}s linear forwards;
      `;
      document.body.appendChild(confetti);
      
      setTimeout(() => {
        confetti.remove();
      }, 5000);
    }
  }

  goToDashboard(): void {
    this.router.navigate(['/member/dashboard']);
  }

  goToPTBooking(): void {
    this.router.navigate(['/pt-booking']);
  }

  goToLogin(): void {
    this.router.navigate(['/auth/login']);
  }

  goToFaceRegistration(): void {
    this.router.navigate(['/face-registration']);
  }

  skipFaceRegistration(): void {
    // Just close the prompt, user can register later from profile
    console.log('User skipped Face ID registration');
  }
}