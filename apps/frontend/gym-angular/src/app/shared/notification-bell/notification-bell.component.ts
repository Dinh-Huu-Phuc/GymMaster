import { Component, inject, signal, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { NotificationService, Notification } from '../../core/services/notification.service';

@Component({
  selector: 'app-notification-bell',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './notification-bell.component.html',
  styleUrl: './notification-bell.component.css'
})
export class NotificationBellComponent implements OnInit {
  private notificationService = inject(NotificationService);
  private router = inject(Router);
  private cdr = inject(ChangeDetectorRef);

  isOpen = signal<boolean>(false);
  activeTab = signal<'all' | 'unread'>('all');
  notifications = signal<Notification[]>([]);
  filteredNotifications = signal<Notification[]>([]);
  unreadCount = signal<number>(0);

  ngOnInit(): void {
    console.log('🔔 [NotificationBell] Component initialized, starting notification polling');
    
    // Start polling for notifications
    this.notificationService.startPolling();
    
    // Subscribe to notification service signals
    this.notificationService.getSummary().subscribe({
      next: (summary) => {
        console.log('🔔 [NotificationBell] Received notification summary:', summary);
        console.log('   - Total notifications:', summary.notifications.length);
        console.log('   - Unread count:', summary.unreadCount);
        
        // Use setTimeout to avoid ExpressionChangedAfterItHasBeenCheckedError
        setTimeout(() => {
          this.notifications.set(summary.notifications);
          this.unreadCount.set(summary.unreadCount);
          this.filterNotifications();
        }, 0);
      },
      error: (error) => {
        console.error('❌ [NotificationBell] Error loading notifications:', error);
      }
    });
  }

  toggleDropdown(): void {
    this.isOpen.set(!this.isOpen());
  }

  closeDropdown(): void {
    this.isOpen.set(false);
  }

  switchTab(tab: 'all' | 'unread'): void {
    this.activeTab.set(tab);
    this.filterNotifications();
  }

  filterNotifications(): void {
    const allNotifications = this.notifications();
    if (this.activeTab() === 'unread') {
      this.filteredNotifications.set(allNotifications.filter(n => !n.isRead));
    } else {
      this.filteredNotifications.set(allNotifications);
    }
  }

  onNotificationClick(notification: Notification): void {
    // Mark as read
    if (!notification.isRead) {
      this.notificationService.markAsRead([notification.id]).subscribe({
        next: () => {
          // Update local state with setTimeout to avoid change detection errors
          setTimeout(() => {
            notification.isRead = true;
            this.unreadCount.set(Math.max(0, this.unreadCount() - 1));
          }, 0);
        },
        error: (error) => {
          console.error('Error marking notification as read:', error);
        }
      });
    }

    // Navigate to related content
    if (notification.link) {
      this.closeDropdown();
      this.router.navigateByUrl(notification.link);
    }
  }

  markAllAsRead(): void {
    this.notificationService.markAllAsRead().subscribe({
      next: () => {
        // Update all notifications to read with setTimeout
        setTimeout(() => {
          const updated = this.notifications().map(n => ({ ...n, isRead: true }));
          this.notifications.set(updated);
          this.unreadCount.set(0);
          this.filterNotifications();
        }, 0);
      },
      error: (error) => {
        console.error('Error marking all as read:', error);
      }
    });
  }

  deleteNotification(event: Event, notificationId: number): void {
    event.stopPropagation();
    
    this.notificationService.deleteNotification(notificationId).subscribe({
      next: () => {
        // Remove from local state with setTimeout
        setTimeout(() => {
          const updated = this.notifications().filter(n => n.id !== notificationId);
          this.notifications.set(updated);
          this.filterNotifications();
          
          // Update unread count if deleted notification was unread
          const deletedNotification = this.notifications().find(n => n.id === notificationId);
          if (deletedNotification && !deletedNotification.isRead) {
            this.unreadCount.set(Math.max(0, this.unreadCount() - 1));
          }
        }, 0);
      },
      error: (error) => {
        console.error('Error deleting notification:', error);
      }
    });
  }

  getTimeAgo(dateString: string): string {
    return this.notificationService.getTimeAgo(dateString);
  }

  getNotificationIcon(type: string): string {
    return this.notificationService.getNotificationIcon(type);
  }
}
