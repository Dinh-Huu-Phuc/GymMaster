import { Injectable, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

@Injectable({
  providedIn: 'root'
})
export class StorageService {
  private platformId = inject(PLATFORM_ID);
  private isBrowser: boolean;

  constructor() {
    this.isBrowser = isPlatformBrowser(this.platformId);
  }
  
  // Get item from localStorage
  getItem<T>(key: string): T | null {
    if (!this.isBrowser) return null;
    
    const item = localStorage.getItem(key);
    if (!item) {
      return null;
    }
    try {
      return JSON.parse(item) as T;
    } catch {
      return item as any;
    }
  }

  // Set item in localStorage
  setItem<T>(key: string, value: T): void {
    if (!this.isBrowser) return;
    
    const stringValue = typeof value === 'string' ? value : JSON.stringify(value);
    localStorage.setItem(key, stringValue);
  }

  // Remove item from localStorage
  removeItem(key: string): void {
    if (!this.isBrowser) return;
    
    localStorage.removeItem(key);
  }

  // Clear all localStorage
  clear(): void {
    if (!this.isBrowser) return;
    
    localStorage.clear();
  }

  // Check if key exists
  hasItem(key: string): boolean {
    if (!this.isBrowser) return false;
    
    return localStorage.getItem(key) !== null;
  }
}

