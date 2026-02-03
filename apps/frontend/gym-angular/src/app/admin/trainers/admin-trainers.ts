import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

interface Trainer {
  id: number;
  name: string;
  specialization: string;
  bio: string;
  imageUrl: string | null;
  yearsOfExperience: number;
  rating: number;
  isAvailable: boolean;
  hourlyRate?: number | null; // ✅ Giá theo buổi (VNĐ)
  staffId?: string | null; // ✅ Staff ID để liên kết
}

@Component({
  selector: 'app-admin-trainers',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, AdminSidebarComponent],
  template: `
    <div class="admin-layout">
      <!-- Shared Sidebar Component -->
      <app-admin-sidebar></app-admin-sidebar>
      
      <main class="admin-main">
        <header class="admin-header">
          <div>
            <h1>Quản lý Huấn luyện viên</h1>
            <p style="color: #999; margin-top: 0.5rem;">Tổng số: {{trainers.length}} huấn luyện viên</p>
          </div>
          <button class="btn-create-account" (click)="openCreateAccountModal()">
            <i class="fas fa-user-plus"></i>
            Tạo tài khoản PT
          </button>
        </header>
        
        <div class="content-container">
          <section class="section">
            <div class="section-header">
              <h2><i class="fas fa-dumbbell"></i> Danh sách Huấn luyện viên</h2>
              <button class="btn-add-trainer" (click)="openAddModal()">
                <i class="fas fa-plus"></i>
                Thêm PT mới
              </button>
            </div>
            
            <div *ngIf="loading" class="loading">
              <div class="loading-spinner"></div>
            </div>

            <div *ngIf="!loading && trainers.length === 0" class="empty-state">
              <i class="fas fa-user-tie"></i>
              <p>Chưa có huấn luyện viên nào</p>
            </div>

            <div *ngIf="!loading && trainers.length > 0" class="trainers-grid">
              <div *ngFor="let trainer of trainers" class="trainer-card">
                <div class="trainer-image">
                  <img [src]="trainer.imageUrl || 'https://via.placeholder.com/300x250?text=No+Image'" [alt]="trainer.name" />
                  <div class="trainer-rating">
                    <i class="fas fa-star"></i>
                    <span>{{trainer.rating}}</span>
                  </div>
                </div>
                <div class="trainer-info">
                  <h3>{{trainer.name}}</h3>
                  <p class="specialization">
                    <i class="fas fa-certificate"></i>
                    {{trainer.specialization}}
                  </p>
                  <p class="experience">
                    <i class="fas fa-clock"></i>
                    {{trainer.yearsOfExperience}} năm kinh nghiệm
                  </p>
                  <p class="bio" *ngIf="trainer.bio">
                    <i class="fas fa-info-circle"></i>
                    {{trainer.bio}}
                  </p>
                  <p class="availability" [ngClass]="getAvailabilityClass(trainer.isAvailable)">
                    <i class="fas fa-circle"></i>
                    {{getAvailabilityText(trainer.isAvailable)}}
                  </p>
                  <p class="hourly-rate" *ngIf="trainer.hourlyRate">
                    <i class="fas fa-money-bill-wave"></i>
                    {{formatCurrency(trainer.hourlyRate)}}/buổi
                  </p>
                  <p class="hourly-rate no-price" *ngIf="!trainer.hourlyRate">
                    <i class="fas fa-money-bill-wave"></i>
                    Chưa có giá
                  </p>
                  <div class="card-actions">
                    <button class="btn-edit" (click)="openEditModal(trainer)">
                      <i class="fas fa-edit"></i> Sửa
                    </button>
                    <button class="btn-delete" (click)="deleteTrainer(trainer)">
                      <i class="fas fa-trash"></i> Xóa
                    </button>
                  </div>
                </div>
              </div>
            </div>
          </section>
        </div>
      </main>
    </div>

    <!-- Create Account Modal -->
    <div class="modal" *ngIf="showCreateAccountModal" (click)="closeCreateAccountModal()">
      <div class="modal-content" (click)="$event.stopPropagation()">
        <button class="btn-close" (click)="closeCreateAccountModal()">
          <i class="fas fa-times"></i>
        </button>
        
        <div class="modal-header">
          <h2>Tạo tài khoản PT</h2>
        </div>

        <div class="modal-body">
          <form class="edit-form">
            <div class="form-group">
              <label>Họ và tên:</label>
              <input type="text" [(ngModel)]="newAccount.fullName" name="fullName" class="form-input" placeholder="Nhập họ tên đầy đủ" />
            </div>

            <div class="form-group">
              <label>Email:</label>
              <input type="email" [(ngModel)]="newAccount.email" name="email" class="form-input" placeholder="example@gmail.com" />
            </div>

            <div class="form-group">
              <label>Số điện thoại:</label>
              <input type="tel" [(ngModel)]="newAccount.phoneNumber" name="phoneNumber" class="form-input" placeholder="0901234567" />
            </div>

            <div class="form-group">
              <label>Mật khẩu:</label>
              <input type="password" [(ngModel)]="newAccount.password" name="password" class="form-input" placeholder="Tối thiểu 6 ký tự" />
            </div>

            <div class="form-group">
              <label>Xác nhận mật khẩu:</label>
              <input type="password" [(ngModel)]="newAccount.confirmPassword" name="confirmPassword" class="form-input" placeholder="Nhập lại mật khẩu" />
            </div>

            <div class="info-box">
              <i class="fas fa-info-circle"></i>
              <p>Tài khoản sẽ được tạo với vai trò PT. Sau khi tạo, bạn có thể thêm thông tin chi tiết PT trong danh sách bên dưới.</p>
            </div>

            <div class="form-actions">
              <button type="button" class="btn-cancel" (click)="closeCreateAccountModal()">
                Hủy
              </button>
              <button type="button" class="btn-save" (click)="createAccount()" [disabled]="creatingAccount">
                <i class="fas fa-user-plus"></i>
                {{ creatingAccount ? 'Đang tạo...' : 'Tạo tài khoản' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Edit Trainer Modal -->
    <div class="modal" *ngIf="selectedTrainer" (click)="closeEditModal()">
      <div class="modal-content" (click)="$event.stopPropagation()">
        <button class="btn-close" (click)="closeEditModal()">
          <i class="fas fa-times"></i>
        </button>
        
        <div class="modal-header">
          <h2>{{isAddMode ? 'Thêm PT mới' : 'Sửa thông tin PT'}}</h2>
        </div>

        <div class="modal-body">
          <form class="edit-form">
            <div class="form-group">
              <label>Tên PT:</label>
              <input type="text" [(ngModel)]="selectedTrainer.name" name="name" class="form-input" />
            </div>

            <div class="form-group">
              <label>Chuyên môn:</label>
              <input type="text" [(ngModel)]="selectedTrainer.specialization" name="specialization" class="form-input" />
            </div>

            <div class="form-group">
              <label>Giới thiệu:</label>
              <textarea [(ngModel)]="selectedTrainer.bio" name="bio" class="form-textarea" rows="3"></textarea>
            </div>

            <div class="form-row">
              <div class="form-group">
                <label>Kinh nghiệm (năm):</label>
                <input type="number" [(ngModel)]="selectedTrainer.yearsOfExperience" name="experience" class="form-input" min="0" />
              </div>

              <div class="form-group">
                <label>Staff ID:</label>
                <input type="text" [(ngModel)]="selectedTrainer.staffId" name="staffId" class="form-input" placeholder="Nhập Staff ID để liên kết" />
              </div>
            </div>

            <div class="form-group">
              <label>Trạng thái:</label>
              <select [(ngModel)]="selectedTrainer.isAvailable" name="available" class="form-select">
                <option [ngValue]="true">Sẵn sàng</option>
                <option [ngValue]="false">Không khả dụng</option>
              </select>
            </div>

            <div class="form-group">
              <label>Giá theo buổi (VNĐ):</label>
              <input 
                type="number" 
                [(ngModel)]="selectedTrainer.hourlyRate" 
                name="hourlyRate" 
                class="form-input" 
                min="0"
                step="1000"
                placeholder="Nhập giá theo buổi (VD: 200000)" />
              <p class="form-hint">Để trống nếu chưa có giá</p>
            </div>

            <div class="form-group">
              <label>Ảnh PT:</label>
              <div class="image-upload-section">
                <div class="current-image" *ngIf="selectedTrainer.imageUrl">
                  <img [src]="selectedTrainer.imageUrl" alt="Current image" />
                </div>
                <input 
                  type="file" 
                  #fileInput
                  (change)="onFileSelected($event)" 
                  accept="image/*"
                  class="file-input"
                  id="trainerImageInput"
                />
                <label for="trainerImageInput" class="file-label">
                  <i class="fas fa-upload"></i>
                  {{ uploadingImage ? 'Đang tải...' : 'Chọn ảnh từ máy tính' }}
                </label>
                <p class="file-hint">Chọn ảnh JPG, PNG (tối đa 5MB)</p>
              </div>
            </div>

            <div class="form-actions">
              <button type="button" class="btn-cancel" (click)="closeEditModal()">
                Hủy
              </button>
              <button type="button" class="btn-save" (click)="saveTrainer()" [disabled]="uploadingImage">
                <i class="fas fa-save"></i>
                {{ uploadingImage ? 'Đang tải ảnh...' : (isAddMode ? 'Thêm PT' : 'Lưu thay đổi') }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>
  `,
  styles: [`
    @import '../dashboard/admin-dashboard.css';
    
    .content-container {
      padding: 2rem;
      max-width: 1600px;
      margin: 0 auto;
    }
    
    .section {
      background: rgba(255,255,255,0.05);
      border-radius: 12px;
      padding: 2rem;
    }

    .section-header {
      margin-bottom: 2rem;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    
    .section h2 {
      margin: 0;
      font-size: 24px;
      color: #fff;
    }
    
    .section h2 i {
      margin-right: 10px;
      color: #ccff00;
    }
    
    .loading {
      display: flex;
      justify-content: center;
      align-items: center;
      padding: 4rem;
      min-height: 300px;
    }

    .loading-spinner {
      width: 50px;
      height: 50px;
      border: 4px solid rgba(204, 255, 0, 0.1);
      border-top-color: #ccff00;
      border-radius: 50%;
      animation: spin 1s linear infinite;
    }

    @keyframes spin {
      from { transform: rotate(0deg); }
      to { transform: rotate(360deg); }
    }

    .empty-state {
      text-align: center;
      padding: 4rem;
      color: #666;
    }

    .empty-state i {
      font-size: 64px;
      margin-bottom: 1rem;
      opacity: 0.5;
    }

    .trainers-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: 2rem;
    }

    .trainer-card {
      background: rgba(255,255,255,0.05);
      border-radius: 12px;
      overflow: hidden;
      transition: all 0.3s;
      border: 1px solid rgba(255,255,255,0.1);
    }

    .trainer-card:hover {
      transform: translateY(-5px);
      box-shadow: 0 10px 30px rgba(204, 255, 0, 0.2);
      border-color: #ccff00;
    }

    .trainer-image {
      position: relative;
      width: 100%;
      height: 250px;
      overflow: hidden;
    }

    .trainer-image img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }

    .trainer-rating {
      position: absolute;
      top: 10px;
      right: 10px;
      background: rgba(0,0,0,0.8);
      padding: 5px 12px;
      border-radius: 20px;
      display: flex;
      align-items: center;
      gap: 5px;
      color: #ccff00;
      font-weight: 600;
    }

    .trainer-rating i {
      color: #ffd700;
    }

    .trainer-info {
      padding: 1.5rem;
    }

    .trainer-info h3 {
      margin: 0 0 1rem 0;
      color: #ccff00;
      font-size: 20px;
    }

    .trainer-info p {
      margin: 0.5rem 0;
      color: #ccc;
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 14px;
    }

    .trainer-info p i {
      color: #ccff00;
      width: 16px;
    }

    .specialization {
      font-weight: 600;
    }

    .bio {
      font-size: 13px;
      color: #999;
      font-style: italic;
      max-width: 100%;
      overflow: hidden;
      text-overflow: ellipsis;
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
    }

    .availability {
      margin-top: 1rem;
      padding-top: 1rem;
      border-top: 1px solid rgba(255,255,255,0.1);
      font-weight: 600;
    }

    .availability.available {
      color: #4CAF50;
    }

    .availability.available i {
      color: #4CAF50;
    }

    .availability.busy {
      color: #ff9800;
    }

    .availability.busy i {
      color: #ff9800;
    }

    .availability.unavailable {
      color: #f44336;
    }

    .availability.unavailable i {
      color: #f44336;
    }

    .hourly-rate {
      color: #4CAF50;
      font-weight: 600;
      font-size: 15px;
      display: flex;
      align-items: center;
      gap: 8px;
      margin-top: 0.5rem;
      padding-top: 0.5rem;
      border-top: 1px solid rgba(255,255,255,0.1);
    }

    .hourly-rate.no-price {
      color: #999;
      font-weight: 400;
    }

    .hourly-rate i {
      color: #4CAF50;
    }

    .hourly-rate.no-price i {
      color: #999;
    }

    .form-hint {
      font-size: 12px;
      color: #999;
      margin: 0.25rem 0 0 0;
    }

    .btn-edit {
      flex: 1;
      padding: 10px;
      background: #ccff00;
      color: #000;
      border: none;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 8px;
      font-size: 14px;
    }

    .btn-edit:hover {
      background: #b3e600;
      transform: translateY(-2px);
    }

    .btn-delete {
      flex: 1;
      padding: 10px;
      background: rgba(244, 67, 54, 0.2);
      color: #f44336;
      border: 1px solid #f44336;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 8px;
      font-size: 14px;
    }

    .btn-delete:hover {
      background: #f44336;
      color: #fff;
      transform: translateY(-2px);
    }

    .card-actions {
      display: flex;
      gap: 0.5rem;
      margin-top: 1rem;
    }

    .btn-add-trainer {
      padding: 10px 20px;
      background: #ccff00;
      color: #000;
      border: none;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 14px;
      white-space: nowrap;
    }

    .btn-add-trainer:hover {
      background: #b3e600;
      transform: translateY(-2px);
    }

    .admin-header {
      margin-bottom: 2rem;
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 2rem;
    }

    .admin-header > div {
      flex: 1;
    }

    .admin-header h1 {
      margin: 0 0 0.5rem 0;
    }

    .btn-create-account {
      padding: 10px 20px;
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      color: #fff;
      border: none;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 13px;
      white-space: nowrap;
      box-shadow: 0 4px 15px rgba(102, 126, 234, 0.4);
    }

    .btn-create-account:hover {
      transform: translateY(-2px);
      box-shadow: 0 6px 20px rgba(102, 126, 234, 0.6);
    }

    .btn-create-account i {
      font-size: 14px;
    }

    .info-box {
      background: rgba(102, 126, 234, 0.1);
      border: 1px solid rgba(102, 126, 234, 0.3);
      border-radius: 8px;
      padding: 1rem;
      display: flex;
      gap: 12px;
      align-items: flex-start;
    }

    .info-box i {
      color: #667eea;
      font-size: 20px;
      margin-top: 2px;
    }

    .info-box p {
      margin: 0;
      color: #ccc;
      font-size: 13px;
      line-height: 1.5;
    }

    /* Modal */
    .modal {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      bottom: 0;
      background: rgba(0,0,0,0.9);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 2rem;
      overflow-y: auto;
    }

    .modal-content {
      background: #1a1a1a;
      border-radius: 12px;
      max-width: 600px;
      width: 100%;
      max-height: 90vh;
      overflow-y: auto;
      position: relative;
    }

    .btn-close {
      position: sticky;
      top: 1rem;
      right: 1rem;
      float: right;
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

    .btn-close:hover {
      background: #f44336;
      transform: rotate(90deg);
    }

    .modal-header {
      padding: 2rem;
      border-bottom: 1px solid rgba(255,255,255,0.1);
    }

    .modal-header h2 {
      color: #ccff00;
      margin: 0;
    }

    .modal-body {
      padding: 2rem;
    }

    .edit-form {
      display: flex;
      flex-direction: column;
      gap: 1.5rem;
    }

    .form-group {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .form-group label {
      color: #ccff00;
      font-weight: 600;
      font-size: 14px;
    }

    .form-input, .form-textarea, .form-select {
      padding: 10px;
      background: rgba(255,255,255,0.05);
      border: 1px solid rgba(255,255,255,0.2);
      border-radius: 8px;
      color: #fff;
      font-size: 14px;
    }

    .form-input:focus, .form-textarea:focus, .form-select:focus {
      outline: none;
      border-color: #ccff00;
      background: rgba(255,255,255,0.08);
    }

    .form-textarea {
      resize: vertical;
      min-height: 80px;
    }

    .form-row {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1rem;
    }

    .image-upload-section {
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    .current-image {
      width: 100%;
      height: 200px;
      border-radius: 8px;
      overflow: hidden;
      border: 2px solid rgba(255,255,255,0.1);
    }

    .current-image img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }

    .file-input {
      display: none;
    }

    .file-label {
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 10px;
      padding: 12px;
      background: rgba(204, 255, 0, 0.1);
      border: 2px dashed #ccff00;
      border-radius: 8px;
      color: #ccff00;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
    }

    .file-label:hover {
      background: rgba(204, 255, 0, 0.2);
      border-color: #b3e600;
    }

    .file-hint {
      font-size: 12px;
      color: #999;
      margin: 0;
    }

    .form-actions {
      display: flex;
      gap: 1rem;
      margin-top: 1rem;
    }

    .btn-cancel, .btn-save {
      flex: 1;
      padding: 12px;
      border: none;
      border-radius: 8px;
      font-weight: 600;
      font-size: 14px;
      cursor: pointer;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 8px;
    }

    .btn-cancel {
      background: rgba(255,255,255,0.1);
      color: #fff;
    }

    .btn-cancel:hover {
      background: rgba(255,255,255,0.2);
    }

    .btn-save {
      background: #ccff00;
      color: #000;
    }

    .btn-save:hover:not(:disabled) {
      background: #b3e600;
      transform: translateY(-2px);
    }

    .btn-save:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }
  `]
})
export class AdminTrainersComponent implements OnInit {
  private apiUrl = environment.apiUrl;
  
