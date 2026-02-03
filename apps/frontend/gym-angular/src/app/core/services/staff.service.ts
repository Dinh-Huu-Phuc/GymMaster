import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface StaffDto {
  staffId: number;
  fullName: string;
  username: string;
  email: string;
  phoneNumber?: string;
  role: string;
  status: string;
  permissions: string[];
  trainerId?: number;
  trainerName?: string;
  avatarUrl?: string;
  notes?: string;
  createdAt: string;
  updatedAt: string;
}

export interface CreateStaffDto {
  fullName: string;
  username: string;
  email: string;
  password: string;
  phoneNumber?: string;
  role: string;
  permissions: string[];
  trainerId?: number;
  avatarUrl?: string;
  notes?: string;
}

export interface UpdateStaffDto {
  fullName?: string;
  email?: string;
  phoneNumber?: string;
  role?: string;
  status?: string;
  permissions?: string[];
  trainerId?: number;
  avatarUrl?: string;
  notes?: string;
}

export interface StaffLoginDto {
  username: string;
  password: string;
}

export interface StaffLoginResponseDto {
  token: string;
  staff: StaffDto;
}

@Injectable({
  providedIn: 'root'
})
export class StaffService {
  private apiUrl = `${environment.apiUrl}/Staff`;

  constructor(private http: HttpClient) {}

  login(username: string, password: string): Observable<StaffLoginResponseDto> {
    return this.http.post<StaffLoginResponseDto>(`${this.apiUrl}/login`, { username, password });
  }

  getAllStaff(): Observable<StaffDto[]> {
    return this.http.get<StaffDto[]>(this.apiUrl);
  }

  getStaffById(id: number): Observable<StaffDto> {
    return this.http.get<StaffDto>(`${this.apiUrl}/${id}`);
  }

  createStaff(data: CreateStaffDto): Observable<StaffDto> {
    return this.http.post<StaffDto>(this.apiUrl, data);
  }

  updateStaff(id: number, data: UpdateStaffDto): Observable<StaffDto> {
    return this.http.put<StaffDto>(`${this.apiUrl}/${id}`, data);
  }

  deleteStaff(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }

  getCurrentStaff(): Observable<StaffDto> {
    return this.http.get<StaffDto>(`${this.apiUrl}/me`);
  }

  checkUsernameExists(username: string): Observable<{ exists: boolean }> {
    return this.http.get<{ exists: boolean }>(`${this.apiUrl}/check-username/${username}`);
  }

  checkEmailExists(email: string): Observable<{ exists: boolean }> {
    return this.http.get<{ exists: boolean }>(`${this.apiUrl}/check-email/${email}`);
  }

  // Helper methods for token management
  saveToken(token: string): void {
    localStorage.setItem('staff_token', token);
  }

  getToken(): string | null {
    return localStorage.getItem('staff_token');
  }

  removeToken(): void {
    localStorage.removeItem('staff_token');
  }

  isLoggedIn(): boolean {
    return !!this.getToken();
  }
}
