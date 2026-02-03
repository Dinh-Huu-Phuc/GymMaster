import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface PTAvailability {
  id: number;
  staffId: number;
  staffName?: string;
  dayOfWeek: number;
  dayOfWeekName?: string;
  startTime: string;
  endTime: string;
  startTimeFormatted?: string;
  endTimeFormatted?: string;
  isAvailable: boolean;
}

export interface CreatePTAvailability {
  staffId: number;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  isAvailable: boolean;
}

export interface UpdatePTAvailability {
  startTime: string;
  endTime: string;
  isAvailable: boolean;
}

export interface TimeSlot {
  startTime: string;
  endTime: string;
  startTimeFormatted?: string;
  endTimeFormatted?: string;
  isBooked: boolean;
}

export interface PTAvailableSlots {
  staffId: number;
  staffName?: string;
  date: string;
  availableSlots: TimeSlot[];
}

@Injectable({
  providedIn: 'root'
})
export class PTAvailabilityService {
  private apiUrl = 'http://localhost:5171/api/PTAvailability';

  constructor(private http: HttpClient) {}

  // Get all availability for a staff member
  getStaffAvailability(staffId: number): Observable<PTAvailability[]> {
    return this.http.get<PTAvailability[]>(`${this.apiUrl}/staff/${staffId}`);
  }

  // Get availability for a specific day
  getStaffAvailabilityByDay(staffId: number, dayOfWeek: number): Observable<PTAvailability[]> {
    return this.http.get<PTAvailability[]>(`${this.apiUrl}/staff/${staffId}/day/${dayOfWeek}`);
  }

  // Get available time slots for booking (using PTBooking API)
  getAvailableSlots(trainerId: number, date: string): Observable<any> {
    // ✅ Use PTBooking API instead of PTAvailability
    const bookingApiUrl = 'http://localhost:5171/api/PTBooking';
    return this.http.get<any>(`${bookingApiUrl}/available-slots/${trainerId}`, {
      params: { date }
    });
  }

  // Create new availability
  createAvailability(data: CreatePTAvailability): Observable<PTAvailability> {
    return this.http.post<PTAvailability>(this.apiUrl, data);
  }

  // Update availability
  updateAvailability(id: number, data: UpdatePTAvailability): Observable<any> {
    return this.http.put(`${this.apiUrl}/${id}`, data);
  }

  // Delete availability
  deleteAvailability(id: number): Observable<any> {
    return this.http.delete(`${this.apiUrl}/${id}`);
  }

  // Get all trainers with availability status
  getAllTrainersAvailability(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/all-trainers`);
  }

  // Get all PT availabilities (for SuperAdmin)
  getAllAvailabilities(): Observable<PTAvailability[]> {
    return this.http.get<PTAvailability[]>(`${this.apiUrl}/all`);
  }

  // Helper: Get day name in Vietnamese
  getDayName(dayOfWeek: number): string {
    const days = ['Chủ nhật', 'Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7'];
    return days[dayOfWeek] || '';
  }

  // Helper: Format time
  formatTime(time: string): string {
    if (!time) return '';
    const parts = time.split(':');
    return `${parts[0]}:${parts[1]}`;
  }
}
