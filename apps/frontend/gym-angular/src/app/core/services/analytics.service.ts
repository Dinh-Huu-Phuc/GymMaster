import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface RevenueDetail {
  id: number;
  date: string;
  amount: number;
  description: string;
  type: string;
  status: string;
}

export interface RevenueStatistics {
  totalRevenue: number;
  totalCount: number;
  details: RevenueDetail[];
}

@Injectable({
  providedIn: 'root'
})
export class AnalyticsService {
  private apiUrl = `${environment.apiUrl}/Analytics`;

  constructor(private http: HttpClient) {}

  getCommissionStatistics(startDate?: string, endDate?: string): Observable<RevenueStatistics> {
    let params = new HttpParams();
    if (startDate) params = params.set('startDate', startDate);
    if (endDate) params = params.set('endDate', endDate);
    
    return this.http.get<RevenueStatistics>(`${this.apiUrl}/commissions`, { params });
  }

  getOrderStatistics(startDate?: string, endDate?: string): Observable<RevenueStatistics> {
    let params = new HttpParams();
    if (startDate) params = params.set('startDate', startDate);
    if (endDate) params = params.set('endDate', endDate);
    
    return this.http.get<RevenueStatistics>(`${this.apiUrl}/orders`, { params });
  }

  getMembershipStatistics(startDate?: string, endDate?: string): Observable<RevenueStatistics> {
    let params = new HttpParams();
    if (startDate) params = params.set('startDate', startDate);
    if (endDate) params = params.set('endDate', endDate);
    
    return this.http.get<RevenueStatistics>(`${this.apiUrl}/memberships`, { params });
  }
}