  // Static cache
  private static cachedTrainers: Trainer[] = [];
  private static dataLoaded = false;
  
  trainers: Trainer[] = [];
  selectedTrainer: Trainer | null = null;
  loading = true;
  uploadingImage = false;
  isAddMode = false;
  
  // Create account modal
  showCreateAccountModal = false;
  creatingAccount = false;
  newAccount = {
    fullName: '',
    email: '',
    phoneNumber: '',
    password: '',
    confirmPassword: ''
  };

  constructor(private http: HttpClient, private cdr: ChangeDetectorRef) {}

  ngOnInit() {
    console.log('🏋️ AdminTrainersComponent initialized');
    
    if (AdminTrainersComponent.dataLoaded) {
      this.trainers = AdminTrainersComponent.cachedTrainers;
      this.loading = false;
      console.log('✅ Using cached trainers:', this.trainers.length);
      this.cdr.detectChanges();
    } else {
      console.log('📥 Loading trainers from API...');
      this.loadTrainers();
    }
  }

  loadTrainers() {
    this.loading = true;
    console.log('📡 Fetching trainers...');
    
    this.http.get<Trainer[]>(`${this.apiUrl}/PTBooking/trainers/all`).subscribe({
      next: (data) => {
        console.log('✅ Trainers loaded:', data.length);
        this.trainers = data;
        AdminTrainersComponent.cachedTrainers = this.trainers;
        AdminTrainersComponent.dataLoaded = true;
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading trainers:', err);
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  openEditModal(trainer: Trainer) {
    // Create a copy to avoid modifying the original until save
    this.selectedTrainer = { ...trainer };
    this.isAddMode = false;
  }

  openAddModal() {
    // Create a new empty trainer
    this.selectedTrainer = {
      id: 0,
      name: '',
      specialization: '',
      bio: '',
      imageUrl: null,
      yearsOfExperience: 0,
      rating: 5.0,
      isAvailable: true,
      staffId: null
    };
    this.isAddMode = true;
  }

  closeEditModal() {
    this.selectedTrainer = null;
    this.uploadingImage = false;
    this.isAddMode = false;
  }

  onFileSelected(event: any) {
    const file = event.target.files[0];
    if (!file) return;

    // Validate file type
    if (!file.type.startsWith('image/')) {
      alert('Vui lòng chọn file ảnh!');
      return;
    }

    // Validate file size (5MB)
    if (file.size > 5 * 1024 * 1024) {
      alert('Kích thước ảnh không được vượt quá 5MB!');
      return;
    }

    // Upload image
    this.uploadingImage = true;
    const formData = new FormData();
    formData.append('file', file);

    console.log('📤 Uploading image...');

    this.http.post<{ url: string }>(`${this.apiUrl}/File/upload`, formData).subscribe({
      next: (response) => {
        console.log('✅ Upload response:', response);
        if (this.selectedTrainer) {
          this.selectedTrainer.imageUrl = response.url;
          console.log('✅ Image URL set:', response.url);
        }
        this.uploadingImage = false;
        this.cdr.detectChanges();
        
        // Reset file input
        event.target.value = '';
      },
      error: (err) => {
        console.error('❌ Error uploading image:', err);
        alert('Không thể tải ảnh lên. Vui lòng thử lại!');
        this.uploadingImage = false;
        this.cdr.detectChanges();
        
        // Reset file input
        event.target.value = '';
      }
    });
  }

  saveTrainer() {
    if (!this.selectedTrainer) return;

    // Validate required fields
    if (!this.selectedTrainer.name || !this.selectedTrainer.specialization) {
      alert('Vui lòng nhập tên và chuyên môn của PT!');
      return;
    }

    // Validate HourlyRate
    if (this.selectedTrainer.hourlyRate !== null && 
        this.selectedTrainer.hourlyRate !== undefined) {
      if (this.selectedTrainer.hourlyRate <= 0) {
        alert('Giá theo buổi phải là số dương!');
        return;
      }
      // Round to 2 decimal places
      this.selectedTrainer.hourlyRate = Math.round(
        this.selectedTrainer.hourlyRate * 100
      ) / 100;
    }

    console.log('💾 Saving trainer:', this.selectedTrainer);

    if (this.isAddMode) {
      // Create new trainer
      const createDto = {
        name: this.selectedTrainer.name,
        specialization: this.selectedTrainer.specialization,
        bio: this.selectedTrainer.bio,
        imageUrl: this.selectedTrainer.imageUrl,
        yearsOfExperience: this.selectedTrainer.yearsOfExperience,
        rating: this.selectedTrainer.rating,
        isAvailable: this.selectedTrainer.isAvailable,
        hourlyRate: this.selectedTrainer.hourlyRate,
        staffId: this.selectedTrainer.staffId
      };

      console.log('📤 Create DTO:', createDto);

      this.http.post<Trainer>(`${this.apiUrl}/PTBooking/trainers`, createDto).subscribe({
        next: (newTrainer) => {
          console.log('✅ Trainer created successfully:', newTrainer);
          
          // Add to the list
          this.trainers.push(newTrainer);
          
          // Update cache
          AdminTrainersComponent.cachedTrainers = this.trainers;
          
          // Force change detection
          this.cdr.detectChanges();
          
          alert('Đã thêm PT mới thành công!');
          this.closeEditModal();
        },
        error: (err) => {
          console.error('❌ Error creating trainer:', err);
          console.error('❌ Error details:', err.error);
          console.error('❌ Status:', err.status);
          
          if (err.status === 405) {
            alert('Lỗi: Backend chưa được khởi động lại!\n\nVui lòng khởi động lại backend server để endpoint thêm PT hoạt động.');
          } else {
            alert('Không thể thêm PT mới. Vui lòng thử lại!');
          }
        }
      });
    } else {
      // Update existing trainer
      const updateDto = {
        name: this.selectedTrainer.name,
        specialization: this.selectedTrainer.specialization,
        bio: this.selectedTrainer.bio,
        imageUrl: this.selectedTrainer.imageUrl,
        yearsOfExperience: this.selectedTrainer.yearsOfExperience,
        rating: this.selectedTrainer.rating,
        isAvailable: this.selectedTrainer.isAvailable,
        hourlyRate: this.selectedTrainer.hourlyRate,
        staffId: this.selectedTrainer.staffId
      };

      console.log('📤 Update DTO:', updateDto);

      this.http.put(`${this.apiUrl}/PTBooking/trainers/${this.selectedTrainer.id}`, updateDto).subscribe({
        next: () => {
          console.log('✅ Trainer updated successfully');
          
          // Update the trainer in the list
          const index = this.trainers.findIndex(t => t.id === this.selectedTrainer!.id);
          if (index !== -1) {
            this.trainers[index] = { ...this.selectedTrainer! };
            console.log('✅ Updated trainer in list:', this.trainers[index]);
          }
          
          // Update cache
          AdminTrainersComponent.cachedTrainers = this.trainers;
          
          // Force change detection
          this.cdr.detectChanges();
          
          alert('Đã cập nhật thông tin PT thành công!');
          this.closeEditModal();
        },
        error: (err) => {
          console.error('❌ Error updating trainer:', err);
          console.error('❌ Error details:', err.error);
          console.error('❌ Status:', err.status);
          
          if (err.status === 405) {
            alert('Lỗi: Backend chưa được khởi động lại!\n\nVui lòng khởi động lại backend server để endpoint cập nhật PT hoạt động.');
          } else {
            alert('Không thể cập nhật thông tin PT. Vui lòng thử lại!');
          }
        }
      });
    }
  }

  deleteTrainer(trainer: Trainer) {
    if (!confirm(`Bạn có chắc chắn muốn xóa PT "${trainer.name}"?\n\nLưu ý: Không thể xóa PT nếu đã có lịch đặt.`)) {
      return;
    }

    console.log('🗑️ Deleting trainer:', trainer.id);

    this.http.delete(`${this.apiUrl}/PTBooking/trainers/${trainer.id}`).subscribe({
      next: () => {
        console.log('✅ Trainer deleted successfully');
        
        // Remove from the list
        this.trainers = this.trainers.filter(t => t.id !== trainer.id);
        
        // Update cache
        AdminTrainersComponent.cachedTrainers = this.trainers;
        
        // Force change detection
        this.cdr.detectChanges();
        
        alert('Đã xóa PT thành công!');
      },
      error: (err) => {
        console.error('❌ Error deleting trainer:', err);
        console.error('❌ Error details:', err.error);
        console.error('❌ Status:', err.status);
        
        if (err.status === 400) {
          alert('Không thể xóa PT này vì đã có lịch đặt!');
        } else if (err.status === 405) {
          alert('Lỗi: Backend chưa được khởi động lại!\n\nVui lòng khởi động lại backend server để endpoint xóa PT hoạt động.');
        } else {
          alert('Không thể xóa PT. Vui lòng thử lại!');
        }
      }
    });
  }

  getAvailabilityClass(isAvailable: boolean): string {
    return isAvailable ? 'available' : 'unavailable';
  }

  getAvailabilityText(isAvailable: boolean): string {
    return isAvailable ? 'Sẵn sàng' : 'Không khả dụng';
  }

  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(amount);
  }

  openCreateAccountModal() {
    this.showCreateAccountModal = true;
    // Reset form
    this.newAccount = {
      fullName: '',
      email: '',
      phoneNumber: '',
      password: '',
      confirmPassword: ''
    };
  }

  closeCreateAccountModal() {
    this.showCreateAccountModal = false;
    this.creatingAccount = false;
  }

  createAccount() {
    // Validate
    if (!this.newAccount.fullName || !this.newAccount.email || !this.newAccount.phoneNumber || !this.newAccount.password) {
      alert('Vui lòng điền đầy đủ thông tin!');
      return;
    }

    // Validate email
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!emailRegex.test(this.newAccount.email)) {
      alert('Email không hợp lệ!');
      return;
    }

    // Validate phone
    const phoneRegex = /^[0-9]{10}$/;
    if (!phoneRegex.test(this.newAccount.phoneNumber)) {
      alert('Số điện thoại phải có 10 chữ số!');
      return;
    }

    // Validate password
    if (this.newAccount.password.length < 6) {
      alert('Mật khẩu phải có ít nhất 6 ký tự!');
      return;
    }

    // Validate confirm password
    if (this.newAccount.password !== this.newAccount.confirmPassword) {
      alert('Mật khẩu xác nhận không khớp!');
      return;
    }

    this.creatingAccount = true;

    const registerDto = {
      fullName: this.newAccount.fullName,
      email: this.newAccount.email,
      phoneNumber: this.newAccount.phoneNumber,
      password: this.newAccount.password,
      role: 'PT' // Set role as PT
    };

    console.log('📤 Creating PT account:', registerDto);

    this.http.post(`${this.apiUrl}/Auth/register`, registerDto).subscribe({
      next: (response: any) => {
        console.log('✅ PT account created successfully:', response);
        alert(`Tài khoản PT đã được tạo thành công!\n\nEmail: ${this.newAccount.email}\nMật khẩu: ${this.newAccount.password}\n\nVui lòng lưu lại thông tin này để đăng nhập.`);
        this.closeCreateAccountModal();
      },
      error: (err) => {
        console.error('❌ Error creating PT account:', err);
        
        if (err.status === 400 && err.error?.message) {
          alert(`Lỗi: ${err.error.message}`);
        } else if (err.status === 400) {
          alert('Email hoặc số điện thoại đã được sử dụng!');
        } else {
          alert('Không thể tạo tài khoản. Vui lòng thử lại!');
        }
        
        this.creatingAccount = false;
      }
    });
  }
}
