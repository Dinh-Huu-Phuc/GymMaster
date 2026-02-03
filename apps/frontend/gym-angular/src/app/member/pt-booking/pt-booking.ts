import { Component, OnInit, OnDestroy, ChangeDetectorRef, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AuthService } from '../../core/services/auth';
import { PTAvailabilityService } from '../../core/services/pt-availability.service';
import { StarRatingComponent } from '../../shared/star-rating/star-rating.component';

interface Trainer {
  id: number;
  staffId?: number; // ✅ StaffId for PT availability mapping
  name: string;
  specialization: string;
  bio: string;
  imageUrl: string | null;
  yearsOfExperience: number;
  rating: number; // Average rating
  totalRatings?: number; // Total number of ratings
  isAvailable: boolean;
  hourlyRate?: number | null; // ✅ Giá theo buổi (VNĐ)
  // ✅ Thông tin chi tiết mới
  certifications?: string | null;
  achievements?: string | null;
  languages?: string | null;
  trainingStyle?: string | null;
  expertise?: string | null;
  gender?: string | null; // ✅ Giới tính
  expertiseArea?: string | null; // ✅ Chuyên gia về
  phoneNumber?: string | null;
  email?: string | null;
  socialMedia?: string | null;
  totalClients?: number;
  successStories?: number;
}

interface TimeSlot {
  date: Date;
  startTime: string;
  endTime: string;
  isAvailable: boolean;
}

interface Booking {
  id: number;
  userId: number;
  userName: string;
  trainerId: number;
  trainerName: string;
  trainerContactInfo?: string; // PT contact information
  bookingDate: string;
  startTime: string;
  endTime: string;
  status: string;
  notes: string | null;
  phoneNumber: string | null;
  createdAt: string;
  hasRated?: boolean; // Whether the booking has been rated
  rating?: number; // The rating value (1-5)
  review?: string; // The review text
}

