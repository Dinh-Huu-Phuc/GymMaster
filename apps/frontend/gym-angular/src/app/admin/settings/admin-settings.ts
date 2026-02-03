import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

@Component({
  selector: 'app-admin-settings',
  standalone: true,
  imports: [CommonModule, RouterModule, AdminSidebarComponent],
  template: `
    <div class="admin-layout">
      <!-- Shared Sidebar Component -->
      <app-admin-sidebar></app-admin-sidebar>
      
      <main class="admin-main">
        <header class="admin-header">
          <h1>Cài đặt Hệ thống</h1>
        </header>
        <div class="content-placeholder">
          <i class="fas fa-cog" style="font-size: 64px; color: #ccc;"></i>
          <h2>Cài đặt</h2>
          <p>Chức năng đang được phát triển...</p>
        </div>
      </main>
    </div>
  `,
  styles: [`
    @import '../dashboard/admin-dashboard.css';
    .content-placeholder {
      text-align: center;
      padding: 4rem;
      color: #999;
    }
  `]
})
export class AdminSettingsComponent {}
