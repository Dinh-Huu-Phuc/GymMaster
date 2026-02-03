import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface ChatRequest {
  message: string;
  sessionId?: string;
}

export interface ChatResponse {
  response: string;
  sessionId: string;
  timestamp: Date;
  recommendedProductIds?: number[];
}

export interface ChatHistory {
  id: number;
  message: string;
  response: string;
  createdAt: Date;
}

export interface Product {
  id: number;
  categoryId: number;
  name: string;
  description: string;
  content: string;
  basePrice: number;
  imageUrl: string;
  averageRating: number;
  category?: any;
  variants?: any[];
  reviews?: any[];
  discounts?: any[];
}

@Injectable({
  providedIn: 'root'
})
export class ChatService {
  private apiUrl = `${environment.apiUrl}/Chat`;
  private productsUrl = `${environment.apiUrl}/Products`;

  constructor(private http: HttpClient) {}

  sendMessage(message: string, sessionId?: string): Observable<ChatResponse> {
    const token = localStorage.getItem('gym_token');
    
    console.log('ChatService.sendMessage called');
    console.log('API URL:', `${this.apiUrl}/message`);
    console.log('Message:', message);
    console.log('Session ID:', sessionId);
    console.log('Token:', token ? 'Present' : 'Missing');
    
    const headers = new HttpHeaders({
      'Content-Type': 'application/json',
      'Authorization': token ? `Bearer ${token}` : ''
    });

    const body: ChatRequest = {
      message,
      sessionId
    };

    console.log('Request body:', body);
    console.log('Request headers:', headers);

    return this.http.post<ChatResponse>(`${this.apiUrl}/message`, body, { headers });
  }

  getChatHistory(sessionId: string): Observable<ChatHistory[]> {
    const token = localStorage.getItem('gym_token');
    const headers = new HttpHeaders({
      'Authorization': token ? `Bearer ${token}` : ''
    });

    return this.http.get<ChatHistory[]>(`${this.apiUrl}/history/${sessionId}`, { headers });
  }

  getProductsByIds(ids: number[]): Observable<Product[]> {
    const token = localStorage.getItem('gym_token');
    const headers = new HttpHeaders({
      'Authorization': token ? `Bearer ${token}` : ''
    });

    // Fetch products one by one (or implement a batch endpoint)
    const requests = ids.map(id => 
      this.http.get<Product>(`${this.productsUrl}/${id}`, { headers })
    );

    // Return as array observable
    return new Observable(observer => {
      Promise.all(requests.map(req => req.toPromise()))
        .then(products => {
          observer.next(products.filter(p => p !== undefined) as Product[]);
          observer.complete();
        })
        .catch(error => observer.error(error));
    });
  }
}