@Component({
  selector: 'app-pt-booking',
  standalone: true,
  imports: [CommonModule, FormsModule, StarRatingComponent],
  template: `
    <div class="pt-booking-container">
      <div class="header">
        <h1>🏋️ Đặt Lịch Huấn Luyện Viên Cá Nhân</h1>
        <p>Chọn huấn luyện viên và thời gian phù hợp với bạn</p>
      </div>

      <!-- Step 1: Select Trainer -->
      <section class="section" *ngIf="step === 1">
        <h2>Bước 1: Chọn Huấn Luyện Viên</h2>
        
        <div class="loading" *ngIf="loading">
          <i class="fas fa-spinner"></i>
          <span>Đang tải danh sách huấn luyện viên...</span>
        </div>

        <div class="trainers-grid" *ngIf="!loading">
          <div 
            *ngFor="let trainer of trainers" 
            class="trainer-card"
            [class.selected]="selectedTrainer?.id === trainer.id"
            (click)="selectTrainer(trainer)">
            <div class="trainer-image">
              <img [src]="trainer.imageUrl || 'https://via.placeholder.com/200'" [alt]="trainer.name">
              <span class="status-badge" [class.available]="trainer.isAvailable">
                {{ trainer.isAvailable ? 'Sẵn sàng' : 'Bận' }}
              </span>
            </div>
            <div class="trainer-info">
              <h3>{{ trainer.name }}</h3>
              <p class="gender" *ngIf="trainer.gender">
                <i class="fas fa-venus-mars"></i> {{ trainer.gender }}
              </p>
              <p class="specialization">
                <i class="fas fa-star"></i> {{ trainer.specialization }}
              </p>
              <p class="experience">
                <i class="fas fa-award"></i> {{ trainer.yearsOfExperience }} năm kinh nghiệm
              </p>
              <div class="rating-display">
                <app-star-rating 
                  [rating]="trainer.rating" 
                  [readonly]="true">
                </app-star-rating>
                <span class="rating-text">{{ trainer.rating.toFixed(1) }}/5.0</span>
                <span class="rating-count" *ngIf="trainer.totalRatings">({{ trainer.totalRatings }} đánh giá)</span>
              </div>
              
              <!-- ✅ Chuyên gia về -->
              <div class="trainer-expertise-area" *ngIf="trainer.expertiseArea">
                <p class="expertise-area">
                  <i class="fas fa-medal"></i> <strong>Chuyên gia:</strong> {{ trainer.expertiseArea }}
                </p>
              </div>
              
              <!-- ✅ Thông tin chi tiết mới -->
              <div class="trainer-details" *ngIf="trainer.expertise">
                <p class="expertise">
                  <i class="fas fa-dumbbell"></i> <strong>Chuyên môn:</strong> {{ trainer.expertise }}
                </p>
              </div>
              
              <div class="trainer-stats" *ngIf="trainer.totalClients || trainer.successStories">
                <span *ngIf="trainer.totalClients" class="stat">
                  <i class="fas fa-users"></i> {{ trainer.totalClients }}+ học viên
                </span>
                <span *ngIf="trainer.successStories" class="stat">
                  <i class="fas fa-trophy"></i> {{ trainer.successStories }} thành công
                </span>
              </div>
              
              <!-- ✅ Giá theo buổi -->
              <p class="hourly-rate" *ngIf="trainer.hourlyRate">
                <i class="fas fa-money-bill-wave"></i> {{ formatCurrency(trainer.hourlyRate) }}/buổi
              </p>
              <p class="hourly-rate no-price" *ngIf="!trainer.hourlyRate">
                <i class="fas fa-money-bill-wave"></i> Liên hệ để biết giá
              </p>
              
              <p class="bio">{{ trainer.bio }}</p>
              
              <button class="btn-view-details" (click)="viewTrainerDetails(trainer); $event.stopPropagation()">
                <i class="fas fa-info-circle"></i> Xem chi tiết
              </button>
            </div>
          </div>
        </div>

        <div class="actions" *ngIf="selectedTrainer">
          <button class="btn-primary" (click)="nextStep()">
            Tiếp theo <i class="fas fa-arrow-right"></i>
          </button>
        </div>
      </section>

      <!-- Step 2: Select Date & Time -->
      <section class="section" *ngIf="step === 2">
        <h2>Bước 2: Chọn Ngày & Giờ</h2>
        
        <!-- ✅ Two-column layout: Trainer details + Booking form -->
        <div class="step2-container">
          <!-- Left: Trainer Details Panel -->
          <div class="trainer-details-panel" *ngIf="selectedTrainer">
            <div class="trainer-header">
              <img [src]="selectedTrainer.imageUrl || 'https://via.placeholder.com/150'" [alt]="selectedTrainer.name">
              <div class="trainer-header-info">
                <h3>{{ selectedTrainer.name }}</h3>
                <p class="gender" *ngIf="selectedTrainer.gender">
                  <i class="fas fa-venus-mars"></i> {{ selectedTrainer.gender }}
                </p>
                <p class="specialization">{{ selectedTrainer.specialization }}</p>
                <div class="rating-display">
                  <app-star-rating 
                    [rating]="selectedTrainer.rating" 
                    [readonly]="true">
                  </app-star-rating>
                  <span class="rating-text">{{ selectedTrainer.rating.toFixed(1) }}/5.0</span>
                  <span class="rating-count" *ngIf="selectedTrainer.totalRatings">({{ selectedTrainer.totalRatings }})</span>
                  <span class="experience">• {{ selectedTrainer.yearsOfExperience }} năm</span>
                </div>
              </div>
            </div>

            <div class="trainer-details-content">
              <!-- ✅ Giá theo buổi -->
              <div class="detail-item price-display" *ngIf="selectedTrainer.hourlyRate">
                <h4><i class="fas fa-money-bill-wave"></i> Giá</h4>
                <p class="price-amount">{{ formatCurrency(selectedTrainer.hourlyRate) }}/buổi</p>
              </div>
              <div class="detail-item price-display no-price" *ngIf="!selectedTrainer.hourlyRate">
                <h4><i class="fas fa-money-bill-wave"></i> Giá</h4>
                <p>Liên hệ để biết giá</p>
              </div>

              <!-- Chuyên gia về -->
              <div class="detail-item highlight" *ngIf="selectedTrainer.expertiseArea">
                <h4><i class="fas fa-medal"></i> Chuyên gia về</h4>
                <div class="tags-small">
                  <span class="tag-small expert" *ngFor="let item of splitString(selectedTrainer.expertiseArea)">
                    <i class="fas fa-star"></i> {{ item }}
                  </span>
                </div>
              </div>

              <!-- Bio -->
              <div class="detail-item">
                <h4><i class="fas fa-user"></i> Giới thiệu</h4>
                <p>{{ selectedTrainer.bio }}</p>
              </div>

              <!-- Expertise -->
              <div class="detail-item" *ngIf="selectedTrainer.expertise">
                <h4><i class="fas fa-dumbbell"></i> Chuyên môn</h4>
                <div class="tags-small">
                  <span class="tag-small" *ngFor="let item of splitString(selectedTrainer.expertise)">
                    {{ item }}
                  </span>
                </div>
              </div>

              <!-- Training Style -->
              <div class="detail-item" *ngIf="selectedTrainer.trainingStyle">
                <h4><i class="fas fa-fire"></i> Phong cách</h4>
                <div class="tags-small">
                  <span class="tag-small" *ngFor="let item of splitString(selectedTrainer.trainingStyle)">
                    {{ item }}
                  </span>
                </div>
              </div>

              <!-- Stats -->
              <div class="detail-item stats-inline" *ngIf="selectedTrainer.totalClients || selectedTrainer.successStories">
                <div class="stat-inline" *ngIf="selectedTrainer.totalClients">
                  <i class="fas fa-users"></i>
                  <span>{{ selectedTrainer.totalClients }}+ học viên</span>
                </div>
                <div class="stat-inline" *ngIf="selectedTrainer.successStories">
                  <i class="fas fa-trophy"></i>
                  <span>{{ selectedTrainer.successStories }} thành công</span>
                </div>
              </div>

              <!-- Contact -->
              <div class="detail-item" *ngIf="selectedTrainer.phoneNumber || selectedTrainer.email">
                <h4><i class="fas fa-address-card"></i> Liên hệ</h4>
                <p *ngIf="selectedTrainer.phoneNumber" class="contact-info">
                  <i class="fas fa-phone"></i> {{ selectedTrainer.phoneNumber }}
                </p>
                <p *ngIf="selectedTrainer.email" class="contact-info">
                  <i class="fas fa-envelope"></i> {{ selectedTrainer.email }}
                </p>
              </div>
            </div>
          </div>

          <!-- Right: Booking Form -->
          <div class="booking-form-panel">
            <div class="date-picker">
              <label>Chọn ngày:</label>
              <input 
                type="date" 
                [(ngModel)]="selectedDate" 
                [min]="minDate"
                (change)="loadTimeSlots()">
            </div>

            <div class="time-slots" *ngIf="selectedDate">
              <h3>Chọn giờ tập:</h3>
              <div class="loading" *ngIf="loadingSlots">
                <i class="fas fa-spinner"></i>
                <span>Đang tải lịch trống...</span>
              </div>
              
              <div class="slots-grid" *ngIf="!loadingSlots">
                <button 
                  *ngFor="let slot of timeSlots"
                  class="slot-btn"
                  [class.available]="slot.isAvailable"
                  [class.unavailable]="!slot.isAvailable"
                  [class.selected]="selectedSlot === slot"
                  [disabled]="!slot.isAvailable"
                  (click)="selectSlot(slot)">
                  <span class="slot-time">{{ formatTime(slot.startTime) }} - {{ formatTime(slot.endTime) }}</span>
                  <span class="slot-status" *ngIf="slot.isAvailable">
                    <i class="fas fa-check-circle"></i> Còn trống
                  </span>
                  <span class="slot-status unavailable-text" *ngIf="!slot.isAvailable">
                    <i class="fas fa-times-circle"></i> Đã đặt
                  </span>
                </button>
              </div>
            </div>

            <div class="notes-section" *ngIf="selectedSlot">
              <label>Số điện thoại liên hệ: <span style="color: #f44336;">*</span></label>
              <input 
                type="tel" 
                [(ngModel)]="phoneNumber" 
                placeholder="Nhập số điện thoại để PT liên hệ"
                class="phone-input"
                required>
              
              <label style="margin-top: 1rem;">Ghi chú (tùy chọn):</label>
              <textarea 
                [(ngModel)]="notes" 
                placeholder="Nhập ghi chú về mục tiêu tập luyện, vấn đề sức khỏe..."
                rows="4"></textarea>
            </div>

            <div class="actions">
              <button class="btn-secondary" (click)="prevStep()">
                <i class="fas fa-arrow-left"></i> Quay lại
              </button>
              <button class="btn-primary" (click)="confirmBooking()" [disabled]="!selectedSlot || !phoneNumber">
                Xác nhận đặt lịch
              </button>
            </div>
          </div>
        </div>
      </section>

      <!-- My Bookings -->
      <section class="section my-bookings">
        <h2>📅 Lịch Hẹn Của Tôi</h2>
        
        <div class="loading" *ngIf="loadingBookings">
          <i class="fas fa-spinner"></i>
          <span>Đang tải lịch hẹn...</span>
        </div>

        <div *ngIf="!loadingBookings && myBookings.length === 0" class="empty-state">
          <i class="fas fa-calendar-times"></i>
          <p>Bạn chưa có lịch hẹn nào</p>
        </div>

        <div class="bookings-list" *ngIf="!loadingBookings && myBookings.length > 0">
          <div *ngFor="let booking of myBookings" class="booking-card">
            <div class="booking-header">
              <h3>{{ booking.trainerName }}</h3>
              <span class="status-badge" [ngClass]="getStatusClass(booking.status)">
                {{ getStatusText(booking.status) }}
              </span>
            </div>
            <div class="booking-details">
              <p><i class="fas fa-calendar"></i> {{ booking.bookingDate | date:'dd/MM/yyyy' }}</p>
              <p><i class="fas fa-clock"></i> {{ formatTime(booking.startTime) }} - {{ formatTime(booking.endTime) }}</p>
              <p *ngIf="booking.phoneNumber"><i class="fas fa-phone"></i> {{ booking.phoneNumber }}</p>
              <p *ngIf="booking.notes"><i class="fas fa-sticky-note"></i> {{ booking.notes }}</p>
              
              <!-- Confirmation details for Confirmed bookings -->
              <div *ngIf="booking.status === 'Confirmed'" class="confirmation-details">
                <div class="confirmation-message">
                  <i class="fas fa-check-circle"></i>
                  <span>PT đã xác nhận lịch hẹn của bạn!</span>
                </div>
                <p *ngIf="booking.trainerContactInfo" class="trainer-contact">
                  <i class="fas fa-address-card"></i> 
                  <strong>Liên hệ PT:</strong> {{ booking.trainerContactInfo }}
                </p>
              </div>
              
              <p class="time-remaining" [class.warning]="!canCancelBooking(booking)" *ngIf="booking.status === 'Pending'">
                <i class="fas fa-hourglass-half"></i> {{ getTimeUntilBooking(booking) }}
              </p>
            </div>
            
            <!-- Rating form for Completed bookings -->
            <div *ngIf="canRate(booking)" class="rating-section">
              <div *ngIf="currentRatingBookingId !== booking.id" class="rating-prompt">
                <button class="btn-rate" (click)="showRatingForm(booking.id)">
                  <i class="fas fa-star"></i> Đánh giá buổi tập
                </button>
              </div>
              
              <div *ngIf="currentRatingBookingId === booking.id" class="rating-form">
                <h4>Đánh giá buổi tập với {{ booking.trainerName }}</h4>
                <div class="rating-stars">
                  <label>Chọn số sao:</label>
                  <app-star-rating 
                    [rating]="selectedRating" 
                    [readonly]="false"
                    (ratingChange)="selectRating(booking.id, $event)">
                  </app-star-rating>
                </div>
                <div class="rating-review">
                  <label>Nhận xét (tùy chọn):</label>
                  <textarea 
                    [(ngModel)]="reviewText" 
                    placeholder="Chia sẻ trải nghiệm của bạn về buổi tập..."
                    rows="4"
                    maxlength="1000"></textarea>
                  <small>{{ reviewText.length }}/1000 ký tự</small>
                </div>
                <div class="rating-actions">
                  <button class="btn-cancel-rating" (click)="cancelRating()" [disabled]="isSubmittingRating">
                    Hủy
                  </button>
                  <button class="btn-submit-rating" (click)="submitRating(booking.id)" [disabled]="isSubmittingRating || selectedRating === 0">
                    <i class="fas fa-paper-plane"></i>
                    {{ isSubmittingRating ? 'Đang gửi...' : 'Gửi đánh giá' }}
                  </button>
                </div>
              </div>
            </div>
            
            <!-- Already rated display -->
            <div *ngIf="booking.status === 'Completed' && booking.hasRated" class="already-rated">
              <div class="rated-header">
                <i class="fas fa-check-circle"></i>
                <span>Đã đánh giá</span>
              </div>
              <div class="rated-content">
                <app-star-rating 
                  [rating]="booking.rating || 0" 
                  [readonly]="true">
                </app-star-rating>
                <p *ngIf="booking.review" class="review-text">{{ booking.review }}</p>
              </div>
            </div>
            
            <div class="booking-actions" *ngIf="booking.status === 'Pending'">
              <button 
                class="btn-cancel" 
                (click)="cancelBooking(booking)"
                [disabled]="!canCancelBooking(booking)"
                [title]="canCancelBooking(booking) ? 'Hủy lịch hẹn' : 'Không thể hủy lịch trong vòng 2 giờ trước buổi tập'">
                {{ canCancelBooking(booking) ? 'Hủy lịch' : 'Không thể hủy' }}
              </button>
            </div>
          </div>
        </div>
      </section>

      <!-- ✅ Trainer Details Modal -->
      <div class="modal-overlay" *ngIf="showTrainerModal" (click)="closeTrainerModal()">
        <div class="modal-content" (click)="$event.stopPropagation()" *ngIf="selectedTrainerDetails">
          <button class="modal-close" (click)="closeTrainerModal()">
            <i class="fas fa-times"></i>
          </button>
          
          <div class="modal-header">
            <img [src]="selectedTrainerDetails.imageUrl || 'https://via.placeholder.com/150'" [alt]="selectedTrainerDetails.name">
            <div>
              <h2>{{ selectedTrainerDetails.name }}</h2>
              <p class="gender" *ngIf="selectedTrainerDetails.gender">
                <i class="fas fa-venus-mars"></i> {{ selectedTrainerDetails.gender }}
              </p>
              <p class="specialization">{{ selectedTrainerDetails.specialization }}</p>
              <div class="rating-display">
                <app-star-rating 
                  [rating]="selectedTrainerDetails.rating" 
                  [readonly]="true">
                </app-star-rating>
                <span class="rating-text">{{ selectedTrainerDetails.rating.toFixed(1) }}/5.0</span>
                <span class="rating-count" *ngIf="selectedTrainerDetails.totalRatings">({{ selectedTrainerDetails.totalRatings }} đánh giá)</span>
                <span class="experience">• {{ selectedTrainerDetails.yearsOfExperience }} năm kinh nghiệm</span>
              </div>
            </div>
          </div>

          <div class="modal-body">
            <!-- ✅ Giá theo buổi -->
            <div class="detail-section price-section" *ngIf="selectedTrainerDetails.hourlyRate">
              <h3><i class="fas fa-money-bill-wave"></i> Giá</h3>
              <p class="price-highlight">{{ formatCurrency(selectedTrainerDetails.hourlyRate) }}/buổi</p>
            </div>
            <div class="detail-section price-section no-price" *ngIf="!selectedTrainerDetails.hourlyRate">
              <h3><i class="fas fa-money-bill-wave"></i> Giá</h3>
              <p>Liên hệ để biết giá</p>
            </div>

            <!-- Chuyên gia về -->
            <div class="detail-section highlight" *ngIf="selectedTrainerDetails.expertiseArea">
              <h3><i class="fas fa-medal"></i> Chuyên gia về</h3>
              <div class="tags">
                <span class="tag expert" *ngFor="let item of splitString(selectedTrainerDetails.expertiseArea)">
                  <i class="fas fa-star"></i> {{ item }}
                </span>
              </div>
            </div>

            <!-- Bio -->
            <div class="detail-section">
              <h3><i class="fas fa-user"></i> Giới thiệu</h3>
              <p>{{ selectedTrainerDetails.bio }}</p>
            </div>

            <!-- Expertise -->
            <div class="detail-section" *ngIf="selectedTrainerDetails.expertise">
              <h3><i class="fas fa-dumbbell"></i> Chuyên môn</h3>
              <div class="tags">
                <span class="tag" *ngFor="let item of splitString(selectedTrainerDetails.expertise)">
                  {{ item }}
                </span>
              </div>
            </div>

            <!-- Training Style -->
            <div class="detail-section" *ngIf="selectedTrainerDetails.trainingStyle">
              <h3><i class="fas fa-fire"></i> Phong cách tập luyện</h3>
              <div class="tags">
                <span class="tag" *ngFor="let item of splitString(selectedTrainerDetails.trainingStyle)">
                  {{ item }}
                </span>
              </div>
            </div>

            <!-- Certifications -->
            <div class="detail-section" *ngIf="selectedTrainerDetails.certifications">
              <h3><i class="fas fa-certificate"></i> Chứng chỉ</h3>
              <div class="tags">
                <span class="tag cert" *ngFor="let item of splitString(selectedTrainerDetails.certifications)">
                  <i class="fas fa-check-circle"></i> {{ item }}
                </span>
              </div>
            </div>

            <!-- Achievements -->
            <div class="detail-section" *ngIf="selectedTrainerDetails.achievements">
              <h3><i class="fas fa-trophy"></i> Thành tích</h3>
              <ul class="achievements-list">
                <li *ngFor="let item of splitString(selectedTrainerDetails.achievements)">
                  <i class="fas fa-medal"></i> {{ item }}
                </li>
              </ul>
            </div>

            <!-- Languages -->
            <div class="detail-section" *ngIf="selectedTrainerDetails.languages">
              <h3><i class="fas fa-language"></i> Ngôn ngữ</h3>
              <p>{{ selectedTrainerDetails.languages }}</p>
            </div>

            <!-- Stats -->
            <div class="detail-section stats-section">
              <div class="stat-card" *ngIf="selectedTrainerDetails.totalClients">
                <i class="fas fa-users"></i>
                <div>
                  <h4>{{ selectedTrainerDetails.totalClients }}+</h4>
                  <p>Học viên</p>
                </div>
              </div>
              <div class="stat-card" *ngIf="selectedTrainerDetails.successStories">
                <i class="fas fa-trophy"></i>
                <div>
                  <h4>{{ selectedTrainerDetails.successStories }}</h4>
                  <p>Câu chuyện thành công</p>
                </div>
              </div>
            </div>

            <!-- Contact -->
            <div class="detail-section contact-section" *ngIf="selectedTrainerDetails.phoneNumber || selectedTrainerDetails.email || selectedTrainerDetails.socialMedia">
              <h3><i class="fas fa-address-card"></i> Liên hệ</h3>
              <p *ngIf="selectedTrainerDetails.phoneNumber">
                <i class="fas fa-phone"></i> {{ selectedTrainerDetails.phoneNumber }}
              </p>
              <p *ngIf="selectedTrainerDetails.email">
                <i class="fas fa-envelope"></i> {{ selectedTrainerDetails.email }}
              </p>
              <p *ngIf="selectedTrainerDetails.socialMedia">
                <i class="fas fa-hashtag"></i> {{ selectedTrainerDetails.socialMedia }}
              </p>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn-primary" (click)="selectTrainerFromModal()">
              Chọn PT này <i class="fas fa-arrow-right"></i>
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .pt-booking-container {
      max-width: 1200px;
      margin: 0 auto;
      padding: 2rem;
      background: #0a0a0a;
      min-height: 100vh;
    }

    .header {
      text-align: center;
      margin-bottom: 3rem;
    }

    .header h1 {
      font-size: 36px;
      color: #ccff00;
      margin-bottom: 0.5rem;
    }

    .header p {
      color: #999;
      font-size: 18px;
    }

    .section {
      background: rgba(255,255,255,0.05);
      border-radius: 12px;
      padding: 2rem;
      margin-bottom: 2rem;
    }

    .section h2 {
      color: #fff;
      margin-bottom: 1.5rem;
      font-size: 24px;
    }

    .loading {
      text-align: center;
      padding: 3rem;
      color: #999;
      font-size: 18px;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 10px;
    }
    
    .loading i {
      display: inline-block;
      animation: spin 1s linear infinite;
    }
    
    @keyframes spin {
      from { transform: rotate(0deg); }
      to { transform: rotate(360deg); }
    }

    /* Trainers Grid */
    .trainers-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
      gap: 1.5rem;
    }

    .trainer-card {
      background: rgba(255,255,255,0.08);
      border-radius: 12px;
      overflow: hidden;
      cursor: pointer;
      transition: all 0.3s;
      border: 2px solid transparent;
    }

    .trainer-card:hover {
      transform: translateY(-4px);
      box-shadow: 0 8px 24px rgba(0,0,0,0.3);
    }

    .trainer-card.selected {
      border-color: #ccff00;
      box-shadow: 0 0 20px rgba(204,255,0,0.3);
    }

    .trainer-image {
      position: relative;
      height: 200px;
      overflow: hidden;
    }

    .trainer-image img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }

    .status-badge {
      position: absolute;
      top: 10px;
      right: 10px;
      padding: 6px 12px;
      border-radius: 20px;
      font-size: 12px;
      font-weight: 600;
      background: #666;
      color: #fff;
    }

    .status-badge.available {
      background: #4CAF50;
    }

    .trainer-info {
      padding: 1.5rem;
    }

    .trainer-info h3 {
      margin: 0 0 0.5rem 0;
      font-size: 20px;
      color: #fff;
    }

    .trainer-info p {
      margin: 0.5rem 0;
      color: #ccc;
      font-size: 14px;
    }

    .trainer-info .gender {
      color: #4CAF50 !important;
      font-weight: 600;
      font-size: 13px !important;
    }

    .specialization {
      color: #ccff00 !important;
      font-weight: 600;
    }

    .bio {
      margin-top: 1rem;
      padding-top: 1rem;
      border-top: 1px solid rgba(255,255,255,0.1);
      color: #999 !important;
      font-size: 13px !important;
    }

    /* Rating display in trainer cards */
    .rating-display {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      margin: 0.75rem 0;
      padding: 0.5rem 0;
    }

    .rating-text {
      color: #ffc107;
      font-weight: 600;
      font-size: 15px;
    }

    .rating-count {
      color: #999;
      font-size: 13px;
    }

    /* ✅ Step 2: Two-column layout */
    .step2-container {
      display: grid;
      grid-template-columns: 400px 1fr;
      gap: 2rem;
    }

    /* ✅ Trainer Details Panel (Left) */
    .trainer-details-panel {
      background: rgba(255,255,255,0.08);
      border-radius: 12px;
      padding: 1.5rem;
      height: fit-content;
      position: sticky;
      top: 2rem;
    }

    .trainer-header {
      display: flex;
      gap: 1rem;
      margin-bottom: 1.5rem;
      padding-bottom: 1.5rem;
      border-bottom: 1px solid rgba(255,255,255,0.1);
    }

    .trainer-header img {
      width: 100px;
      height: 100px;
      border-radius: 12px;
      object-fit: cover;
      border: 2px solid #ccff00;
    }

    .trainer-header-info h3 {
      margin: 0 0 0.5rem 0;
      color: #ccff00;
      font-size: 20px;
    }

    .trainer-header-info .gender {
      color: #4CAF50;
      font-size: 13px;
      margin: 0.25rem 0;
      font-weight: 600;
    }

    .trainer-header-info .specialization {
      color: #fff;
      font-size: 14px;
      margin: 0.25rem 0;
    }

    .trainer-header-info .rating {
      color: #ccc;
      font-size: 13px;
      margin: 0.5rem 0 0 0;
    }

    .trainer-header-info .experience {
      color: #999;
    }

    .trainer-details-content {
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    .detail-item {
      margin-bottom: 1rem;
    }

    .detail-item.highlight {
      background: rgba(204,255,0,0.05);
      padding: 1rem;
      border-radius: 8px;
      border-left: 3px solid #ccff00;
    }

    .detail-item h4 {
      color: #ccff00;
      font-size: 14px;
      margin: 0 0 0.5rem 0;
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }

    .detail-item p {
      color: #ccc;
      font-size: 13px;
      line-height: 1.5;
      margin: 0;
    }

    /* ✅ Price Display in Details Panel */
    .detail-item.price-display {
      background: rgba(76, 175, 80, 0.1);
      padding: 1rem;
      border-radius: 8px;
      border-left: 3px solid #4CAF50;
    }

    .detail-item.price-display h4 {
      color: #4CAF50;
    }

    .detail-item.price-display .price-amount {
      color: #4CAF50;
      font-size: 20px;
      font-weight: 700;
    }

    .detail-item.price-display.no-price {
      background: rgba(153, 153, 153, 0.1);
      border-left-color: #999;
    }

    .detail-item.price-display.no-price h4 {
      color: #999;
    }

    .detail-item.price-display.no-price p {
      color: #999;
    }

    .detail-item .contact-info {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      margin-bottom: 0.25rem;
    }

    .detail-item .contact-info i {
      color: #ccff00;
      width: 16px;
    }

    .tags-small {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
    }

    .tag-small {
      padding: 4px 10px;
      background: rgba(204,255,0,0.1);
      border: 1px solid rgba(204,255,0,0.3);
      border-radius: 12px;
      color: #ccff00;
      font-size: 12px;
      font-weight: 600;
    }

    .tag-small.expert {
      background: rgba(255,193,7,0.1);
      border-color: rgba(255,193,7,0.5);
      color: #ffc107;
      font-weight: 700;
    }

    .tag-small.expert i {
      font-size: 10px;
    }

    .stats-inline {
      display: flex;
      gap: 1rem;
      flex-wrap: wrap;
    }

    .stat-inline {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      color: #ccff00;
      font-size: 13px;
      font-weight: 600;
    }

    .stat-inline i {
      font-size: 16px;
    }

    /* ✅ Booking Form Panel (Right) */
    .booking-form-panel {
      display: flex;
      flex-direction: column;
      gap: 2rem;
    }

    /* Date Picker */
    .date-picker {
      margin-bottom: 2rem;
    }

    .date-picker label {
      display: block;
      color: #fff;
      margin-bottom: 0.5rem;
      font-weight: 600;
    }

    .date-picker input {
      width: 100%;
      max-width: 300px;
      padding: 12px;
      background: rgba(255,255,255,0.1);
      border: 1px solid rgba(255,255,255,0.2);
      border-radius: 8px;
      color: #fff;
      font-size: 16px;
    }

    /* Time Slots */
    .time-slots h3 {
      color: #fff;
      margin-bottom: 1rem;
      font-size: 18px;
    }

    .slots-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
      gap: 1rem;
    }

    .slot-btn {
      padding: 16px 12px;
      border: 2px solid rgba(255,255,255,0.2);
      background: rgba(255,255,255,0.05);
      color: #999;
      border-radius: 12px;
      cursor: not-allowed;
      font-size: 14px;
      transition: all 0.3s;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 0.5rem;
      position: relative;
    }

    .slot-btn .slot-time {
      font-weight: 600;
      font-size: 15px;
    }

    .slot-btn .slot-status {
      font-size: 12px;
      display: flex;
      align-items: center;
      gap: 0.25rem;
      color: #4CAF50;
    }

    .slot-btn .slot-status.unavailable-text {
      color: #f44336;
    }

    /* ✅ Available slots - Green theme */
    .slot-btn.available {
      border-color: #4CAF50;
      background: rgba(76, 175, 80, 0.1);
      color: #fff;
      cursor: pointer;
    }

    .slot-btn.available:hover {
      background: rgba(76, 175, 80, 0.2);
      transform: translateY(-2px);
      box-shadow: 0 4px 12px rgba(76, 175, 80, 0.3);
    }

    /* ✅ Unavailable slots - Red/Gray theme */
    .slot-btn.unavailable {
      border-color: rgba(244, 67, 54, 0.3);
      background: rgba(244, 67, 54, 0.05);
      color: #999;
      cursor: not-allowed;
      opacity: 0.6;
    }

    /* ✅ Selected slot - Yellow theme */
    .slot-btn.selected {
      background: #ccff00;
      border-color: #ccff00;
      color: #000;
      font-weight: 700;
      box-shadow: 0 4px 16px rgba(204, 255, 0, 0.4);
    }

    .slot-btn.selected .slot-status {
      color: #000;
    }

    /* Notes Section */
    .notes-section {
      margin-top: 2rem;
    }

    .notes-section label {
      display: block;
      color: #fff;
      margin-bottom: 0.5rem;
      font-weight: 600;
    }

    .notes-section .phone-input {
      width: 100%;
      max-width: 400px;
      padding: 12px;
      background: rgba(255,255,255,0.1);
      border: 1px solid rgba(255,255,255,0.2);
      border-radius: 8px;
      color: #fff;
      font-size: 16px;
      margin-bottom: 1rem;
    }

    .notes-section .phone-input:focus {
      outline: none;
      border-color: #ccff00;
      box-shadow: 0 0 0 2px rgba(204,255,0,0.2);
    }

    .notes-section textarea {
      width: 100%;
      padding: 12px;
      background: rgba(255,255,255,0.1);
      border: 1px solid rgba(255,255,255,0.2);
      border-radius: 8px;
      color: #fff;
      font-size: 14px;
      resize: vertical;
    }

    /* Actions */
    .actions {
      display: flex;
      gap: 1rem;
      justify-content: flex-end;
      margin-top: 2rem;
    }

    .btn-primary, .btn-secondary, .btn-cancel {
      padding: 12px 24px;
      border: none;
      border-radius: 8px;
      font-size: 16px;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
    }

    .btn-primary {
      background: #ccff00;
      color: #000;
    }

    .btn-primary:hover:not(:disabled) {
      background: #b3e600;
      transform: translateY(-2px);
    }

    .btn-primary:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }

    .btn-secondary {
      background: rgba(255,255,255,0.1);
      color: #fff;
    }

    .btn-secondary:hover {
      background: rgba(255,255,255,0.2);
    }

    .btn-cancel {
      background: #f44336;
      color: #fff;
      padding: 8px 16px;
      font-size: 14px;
    }

    .btn-cancel:hover {
      background: #d32f2f;
    }

    /* My Bookings */
    .my-bookings {
      margin-top: 3rem;
    }

    .empty-state {
      text-align: center;
      padding: 3rem;
      color: #666;
    }

    .empty-state i {
      font-size: 48px;
      margin-bottom: 1rem;
      opacity: 0.5;
    }

    .bookings-list {
      display: grid;
      gap: 1rem;
    }

    .booking-card {
      background: rgba(255,255,255,0.08);
      border-radius: 12px;
      padding: 1.5rem;
    }

    .booking-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1rem;
    }

    .booking-header h3 {
      margin: 0;
      color: #ccff00;
      font-size: 18px;
    }

    .status-badge.pending {
      background: #ff9800;
    }

    .status-badge.confirmed {
      background: #4CAF50;
    }

    .status-badge.cancelled {
      background: #f44336;
    }

    .status-badge.completed {
      background: #2196F3;
    }

    .booking-details p {
      margin: 0.5rem 0;
      color: #ccc;
    }

    .booking-details i {
      margin-right: 8px;
      color: #ccff00;
    }

    .booking-details .time-remaining {
      margin-top: 1rem;
      padding: 0.5rem;
      background: rgba(76, 175, 80, 0.1);
      border-left: 3px solid #4CAF50;
      border-radius: 4px;
      font-weight: 600;
    }

    .booking-details .time-remaining.warning {
      background: rgba(255, 152, 0, 0.1);
      border-left-color: #ff9800;
      color: #ff9800;
    }

    /* Confirmation details for Confirmed bookings */
    .confirmation-details {
      margin-top: 1rem;
      padding: 1rem;
      background: rgba(76, 175, 80, 0.1);
      border-left: 3px solid #4CAF50;
      border-radius: 4px;
    }

    .confirmation-message {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      color: #4CAF50;
      font-weight: 600;
      margin-bottom: 0.5rem;
    }

    .confirmation-message i {
      font-size: 18px;
    }

    .trainer-contact {
      color: #ccc;
      margin: 0.5rem 0 0 0;
    }

    .trainer-contact i {
      color: #4CAF50;
    }

    /* Rating section styles */
    .rating-section {
      margin-top: 1rem;
      padding-top: 1rem;
      border-top: 1px solid rgba(255,255,255,0.1);
    }

    .rating-prompt {
      text-align: center;
    }

    .btn-rate {
      padding: 10px 20px;
      background: rgba(204,255,0,0.1);
      border: 2px solid #ccff00;
      color: #ccff00;
      border-radius: 8px;
      cursor: pointer;
      font-size: 15px;
      font-weight: 600;
      transition: all 0.3s;
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
    }

    .btn-rate:hover {
      background: rgba(204,255,0,0.2);
      transform: translateY(-2px);
    }

    .rating-form {
      background: rgba(255,255,255,0.05);
      padding: 1.5rem;
      border-radius: 8px;
    }

    .rating-form h4 {
      margin: 0 0 1rem 0;
      color: #ccff00;
      font-size: 16px;
    }

    .rating-stars {
      margin-bottom: 1rem;
    }

    .rating-stars label {
      display: block;
      color: #fff;
      margin-bottom: 0.5rem;
      font-weight: 600;
      font-size: 14px;
    }

    .rating-review {
      margin-bottom: 1rem;
    }

    .rating-review label {
      display: block;
      color: #fff;
      margin-bottom: 0.5rem;
      font-weight: 600;
      font-size: 14px;
    }

    .rating-review textarea {
      width: 100%;
      padding: 12px;
      background: rgba(255,255,255,0.1);
      border: 1px solid rgba(255,255,255,0.2);
      border-radius: 8px;
      color: #fff;
      font-size: 14px;
      resize: vertical;
      font-family: inherit;
    }

    .rating-review textarea:focus {
      outline: none;
      border-color: #ccff00;
      box-shadow: 0 0 0 2px rgba(204,255,0,0.2);
    }

    .rating-review small {
      display: block;
      color: #999;
      font-size: 12px;
      margin-top: 0.25rem;
    }

    .rating-actions {
      display: flex;
      gap: 1rem;
      justify-content: flex-end;
    }

    .btn-cancel-rating {
      padding: 10px 20px;
      background: rgba(255,255,255,0.1);
      border: 1px solid rgba(255,255,255,0.2);
      color: #fff;
      border-radius: 8px;
      cursor: pointer;
      font-size: 14px;
      font-weight: 600;
      transition: all 0.3s;
    }

    .btn-cancel-rating:hover:not(:disabled) {
      background: rgba(255,255,255,0.2);
    }

    .btn-cancel-rating:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }

    .btn-submit-rating {
      padding: 10px 20px;
      background: #ccff00;
      border: none;
      color: #000;
      border-radius: 8px;
      cursor: pointer;
      font-size: 14px;
      font-weight: 600;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }

    .btn-submit-rating:hover:not(:disabled) {
      background: #b3e600;
      transform: translateY(-2px);
    }

    .btn-submit-rating:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }

    /* Already rated display */
    .already-rated {
      margin-top: 1rem;
      padding: 1rem;
      background: rgba(33, 150, 243, 0.1);
      border-left: 3px solid #2196F3;
      border-radius: 4px;
    }

    .rated-header {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      color: #2196F3;
      font-weight: 600;
      margin-bottom: 0.75rem;
      font-size: 15px;
    }

    .rated-header i {
      font-size: 18px;
    }

    .rated-content {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .review-text {
      color: #ccc;
      font-size: 14px;
      line-height: 1.5;
      margin: 0.5rem 0 0 0;
      padding: 0.75rem;
      background: rgba(255,255,255,0.05);
      border-radius: 4px;
    }

    .booking-actions {
      margin-top: 1rem;
      padding-top: 1rem;
      border-top: 1px solid rgba(255,255,255,0.1);
    }

    .btn-cancel:disabled {
      opacity: 0.5;
      cursor: not-allowed;
      background: #666;
    }

    /* ✅ Trainer Details */
    .trainer-expertise-area {
      margin-top: 0.75rem;
      padding: 0.75rem;
      background: rgba(255,193,7,0.1);
      border-left: 3px solid #ffc107;
      border-radius: 4px;
    }

    .trainer-expertise-area .expertise-area {
      color: #ffc107 !important;
      font-size: 13px !important;
      font-weight: 600;
      margin: 0 !important;
    }

    .trainer-details {
      margin-top: 0.75rem;
      padding-top: 0.75rem;
      border-top: 1px solid rgba(255,255,255,0.1);
    }

    .trainer-details .expertise {
      color: #ccc !important;
      font-size: 13px !important;
    }

    .trainer-stats {
      display: flex;
      gap: 1rem;
      margin-top: 0.75rem;
      padding-top: 0.75rem;
      border-top: 1px solid rgba(255,255,255,0.1);
    }

    .trainer-stats .stat {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      color: #ccff00;
      font-size: 13px;
      font-weight: 600;
    }

    /* ✅ Hourly Rate Display */
    .hourly-rate {
      color: #4CAF50;
      font-weight: 700;
      font-size: 15px;
      display: flex;
      align-items: center;
      gap: 8px;
      margin-top: 0.75rem;
      padding-top: 0.75rem;
      border-top: 1px solid rgba(255,255,255,0.1);
    }

    .hourly-rate i {
      color: #4CAF50;
    }

    .hourly-rate.no-price {
      color: #999;
      font-weight: 400;
    }

    .hourly-rate.no-price i {
      color: #999;
    }

    .btn-view-details {
      width: 100%;
      margin-top: 1rem;
      padding: 10px;
      background: rgba(204,255,0,0.1);
      border: 1px solid #ccff00;
      color: #ccff00;
      border-radius: 8px;
      cursor: pointer;
      font-size: 14px;
      font-weight: 600;
      transition: all 0.3s;
    }

    .btn-view-details:hover {
      background: rgba(204,255,0,0.2);
      transform: translateY(-2px);
    }

    /* ✅ Modal Styles */
    .modal-overlay {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      bottom: 0;
      background: rgba(0,0,0,0.8);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 20px;
      overflow-y: auto;
    }

    .modal-content {
      background: #1a1a1a;
      border-radius: 16px;
      max-width: 800px;
      width: 100%;
      max-height: 90vh;
      overflow-y: auto;
      position: relative;
      box-shadow: 0 20px 60px rgba(0,0,0,0.5);
    }

    .modal-close {
      position: absolute;
      top: 20px;
      right: 20px;
      background: rgba(255,255,255,0.1);
      border: none;
      width: 40px;
      height: 40px;
      border-radius: 50%;
      color: #fff;
      font-size: 20px;
      cursor: pointer;
      transition: all 0.3s;
      z-index: 10;
    }

    .modal-close:hover {
      background: rgba(255,255,255,0.2);
      transform: rotate(90deg);
    }

    .modal-header {
      display: flex;
      gap: 2rem;
      padding: 2rem;
      background: rgba(204,255,0,0.05);
      border-bottom: 1px solid rgba(255,255,255,0.1);
    }

    .modal-header img {
      width: 150px;
      height: 150px;
      border-radius: 12px;
      object-fit: cover;
      border: 3px solid #ccff00;
    }

    .modal-header h2 {
      margin: 0 0 0.5rem 0;
      color: #ccff00;
      font-size: 28px;
    }

    .modal-header .gender {
      color: #4CAF50;
      font-size: 14px;
      margin: 0.5rem 0;
      font-weight: 600;
    }

    .modal-header .specialization {
      color: #fff;
      font-size: 18px;
      margin: 0.5rem 0;
    }

    .modal-header .rating {
      color: #ccc;
      font-size: 16px;
      margin: 0.5rem 0;
    }

    .modal-header .experience {
      color: #999;
    }

    .modal-body {
      padding: 2rem;
    }

    .detail-section {
      margin-bottom: 2rem;
    }

    .detail-section.highlight {
      background: rgba(255,193,7,0.05);
      padding: 1.5rem;
      border-radius: 12px;
      border-left: 4px solid #ffc107;
    }

    .detail-section h3 {
      color: #ccff00;
      font-size: 18px;
      margin-bottom: 1rem;
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }

    .detail-section p {
      color: #ccc;
      line-height: 1.6;
      margin: 0;
    }

    /* ✅ Price Section in Modal */
    .detail-section.price-section {
      background: rgba(76, 175, 80, 0.1);
      padding: 2rem;
      border-radius: 12px;
      border: 2px solid #4CAF50;
      text-align: center;
    }

    .detail-section.price-section h3 {
      color: #4CAF50;
      font-size: 20px;
    }

    .detail-section.price-section .price-highlight {
      color: #4CAF50;
      font-size: 32px;
      font-weight: 700;
      margin-top: 0.5rem;
    }

    .detail-section.price-section.no-price {
      background: rgba(153, 153, 153, 0.1);
      border-color: #999;
    }

    .detail-section.price-section.no-price h3 {
      color: #999;
    }

    .detail-section.price-section.no-price p {
      color: #999;
      font-size: 18px;
    }

    .tags {
      display: flex;
      flex-wrap: wrap;
      gap: 0.5rem;
    }

    .tag {
      padding: 6px 12px;
      background: rgba(204,255,0,0.1);
      border: 1px solid rgba(204,255,0,0.3);
      border-radius: 20px;
      color: #ccff00;
      font-size: 13px;
      font-weight: 600;
    }

    .tag.expert {
      background: rgba(255,193,7,0.15);
      border-color: rgba(255,193,7,0.5);
      color: #ffc107;
      font-weight: 700;
      font-size: 14px;
    }

    .tag.expert i {
      font-size: 11px;
    }

    .tag.cert {
      background: rgba(76,175,80,0.1);
      border-color: rgba(76,175,80,0.3);
      color: #4CAF50;
    }

    .achievements-list {
      list-style: none;
      padding: 0;
      margin: 0;
    }

    .achievements-list li {
      padding: 0.75rem;
      margin-bottom: 0.5rem;
      background: rgba(255,255,255,0.05);
      border-left: 3px solid #ccff00;
      border-radius: 4px;
      color: #ccc;
    }

    .achievements-list i {
      color: #ffc107;
      margin-right: 0.5rem;
    }

    .stats-section {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 1rem;
    }

    .stat-card {
      display: flex;
      align-items: center;
      gap: 1rem;
      padding: 1.5rem;
      background: rgba(204,255,0,0.05);
      border: 1px solid rgba(204,255,0,0.2);
      border-radius: 12px;
    }

    .stat-card i {
      font-size: 32px;
      color: #ccff00;
    }

    .stat-card h4 {
      margin: 0;
      color: #ccff00;
      font-size: 24px;
    }

    .stat-card p {
      margin: 0;
      color: #999;
      font-size: 14px;
    }

    .contact-section p {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.75rem;
      background: rgba(255,255,255,0.05);
      border-radius: 8px;
      margin-bottom: 0.5rem;
    }

    .contact-section i {
      color: #ccff00;
      width: 20px;
    }

    .modal-footer {
      padding: 1.5rem 2rem;
      border-top: 1px solid rgba(255,255,255,0.1);
      display: flex;
      justify-content: flex-end;
    }

    @media (max-width: 768px) {
      .modal-header {
        flex-direction: column;
        text-align: center;
      }

      .modal-header img {
        margin: 0 auto;
      }

      .stats-section {
        grid-template-columns: 1fr;
      }

      /* ✅ Responsive step 2 layout */
      .step2-container {
        grid-template-columns: 1fr;
        gap: 1.5rem;
      }

      .trainer-details-panel {
        position: static;
      }

      .slots-grid {
        grid-template-columns: repeat(auto-fill, minmax(140px, 1fr));
      }
    }
  `]
})
export class PtBookingComponent implements OnInit, OnDestroy {
  private apiUrl = environment.apiUrl;
  private cdr: ChangeDetectorRef;
  private authService = inject(AuthService);
  private refreshInterval: any; // ✅ Auto-refresh interval

