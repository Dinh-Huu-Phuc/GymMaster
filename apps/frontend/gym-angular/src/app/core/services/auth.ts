import { Injectable, Inject, PLATFORM_ID } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { isPlatformBrowser } from '@angular/common';
import { environment } from '../../../environments/environment';
import { BehaviorSubject } from 'rxjs';

export interface User {
  userId?: string;
  name: string;
  email: string;
  phone?: string;
  role?: string;
  status: string;
  membershipId?: string;
  membershipType?: string;
  avatarUrl?: string;
}

export interface LoginRequest {
  emailOrMembershipId: string;
  password: string;
  rememberMe: boolean;
}

export interface RegisterRequest {
  fullName: string;
  phone: string;
  email: string;
  password: string;
  confirmPassword: string;
  membershipType: string;
  dateOfBirth: string; // Changed to string format YYYY-MM-DD
  gender: string;
}

export interface LoginResponse {
  success: boolean;
  message: string;
  data?: {
    userId: number;
    fullName: string;
    email: string;
    phone: string;
    membershipType: string;
    membershipId: string;
    status: string;
    membershipStartDate?: string;
    membershipEndDate?: string;
    role: string;
  };
  token?: string;
}

export interface RegisterResponse {
  success: boolean;
  message: string;
  user?: {
    userId: number;
    fullName: string;
    email: string;
    phone: string;
    membershipType: string;
    membershipId: string;
    status: string;
    membershipStartDate?: string;
    membershipEndDate?: string;
    role: string;
  };
  token?: string;
}

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private currentUser: User | null = null;
  private readonly STORAGE_KEY = 'gym_user';
  private readonly TOKEN_KEY = 'gym_token';
  private apiUrl = environment.apiUrl;
  
  // Avatar change notification - BehaviorSubject để giữ giá trị cuối cùng
  private avatarChangedSubject = new BehaviorSubject<number>(0);
  public avatarChanged$ = this.avatarChangedSubject.asObservable();

  constructor(
    private http: HttpClient,
    private router: Router, 
    @Inject(PLATFORM_ID) private platformId: Object
  ) {
    this.loadUserFromStorage();
  }
  
  // Notify components that avatar has changed
  notifyAvatarChanged(): void {
    console.log('📢 Broadcasting avatar change notification');
    // Increment counter để trigger change
    this.avatarChangedSubject.next(this.avatarChangedSubject.value + 1);
  }

  async login(emailOrMembershipId: string, password: string, rememberMe: boolean = false): Promise<boolean> {
    try {
      const loginRequest: LoginRequest = {
        emailOrMembershipId,
        password,
        rememberMe
      };

      const response = await this.http.post<LoginResponse>(`${this.apiUrl}/auth/login`, loginRequest).toPromise();

      if (response?.success && response.data && response.token) {
        const user: User = {
          userId: response.data.userId.toString(),
          name: response.data.fullName,
          email: response.data.email,
          phone: response.data.phone,
          role: response.data.role,
          status: response.data.status,
          membershipId: response.data.membershipId,
          membershipType: response.data.membershipType
        };
        
        this.setCurrentUser(user);
        this.setToken(response.token);
        
        // Preload profile data ngay sau khi login để cache sẵn
        if (isPlatformBrowser(this.platformId) && user.userId) {
          this.preloadProfileData(user.userId).catch(err => {
            console.warn('⚠️ Failed to preload profile data:', err);
            // Không throw error vì login đã thành công
          });
        }
        
        return true;
      }
      
      return false;
    } catch (error: any) {
      console.error('Login error:', error);
      
      // Handle specific error messages from backend
      if (error.error?.message) {
        throw new Error(error.error.message);
      }
      
      throw new Error('Có lỗi xảy ra trong quá trình đăng nhập');
    }
  }

  // Preload profile data sau khi login để cache sẵn
  private async preloadProfileData(userId: string): Promise<void> {
    try {
      console.log('🔄 Preloading profile data for user:', userId);
      const apiUrl = `${this.apiUrl}/Auth/profile/${userId}`;
      
      const profileData = await this.http.get<any>(apiUrl).toPromise();
      
      if (profileData && isPlatformBrowser(this.platformId)) {
        // Cache profile data
        localStorage.setItem(`profile_${userId}`, JSON.stringify(profileData));
        console.log('✅ Profile data preloaded and cached for user:', userId);
      }
    } catch (error) {
      console.error('❌ Failed to preload profile data:', error);
      throw error;
    }
  }

  isAdmin(): boolean {
    // Admin, SuperAdmin, and Staff roles (PT, Manager, Staff) have admin access
    return this.currentUser?.role === 'Admin' || 
           this.currentUser?.role === 'SuperAdmin' ||
           this.currentUser?.role === 'PT' ||
           this.currentUser?.role === 'Manager' ||
           this.currentUser?.role === 'Staff';
  }

  isMember(): boolean {
    return this.currentUser?.role === 'Member';
  }
  
  isStaff(): boolean {
    return this.currentUser?.role === 'PT' || 
           this.currentUser?.role === 'Manager' || 
           this.currentUser?.role === 'Staff';
  }

  async register(userData: RegisterRequest): Promise<boolean> {
    try {
      console.log('Calling register API with:', userData); // Debug log
      
      const response = await this.http.post<RegisterResponse>(`${this.apiUrl}/auth/register`, userData).toPromise();

      console.log('Register API response:', response); // Debug log

      if (response?.success && response.user && response.token) {
        const user: User = {
          userId: response.user.userId.toString(),
          name: response.user.fullName,
          email: response.user.email,
          phone: response.user.phone,
          role: response.user.role,
          status: response.user.status,
          membershipId: response.user.membershipId,
          membershipType: response.user.membershipType
        };
        
        this.setCurrentUser(user);
        this.setToken(response.token);
        
        return true;
      }
      
      return false;
    } catch (error: any) {
      console.error('Register error details:', error);
      
      // Handle specific error messages from backend
      if (error.error?.message) {
        throw new Error(error.error.message);
      }
      
      // Handle validation errors
      if (error.error?.errors) {
        const errorMessages = Object.values(error.error.errors).flat();
        throw new Error(errorMessages.join(', '));
      }
      
      // Handle status codes
      if (error.status === 400) {
        throw new Error('Thông tin đăng ký không hợp lệ');
      } else if (error.status === 0) {
        throw new Error('Không thể kết nối đến server');
      }
      
      throw new Error('Có lỗi xảy ra trong quá trình đăng ký');
    }
  }

  async forgotPassword(email: string): Promise<boolean> {
    try {
      const response = await this.http.post<{success: boolean, message: string}>(`${this.apiUrl}/auth/forgot-password`, { email }).toPromise();
      return response?.success || false;
    } catch (error: any) {
      console.error('Forgot password error:', error);
      if (error.error?.message) {
        throw new Error(error.error.message);
      }
      throw new Error('Có lỗi xảy ra trong quá trình gửi email reset mật khẩu');
    }
  }

  async resetPassword(token: string, newPassword: string, confirmPassword: string): Promise<boolean> {
    try {
      const response = await this.http.post<{success: boolean, message: string}>(`${this.apiUrl}/auth/reset-password`, {
        token,
        newPassword,
        confirmPassword
      }).toPromise();
      return response?.success || false;
    } catch (error: any) {
      console.error('Reset password error:', error);
      if (error.error?.message) {
        throw new Error(error.error.message);
      }
      throw new Error('Có lỗi xảy ra trong quá trình reset mật khẩu');
    }
  }

  logout(): void {
    // Get current user ID before clearing
    const currentUserId = this.currentUser?.userId;
    
    this.currentUser = null;
    if (isPlatformBrowser(this.platformId)) {
      localStorage.removeItem(this.STORAGE_KEY);
      localStorage.removeItem(this.TOKEN_KEY);
      localStorage.removeItem('gym_role'); // Xóa role khi logout
      
      // Clear profile cache for current user
      if (currentUserId) {
        localStorage.removeItem(`profile_${currentUserId}`);
        console.log('🗑️ Cleared profile cache for user:', currentUserId);
      }
      
      // Clear all profile caches
      Object.keys(localStorage).forEach(key => {
        if (key.startsWith('profile_')) {
          localStorage.removeItem(key);
        }
      });
      console.log('🗑️ Cleared all profile caches');
    }
    this.router.navigate(['/']);
  }

  getCurrentUser(): User | null {
    return this.currentUser;
  }

  isAuthenticated(): boolean {
    return this.currentUser !== null && this.getToken() !== null;
  }

  getToken(): string | null {
    if (isPlatformBrowser(this.platformId)) {
      return localStorage.getItem(this.TOKEN_KEY);
    }
    return null;
  }

  private setCurrentUser(user: User): void {
    this.currentUser = user;
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem(this.STORAGE_KEY, JSON.stringify(user));
      // Lưu role riêng để các component khác dễ truy cập
      if (user.role) {
        localStorage.setItem('gym_role', user.role);
      }
    }
  }

  private setToken(token: string): void {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem(this.TOKEN_KEY, token);
    }
  }

  private loadUserFromStorage(): void {
    if (isPlatformBrowser(this.platformId)) {
      const stored = localStorage.getItem(this.STORAGE_KEY);
      const token = localStorage.getItem(this.TOKEN_KEY);
      
      if (stored && token) {
        try {
          this.currentUser = JSON.parse(stored);
        } catch (error) {
          console.error('Error loading user from storage:', error);
          localStorage.removeItem(this.STORAGE_KEY);
          localStorage.removeItem(this.TOKEN_KEY);
        }
      }
    }
  }
  
  // Update current user data (for membership renewal, profile updates, etc.)
  updateCurrentUser(updates: Partial<User>): void {
    if (this.currentUser) {
      this.currentUser = { ...this.currentUser, ...updates };
      this.setCurrentUser(this.currentUser);
      console.log('✅ User data updated:', this.currentUser);
    }
  }
  
  // Refresh user profile from server
  async refreshUserProfile(): Promise<void> {
    if (!this.currentUser?.userId) {
      console.warn('⚠️ No user to refresh');
      return;
    }
    
    try {
      const response = await this.http.get<any>(`${this.apiUrl}/Auth/profile/${this.currentUser.userId}`).toPromise();
      
      if (response) {
        // Update user data with latest from server
        this.updateCurrentUser({
          membershipType: response.membershipType,
          membershipId: response.membershipId,
          status: response.status
        });
        
        console.log('✅ User profile refreshed from server');
      }
    } catch (error) {
      console.error('❌ Failed to refresh user profile:', error);
    }
  }
}
