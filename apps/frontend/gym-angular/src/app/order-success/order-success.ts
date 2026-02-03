import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, ActivatedRoute } from '@angular/router';

@Component({
  selector: 'app-order-success',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="success-container">
      <div class="success-card">
        <div class="success-icon">
          <i class="fas fa-check-circle"></i>
        </div>
        <h1>Đặt hàng thành công!</h1>
        @if (orderId) {
          <p class="order-id">Mã đơn hàng: <strong>#{{orderId}}</strong></p>
        }
        <p class="success-message">
          Cảm ơn bạn đã đặt hàng. Chúng tôi sẽ liên hệ với bạn sớm nhất để xác nhận đơn hàng.
        </p>
        <div class="order-info">
          <div class="info-item">
            <i class="fas fa-box"></i>
            <span>Đơn hàng của bạn đang được xử lý</span>
          </div>
          <div class="info-item">
            <i class="fas fa-phone"></i>
            <span>Chúng tôi sẽ gọi điện xác nhận trong 24h</span>
          </div>
          <div class="info-item">
            <i class="fas fa-truck"></i>
            <span>Thời gian giao hàng: 2-3 ngày làm việc</span>
          </div>
        </div>
        <div class="action-buttons">
          <button class="primary-btn" (click)="goToStore()">
            <i class="fas fa-store"></i> Tiếp tục mua sắm
          </button>
          <button class="secondary-btn" (click)="goToHome()">
            <i class="fas fa-home"></i> Về trang chủ
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .success-container {
      min-height: 100vh;
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 20px;
    }

    .success-card {
      background: white;
      border-radius: 20px;
      padding: 60px 40px;
      max-width: 600px;
      width: 100%;
      text-align: center;
      box-shadow: 0 10px 40px rgba(0,0,0,0.2);
      animation: slideUp 0.5s ease-out;
    }

    @keyframes slideUp {
      from {
        opacity: 0;
        transform: translateY(30px);
      }
      to {
        opacity: 1;
        transform: translateY(0);
      }
    }

    .success-icon {
      font-size: 5rem;
      color: #10b981;
      margin-bottom: 30px;
      animation: scaleIn 0.5s ease-out 0.2s both;
    }

    @keyframes scaleIn {
      from {
        transform: scale(0);
      }
      to {
        transform: scale(1);
      }
    }

    h1 {
      font-size: 2.5rem;
      color: #333;
      margin-bottom: 15px;
    }

    .order-id {
      font-size: 1.2rem;
      color: #667eea;
      margin-bottom: 20px;
    }

    .order-id strong {
      font-weight: 700;
      font-size: 1.4rem;
    }

    .success-message {
      font-size: 1.1rem;
      color: #666;
      line-height: 1.6;
      margin-bottom: 40px;
    }

    .order-info {
      background: #f8f9fa;
      border-radius: 15px;
      padding: 30px;
      margin-bottom: 40px;
    }

    .info-item {
      display: flex;
      align-items: center;
      gap: 15px;
      padding: 15px 0;
      border-bottom: 1px solid #e0e0e0;
    }

    .info-item:last-child {
      border-bottom: none;
    }

    .info-item i {
      font-size: 1.5rem;
      color: #667eea;
      width: 30px;
    }

    .info-item span {
      flex: 1;
      text-align: left;
      color: #333;
      font-size: 1rem;
    }

    .action-buttons {
      display: flex;
      gap: 15px;
      justify-content: center;
    }

    .primary-btn,
    .secondary-btn {
      padding: 15px 30px;
      border: none;
      border-radius: 10px;
      font-size: 1.1rem;
      font-weight: bold;
      cursor: pointer;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      gap: 10px;
    }

    .primary-btn {
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      color: white;
    }

    .primary-btn:hover {
      transform: translateY(-2px);
      box-shadow: 0 6px 20px rgba(102, 126, 234, 0.4);
    }

    .secondary-btn {
      background: white;
      color: #667eea;
      border: 2px solid #667eea;
    }

    .secondary-btn:hover {
      background: #f8f9fa;
    }

    @media (max-width: 768px) {
      .success-card {
        padding: 40px 20px;
      }

      h1 {
        font-size: 2rem;
      }

      .action-buttons {
        flex-direction: column;
      }

      .primary-btn,
      .secondary-btn {
        width: 100%;
        justify-content: center;
      }
    }
  `]
})
export class OrderSuccessComponent implements OnInit {
  orderId: number | null = null;

  constructor(
    private router: Router,
    private route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    // Get order ID from query params
    this.route.queryParams.subscribe(params => {
      this.orderId = params['orderId'] ? parseInt(params['orderId']) : null;
    });
  }

  goToStore(): void {
    this.router.navigate(['/store']);
  }

  goToHome(): void {
    this.router.navigate(['/']);
  }
}