  step = 1;
  trainers: Trainer[] = [];
  selectedTrainer: Trainer | null = null;
  selectedDate: string = '';
  minDate: string = '';
  timeSlots: TimeSlot[] = [];
  selectedSlot: TimeSlot | null = null;
  notes: string = '';
  phoneNumber: string = '';
  myBookings: Booking[] = [];

  // Rating form properties
  selectedRating: number = 0;
  reviewText: string = '';
  isSubmittingRating: boolean = false;
  currentRatingBookingId: number | null = null;

  // ✅ Trainer details modal
  showTrainerModal = false;
  selectedTrainerDetails: Trainer | null = null;

  loading = false;
  loadingSlots = false;
  loadingBookings = false;

  constructor(
    private http: HttpClient,
    cdr: ChangeDetectorRef,
    private ptAvailabilityService: PTAvailabilityService
  ) {
    this.cdr = cdr;
    const today = new Date();
    this.minDate = today.toISOString().split('T')[0];
  }

  ngOnInit() {
    this.loadTrainers();

    // Chỉ load bookings nếu user đã đăng nhập
    if (this.authService.isAuthenticated()) {
      this.loadMyBookings();

      // ✅ Auto-refresh bookings every 30 seconds for real-time updates
      this.refreshInterval = setInterval(() => {
        console.log('🔄 Auto-refreshing bookings...');
        this.loadMyBookings();
      }, 30000); // 30 seconds
    } else {
      console.log('⚠️ User not authenticated, skipping loadMyBookings');
      this.loadingBookings = false;
      this.myBookings = [];
    }
  }

