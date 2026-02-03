import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, interval } from 'rxjs';
import { switchMap, startWith } from 'rxjs/operators';
import { SignalRService } from './signalr.service';

export interface Notification {
  id: number;
  userId: number;
  type: string; // "like", "comment", "reply", "discount", "system", "post_pending", "post_approved", "post_rejected", "order_new", "pt_booking_new"
  title: string;
  message: string;
  link?: string;
  isRead: boolean;
  createdAt: string;
  relatedPostId?: number;
  relatedCommentId?: number;
  relatedDiscountId?: number;
  actorName?: string;
  actorAvatarUrl?: string;
}

export interface NotificationSummary {
  totalCount: number;
  unreadCount: number;
  notifications: Notification[];
}

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private http = inject(HttpClient);
  private signalRService = inject(SignalRService);
  private apiUrl = 'http://localhost:5171/api/Notifications';
  
  // Signals for reactive state
  unreadCount = signal<number>(0);
  notifications = signal<Notification[]>([]);
  
  // Polling interval (30 seconds) - fallback if SignalR fails
  private pollingInterval = 30000;
  private pollingSubscription: any = null;
  private useSignalR = true; // Prefer SignalR over polling

  constructor() {
    // Setup SignalR notification handler
    this.signalRService.onNotification((notification) => {
      this.handleNewNotification(notification);
    });
  }

  // Handle new notification from SignalR
  private handleNewNotification(notification: Notification): void {
    console.log('🔔 [NotificationService] New notification received via SignalR:', notification);
    
    // Add to notifications list
    const current = this.notifications();
    this.notifications.set([notification, ...current]);
    
    // Increment unread count
    if (!notification.isRead) {
      this.unreadCount.update(count => count + 1);
    }
    
    // Show browser notification if permitted
    this.showBrowserNotification(notification);
    
    // Play sound (optional)
    this.playNotificationSound();
  }

  // Show browser notification
  private showBrowserNotification(notification: Notification): void {
    if ('Notification' in window && Notification.permission === 'granted') {
      const icon = this.getNotificationIcon(notification.type);
      new Notification(notification.title, {
        body: notification.message,
        icon: '/assets/logo.png',
        badge: '/assets/logo.png',
        tag: `notification-${notification.id}`,
        requireInteraction: false
      });
    }
  }

  // Play notification sound
  private playNotificationSound(): void {
    try {
      const audio = new Audio('/assets/sounds/notification.mp3');
      audio.volume = 0.3;
      audio.play().catch(err => console.log('Could not play notification sound:', err));
    } catch (error) {
      // Ignore audio errors
    }
  }

  // Request browser notification permission
  async requestNotificationPermission(): Promise<void> {
    if ('Notification' in window && Notification.permission === 'default') {
      const permission = await Notification.requestPermission();
      console.log('🔔 [NotificationService] Notification permission:', permission);
    }
  }

  // Start polling for new notifications (fallback)
  startPolling(): void {
    // Don't poll if SignalR is connected
    if (this.useSignalR && this.signalRService.isConnected()) {
      console.log('🔔 [NotificationService] SignalR active, skipping polling');
      return;
    }
    
    // Prevent multiple polling subscriptions
    if (this.pollingSubscription) {
      console.log('🔔 [NotificationService] Polling already active');
      return;
    }
    
    console.log('🔔 [NotificationService] Starting notification polling (every 30 seconds)');
    
    this.pollingSubscription = interval(this.pollingInterval)
      .pipe(
        startWith(0), // Emit immediately
        switchMap(() => {
          console.log('🔔 [NotificationService] Polling for notifications...');
          return this.getSummary();
        })
      )
      .subscribe({
        next: (summary) => {
          console.log('🔔 [NotificationService] Poll result:', summary);
          this.unreadCount.set(summary.unreadCount);
          this.notifications.set(summary.notifications);
        },
        error: (error) => {
          console.error('❌ [NotificationService] Error polling notifications:', error);
        }
      });
  }

  // Stop polling
  stopPolling(): void {
    if (this.pollingSubscription) {
      console.log('🔔 [NotificationService] Stopping notification polling');
      this.pollingSubscription.unsubscribe();
      this.pollingSubscription = null;
    }
  }

  // Get all notifications
  getNotifications(): Observable<Notification[]> {
    return this.http.get<Notification[]>(this.apiUrl);
  }

  // Get unread notifications only
  getUnreadNotifications(): Observable<Notification[]> {
    return this.http.get<Notification[]>(`${this.apiUrl}/unread`);
  }

  // Get summary (counts + recent notifications)
  getSummary(): Observable<NotificationSummary> {
    return this.http.get<NotificationSummary>(`${this.apiUrl}/summary`);
  }

  // Mark specific notifications as read
  markAsRead(notificationIds: number[]): Observable<any> {
    return this.http.post(`${this.apiUrl}/mark-read`, { notificationIds });
  }

  // Mark all notifications as read
  markAllAsRead(): Observable<any> {
    return this.http.post(`${this.apiUrl}/mark-all-read`, {});
  }

  // Delete a notification
  deleteNotification(id: number): Observable<any> {
    return this.http.delete(`${this.apiUrl}/${id}`);
  }

  // Create test notification (for testing only)
  createTestNotification(): Observable<any> {
    return this.http.post(`${this.apiUrl}/test`, {});
  }

  // Get time ago string
  getTimeAgo(dateString: string): string {
    const date = new Date(dateString);
    const now = new Date();
    const seconds = Math.floor((now.getTime() - date.getTime()) / 1000);

    if (seconds < 60) return 'Vừa xong';
    if (seconds < 3600) return `${Math.floor(seconds / 60)} phút trước`;
    if (seconds < 86400) return `${Math.floor(seconds / 3600)} giờ trước`;
    if (seconds < 604800) return `${Math.floor(seconds / 86400)} ngày trước`;
    if (seconds < 2592000) return `${Math.floor(seconds / 604800)} tuần trước`;
    return `${Math.floor(seconds / 2592000)} tháng trước`;
  }

  // Get icon for notification type
  getNotificationIcon(type: string): string {
    switch (type) {
      case 'like': return '❤️';
      case 'comment': return '💬';
      case 'reply': return '↩️';
      case 'discount': return '🎁';
      case 'system': return '🔔';
      case 'post_pending': return '📝';
      case 'post_approved': return '✅';
      case 'post_rejected': return '❌';
      case 'order_new': return '🛒';
      case 'pt_booking_new': return '💪';
      default: return '📢';
    }
  }
}
