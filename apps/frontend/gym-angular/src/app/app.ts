import { Component, signal, inject, OnInit, OnDestroy } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { HeaderComponent } from './shared/header/header';
import { FooterComponent } from './shared/footer/footer';
import { ToastComponent } from './shared/toast/toast.component';
import { SignalRService } from './core/services/signalr.service';
import { NotificationService } from './core/services/notification.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, HeaderComponent, FooterComponent, ToastComponent],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit, OnDestroy {
  protected readonly title = signal('gym-angular');
  
  private signalRService = inject(SignalRService);
  private notificationService = inject(NotificationService);

  ngOnInit(): void {
    // Check if user is logged in
    const token = localStorage.getItem('gym_token');
    
    if (token) {
      console.log('🔌 [App] User logged in, starting SignalR connection');
      this.startSignalR(token);
      
      // Request notification permission
      this.notificationService.requestNotificationPermission();
      
      // Load initial notifications
      this.notificationService.getSummary().subscribe({
        next: (summary) => {
          this.notificationService.unreadCount.set(summary.unreadCount);
          this.notificationService.notifications.set(summary.notifications);
        },
        error: (error) => {
          console.error('❌ [App] Error loading notifications:', error);
        }
      });
    } else {
      console.log('🔌 [App] User not logged in, skipping SignalR');
    }
  }

  ngOnDestroy(): void {
    // Stop SignalR connection when app is destroyed
    this.signalRService.stopConnection();
    this.notificationService.stopPolling();
  }

  private async startSignalR(token: string): Promise<void> {
    try {
      await this.signalRService.startConnection(token);
      console.log('✅ [App] SignalR connected successfully');
    } catch (error) {
      console.error('❌ [App] Failed to connect SignalR, falling back to polling:', error);
      // Fallback to polling if SignalR fails
      this.notificationService.startPolling();
    }
  }
}
