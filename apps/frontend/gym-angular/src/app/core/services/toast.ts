import { Injectable } from '@angular/core';

export interface ToastMessage {
  id: string;
  message: string;
  type: 'success' | 'error' | 'info' | 'warning';
  duration: number;
}

@Injectable({
  providedIn: 'root',
})
export class ToastService {
  private toasts: ToastMessage[] = [];
  private toastId = 0;

  showSuccess(message: string, duration: number = 3000): void {
    this.show(message, 'success', duration);
  }

  showError(message: string, duration: number = 5000): void {
    this.show(message, 'error', duration);
  }

  showInfo(message: string, duration: number = 3000): void {
    this.show(message, 'info', duration);
  }

  showWarning(message: string, duration: number = 4000): void {
    this.show(message, 'warning', duration);
  }

  private show(message: string, type: ToastMessage['type'], duration: number): void {
    const id = `toast-${++this.toastId}`;
    const toast: ToastMessage = { id, message, type, duration };
    
    this.toasts.push(toast);
    
    // Auto remove after duration
    setTimeout(() => {
      this.remove(id);
    }, duration);

    // For now, just use console and alert for demo
    console.log(`[${type.toUpperCase()}] ${message}`);
    
    if (type === 'error') {
      // Show error in console for debugging
      console.error(message);
    } else if (type === 'success') {
      console.log(`✅ ${message}`);
    }
  }

  remove(id: string): void {
    this.toasts = this.toasts.filter(toast => toast.id !== id);
  }

  getToasts(): ToastMessage[] {
    return this.toasts;
  }

  clear(): void {
    this.toasts = [];
  }
}