  ngOnDestroy() {
    // ✅ Clean up interval to prevent memory leaks
    if (this.refreshInterval) {
      clearInterval(this.refreshInterval);
      console.log('🗑️ Cleared auto-refresh interval');
    }
  }

  loadTrainers() {
    console.log('🔵 loadTrainers called');
    this.loading = true;
    this.http.get<Trainer[]>(`${this.apiUrl}/PTBooking/trainers`).subscribe({
      next: (data) => {
        console.log('✅ Loaded trainers:', data.length);
        this.trainers = data;
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading trainers:', err);
        this.loading = false;
        this.cdr.detectChanges();
        alert('Không thể tải danh sách huấn luyện viên. Vui lòng thử lại!');
      }
    });
  }

  selectTrainer(trainer: Trainer) {
    this.selectedTrainer = trainer;
    // ✅ Auto-set today's date and load time slots immediately
    const today = new Date();
    this.selectedDate = today.toISOString().split('T')[0];
    this.loadTimeSlots();
  }

  nextStep() {
    if (this.selectedTrainer) {
      this.step = 2;
    }
  }

  prevStep() {
    this.step = 1;
    this.selectedDate = '';
    this.timeSlots = [];
    this.selectedSlot = null;
  }

  loadTimeSlots() {
    if (!this.selectedTrainer || !this.selectedDate) return;

    console.log('🔵 loadTimeSlots called');
    console.log('  - Trainer ID:', this.selectedTrainer.id);
    console.log('  - Trainer StaffId:', this.selectedTrainer.staffId);
    console.log('  - Trainer Name:', this.selectedTrainer.name);
    console.log('  - Selected Date:', this.selectedDate);
    
    // ✅ Use trainerId (NOT staffId) for PTBooking API
    const trainerId = this.selectedTrainer.id;
    console.log('  - Using Trainer ID for API call:', trainerId);
    console.log('  - Trainer has StaffId:', this.selectedTrainer.staffId);
    
    this.loadingSlots = true;
    
    // ✅ Send date as simple date string (YYYY-MM-DD) without timezone
    const dateString = this.selectedDate; // Already in YYYY-MM-DD format from input
    
    console.log('  - Date string for API:', dateString);

    // ✅ Use PTBooking API to get slots based on PT's schedule
    console.log('🌐 Calling API: /api/PTBooking/available-slots/' + trainerId);
    console.log('  - trainerId:', trainerId);
    console.log('  - date:', dateString);
    
    this.ptAvailabilityService.getAvailableSlots(trainerId, dateString).subscribe({
      next: (response) => {
        console.log('✅ API Response received:', response);
        console.log('  - Response is array:', Array.isArray(response));
        console.log('  - Available Slots count:', response?.length || 0);
        
        if (response && response.length > 0) {
          console.log('  - First slot:', response[0]);
        }
        
        // ✅ PTBooking API returns array of AvailableSlotDto directly
        this.timeSlots = response.map((slot: any) => ({
          date: new Date(slot.date),
          startTime: slot.startTime,
          endTime: slot.endTime,
          isAvailable: slot.isAvailable
        }));
        
        console.log('✅ Transformed time slots:', this.timeSlots.length);
        if (this.timeSlots.length > 0) {
          console.log('  - First transformed slot:', this.timeSlots[0]);
        }
        
        this.loadingSlots = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading time slots:', err);
        console.error('  - Status:', err.status);
        console.error('  - Error object:', err.error);
        console.error('  - Message:', err.message);
        
        this.loadingSlots = false;
        this.timeSlots = []; // Empty array if PT hasn't set availability
        this.cdr.detectChanges();
        
        if (err.status === 404 || (err.error && err.error.length === 0)) {
          alert('PT này chưa thiết lập lịch rảnh cho ngày đã chọn. Vui lòng chọn ngày khác hoặc liên hệ trực tiếp với PT.');
        } else {
          alert('Không thể tải lịch trống. Vui lòng thử lại!');
        }
      }
    });
  }

