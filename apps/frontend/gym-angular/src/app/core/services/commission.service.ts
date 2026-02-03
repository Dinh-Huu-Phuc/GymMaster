import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CommissionDto,
  CommissionDetail,
  CommissionByPT,
  CommissionByMonth,
  CommissionFilter
} from '../models/commission.models';

@Injectable({ providedIn: 'root' })
export class CommissionService {
  private apiUrl = `${environment.apiUrl}/Commissions`;

  constructor(private http: HttpClient) {}

  completeBooking(bookingId: number): Observable<CommissionDto> {
    return this.http.post<CommissionDto>(`${this.apiUrl}/complete-booking/${bookingId}`, {});
  }

  getCommissionReport(filter: CommissionFilter): Observable<CommissionDetail[]> {
    const params = this.buildFilterParams(filter);
    return this.http.get<CommissionDetail[]>(`${this.apiUrl}/report`, { params });
  }

  getCommissionSummaryByPT(filter: CommissionFilter): Observable<CommissionByPT[]> {
    const params = this.buildFilterParams(filter);
    return this.http.get<CommissionByPT[]>(`${this.apiUrl}/summary/by-pt`, { params });
  }

  getCommissionSummaryByMonth(filter: CommissionFilter): Observable<CommissionByMonth[]> {
    const params = this.buildFilterParams(filter);
    return this.http.get<CommissionByMonth[]>(`${this.apiUrl}/summary/by-month`, { params });
  }

  validateBooking(bookingId: number): Observable<boolean> {
    return this.http.get<boolean>(`${this.apiUrl}/validate-booking/${bookingId}`);
  }

  private buildFilterParams(filter: CommissionFilter): HttpParams {
    let params = new HttpParams();
    if (filter.fromDate) {
      params = params.set('fromDate', filter.fromDate);
    }
    if (filter.toDate) {
      params = params.set('toDate', filter.toDate);
    }
    if (filter.trainerId) {
      params = params.set('trainerId', filter.trainerId.toString());
    }
    if (filter.month) {
      params = params.set('month', filter.month);
    }
    return params;
  }
}
