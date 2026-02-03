import { Injectable } from '@angular/core';

export interface Toast {
  title: string;
  message: string;
  type: 'success' | 'info' | 'error';
}

@Injectable({
  providedIn: 'root'
})
export class ToastService {
  private toasts: Toast[] = [];

  show(title: string, message: string, type: 'success' | 'info' | 'error' = 'success'): void {
    const toast: Toast = { title, message, type };
    this.toasts.push(toast);

    // Auto remove after 3 seconds
    setTimeout(() => {
      const index = this.toasts.indexOf(toast);
      if (index > -1) {
        this.toasts.splice(index, 1);
      }
    }, 3000);
  }

  getToasts(): Toast[] {
    return this.toasts;
  }

  remove(toast: Toast): void {
    const index = this.toasts.indexOf(toast);
    if (index > -1) {
      this.toasts.splice(index, 1);
    }
  }
}