  selectSlot(slot: TimeSlot) {
    if (slot.isAvailable) {
      this.selectedSlot = slot;
    }
  }

  confirmBooking() {
    // Check authentication first
    if (!this.authService.isAuthenticated()) {
      alert('Vui lòng đăng nhập để đặt lịch!');
      return;
    }

    if (!this.selectedTrainer || !this.selectedDate || !this.selectedSlot || !this.phoneNumber) {
      alert('Vui lòng nhập số điện thoại liên hệ!');
      return;
    }

    const bookingData = {
      trainerId: this.selectedTrainer.id,
      bookingDate: this.selectedDate,
      startTime: this.selectedSlot.startTime,
      endTime: this.selectedSlot.endTime,
      notes: this.notes || null,
      phoneNumber: this.phoneNumber
    };

    this.http.post(`${this.apiUrl}/PTBooking`, bookingData).subscribe({
      next: () => {
        alert('Đặt lịch thành công! Huấn luyện viên sẽ liên hệ với bạn qua số điện thoại đã cung cấp.');
        this.resetForm();
        this.loadMyBookings();
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error creating booking:', err);
        if (err.status === 401) {
          alert('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại!');
        } else {
          alert('Không thể đặt lịch. Vui lòng thử lại!');
        }
      }
    });
  }

