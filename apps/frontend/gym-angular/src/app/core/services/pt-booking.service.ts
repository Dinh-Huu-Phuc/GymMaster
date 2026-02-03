import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Trainer {
  id: number;
  name: string;
  specialization: string;
  bio: string;
  imageUrl?: string;
  yearsOfExperience: number;
  rating: number;
  isAvailable: boolean;
}

export interface PTBooking {
  id: number;
  userId: number;
  userName: string;
  trainerId: number;
  trainerName: string;
  bookingDate: string;
  startTime: string;
  endTime: string;
  status: string;
  notes?: string;
  createdAt: string;
}

export interface CreateBooking {
  trainerId: number;
  bookingDate: string;
  startTime: string;
  endTime: string;
  notes?: string;
}

export interface AvailableSlot {
  date: string;
  startTime: string;
  endTime: string;
  isAvailable: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class PTBookingService {
  private http = inject(HttpClient);
  private apiUrl = 'http://localhost:5171/api/PTBooking';

  getTrainers(): Observable<Trainer[]> {
    return this.http.get<Trainer[]>(`${this.apiUrl}/trainers`);
  }

  getMyBookings(): Observable<PTBooking[]> {
    return this.http.get<PTBooking[]>(`${this.apiUrl}/my-bookings`);
  }

  getAvailableSlots(trainerId: number, date: string): Observable<AvailableSlot[]> {
    return this.http.get<AvailableSlot[]>(
      `${this.apiUrl}/available-slots/${trainerId}?date=${date}`
    );
  }

  createBooking(booking: CreateBooking): Observable<PTBooking> {
    return this.http.post<PTBooking>(this.apiUrl, booking);
  }

  cancelBooking(id: number): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}/cancel`, {});
  }

  deleteBooking(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
