import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ToastService, Toast } from '../../core/services/toast.service';

@Component({
  selector: 'app-toast',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="toast-container">
      @for (toast of toastService.getToasts(); track toast) {
        <div class="toast show" [class.success]="toast.type === 'success'" 
             [class.info]="toast.type === 'info'" 
             [class.error]="toast.type === 'error'">
          <i class="fas" 
             [class.fa-check-circle]="toast.type === 'success'"
             [class.fa-info-circle]="toast.type === 'info' || toast.type === 'error'"
             class="toast-icon"></i>
          <div class="toast-content">
            <div class="toast-title">{{ toast.title }}</div>
            <div class="toast-msg">{{ toast.message }}</div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .toast-container {
      position: fixed;
      top: 100px;
      right: 30px;
      z-index: 10000;
      display: flex;
      flex-direction: column;
      gap: 15px;
    }

    .toast {
      background: rgba(20, 20, 20, 0.95);
      border: 1px solid var(--glass-border);
      border-left: 4px solid var(--primary);
      padding: 20px;
      border-radius: 8px;
      display: flex;
      align-items: center;
      gap: 15px;
      min-width: 300px;
      max-width: 400px;
      box-shadow: 0 10px 30px rgba(0, 0, 0, 0.5);
      opacity: 0;
      transform: translateX(400px);
      transition: all 0.4s cubic-bezier(0.68, -0.55, 0.265, 1.55);
    }

    .toast.show {
      opacity: 1;
      transform: translateX(0);
    }

    .toast-icon {
      font-size: 24px;
      color: var(--primary);
    }

    .toast.info .toast-icon {
      color: var(--secondary);
    }

    .toast.error .toast-icon {
      color: var(--accent);
    }

    .toast-content {
      flex: 1;
    }

    .toast-title {
      font-weight: 700;
      font-size: 14px;
      margin-bottom: 5px;
      color: #fff;
    }

    .toast-msg {
      font-size: 13px;
      color: #aaa;
    }
  `]
})
export class ToastComponent {
  constructor(public toastService: ToastService) {}
}