  loadMyBookings() {
    console.log('🔵 loadMyBookings called');
    this.loadingBookings = true;
    this.http.get<Booking[]>(`${this.apiUrl}/PTBooking/my-bookings`).subscribe({
      next: (data) => {
        console.log('✅ Loaded bookings:', data.length);
        this.myBookings = data;
        this.loadingBookings = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading bookings:', err);
        this.loadingBookings = false;

        // Nếu lỗi 401 (Unauthorized), không hiển thị alert
        // User có thể chưa đăng nhập hoặc chưa có bookings
        if (err.status !== 401) {
          console.warn('Failed to load bookings, but continuing...');
        }

        // Set empty array để không hiển thị loading spinner
        this.myBookings = [];
        this.cdr.detectChanges();
      }
    });
  }

  cancelBooking(booking: Booking) {
    // Check authentication first
    if (!this.authService.isAuthenticated()) {
      alert('Vui lòng đăng nhập để hủy lịch!');
      return;
    }

    // ✅ Check if booking is within 2 hours
    const bookingDateTime = new Date(booking.bookingDate);
    const [hours, minutes] = booking.startTime.split(':');
    bookingDateTime.setHours(parseInt(hours), parseInt(minutes));

    const now = new Date();
    const hoursUntilBooking = (bookingDateTime.getTime() - now.getTime()) / (1000 * 60 * 60);

    if (hoursUntilBooking < 2) {
      const minutesRemaining = Math.floor(hoursUntilBooking * 60);
      alert(`❌ Không thể hủy lịch trong vòng 2 giờ trước buổi tập!\n\n⏰ Thời gian còn lại: ${minutesRemaining} phút\n\n💡 Vui lòng liên hệ trực tiếp với PT nếu cần hủy gấp.`);
      return;
    }

    if (!confirm(`Bạn có chắc muốn hủy lịch hẹn này?\n\nPT: ${booking.trainerName}\nNgày: ${new Date(booking.bookingDate).toLocaleDateString('vi-VN')}\nGiờ: ${this.formatTime(booking.startTime)} - ${this.formatTime(booking.endTime)}`)) {
      return;
    }

    this.http.put(`${this.apiUrl}/PTBooking/${booking.id}/cancel`, {}).subscribe({
      next: () => {
        alert('✅ Đã hủy lịch hẹn thành công!');
        this.loadMyBookings();
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error cancelling booking:', err);
        if (err.status === 401) {
          alert('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại!');
        } else if (err.error?.message) {
          alert(`❌ ${err.error.message}`);
        } else {
          alert('Không thể hủy lịch. Vui lòng thử lại!');
        }
      }
    });
  }

  resetForm() {
    this.step = 1;
    this.selectedTrainer = null;
    this.selectedDate = '';
    this.timeSlots = [];
    this.selectedSlot = null;
    this.notes = '';
    this.phoneNumber = '';
  }

  formatTime(timeString: string): string {
    const parts = timeString.split(':');
    return `${parts[0]}:${parts[1]}`;
  }

  getStatusClass(status: string): string {
    return status.toLowerCase();
  }

  getStatusText(status: string): string {
    const statusMap: { [key: string]: string } = {
      'Pending': 'Chờ xác nhận',
      'Confirmed': 'Đã xác nhận',
      'Cancelled': 'Đã hủy',
      'Completed': 'Hoàn thành'
    };
    return statusMap[status] || status;
  }

  // ✅ Check if booking can be cancelled (must be > 2 hours before)
  canCancelBooking(booking: Booking): boolean {
    if (booking.status !== 'Pending') return false;

    const bookingDateTime = new Date(booking.bookingDate);
    const [hours, minutes] = booking.startTime.split(':');
    bookingDateTime.setHours(parseInt(hours), parseInt(minutes));

    const now = new Date();
    const hoursUntilBooking = (bookingDateTime.getTime() - now.getTime()) / (1000 * 60 * 60);

    return hoursUntilBooking >= 2;
  }

  // ✅ Get time remaining until booking
  getTimeUntilBooking(booking: Booking): string {
    const bookingDateTime = new Date(booking.bookingDate);
    const [hours, minutes] = booking.startTime.split(':');
    bookingDateTime.setHours(parseInt(hours), parseInt(minutes));

    const now = new Date();
    const msUntilBooking = bookingDateTime.getTime() - now.getTime();
    const hoursUntilBooking = msUntilBooking / (1000 * 60 * 60);

    if (hoursUntilBooking < 0) {
      return 'Đã qua';
    } else if (hoursUntilBooking < 1) {
      const minutesRemaining = Math.floor(hoursUntilBooking * 60);
      return `Còn ${minutesRemaining} phút`;
    } else if (hoursUntilBooking < 24) {
      return `Còn ${Math.floor(hoursUntilBooking)} giờ ${Math.floor((hoursUntilBooking % 1) * 60)} phút`;
    } else {
      const daysRemaining = Math.floor(hoursUntilBooking / 24);
      return `Còn ${daysRemaining} ngày`;
    }
  }

  // ✅ Get countdown percentage for visual indicator
  getCancelCountdownPercent(booking: Booking): number {
    const bookingDateTime = new Date(booking.bookingDate);
    const [hours, minutes] = booking.startTime.split(':');
    bookingDateTime.setHours(parseInt(hours), parseInt(minutes));

    const now = new Date();
    const hoursUntilBooking = (bookingDateTime.getTime() - now.getTime()) / (1000 * 60 * 60);

    // Show percentage based on 24 hours window
    const maxHours = 24;
    const percent = Math.min(100, Math.max(0, (hoursUntilBooking / maxHours) * 100));

    return percent;
  }

  // ✅ Trainer details modal methods
  viewTrainerDetails(trainer: Trainer): void {
    this.selectedTrainerDetails = trainer;
    this.showTrainerModal = true;
  }

  closeTrainerModal(): void {
    this.showTrainerModal = false;
  }

  selectTrainerFromModal(): void {
    if (this.selectedTrainerDetails) {
      this.selectedTrainer = this.selectedTrainerDetails;
      this.closeTrainerModal();
      this.nextStep();
    }
  }

  // ✅ Helper to split comma-separated strings
  splitString(str: string | null | undefined): string[] {
    if (!str) return [];
    return str.split(',').map(s => s.trim()).filter(s => s.length > 0);
  }

  // ✅ Format currency in Vietnamese format
  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(amount);
  }

  // Rating methods
  /**
   * Check if a booking can be rated
   * Must be Completed status and not already rated
   */
  canRate(booking: Booking): boolean {
    return booking.status === 'Completed' && !booking.hasRated;
  }

  /**
   * Handle star rating selection
   */
  selectRating(bookingId: number, stars: number): void {
    if (this.currentRatingBookingId === bookingId) {
      this.selectedRating = stars;
    }
  }

  /**
   * Show rating form for a booking
   */
  showRatingForm(bookingId: number): void {
    this.currentRatingBookingId = bookingId;
    this.selectedRating = 0;
    this.reviewText = '';
  }

  /**
   * Cancel rating form
   */
  cancelRating(): void {
    this.currentRatingBookingId = null;
    this.selectedRating = 0;
    this.reviewText = '';
  }

  /**
   * Submit rating for a booking
   */
  submitRating(bookingId: number): void {
    if (this.selectedRating === 0) {
      alert('Vui lòng chọn số sao đánh giá!');
      return;
    }

    if (!this.authService.isAuthenticated()) {
      alert('Vui lòng đăng nhập để đánh giá!');
      return;
    }

    this.isSubmittingRating = true;

    const ratingData = {
      rating: this.selectedRating,
      review: this.reviewText || null
    };

    this.http.post(`${this.apiUrl}/PTBooking/${bookingId}/rate`, ratingData).subscribe({
      next: (response: any) => {
        alert('✅ Cảm ơn bạn đã đánh giá! Đánh giá của bạn sẽ giúp cải thiện chất lượng dịch vụ.');
        this.isSubmittingRating = false;
        this.currentRatingBookingId = null;
        this.selectedRating = 0;
        this.reviewText = '';
        // Refresh bookings to show updated status
        this.loadMyBookings();
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error submitting rating:', err);
        this.isSubmittingRating = false;
        if (err.status === 401) {
          alert('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại!');
        } else if (err.error?.message) {
          alert(`❌ ${err.error.message}`);
        } else {
          alert('Không thể gửi đánh giá. Vui lòng thử lại!');
        }
      }
    });
  }
}
