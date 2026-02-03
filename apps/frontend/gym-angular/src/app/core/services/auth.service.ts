import { Injectable } from '@angular/core';
import { Router } from '@angular/router';

export interface MemberInfo {
  name: string;
  id: string;
  email: string;
  status: 'MEMBER' | 'ELITE' | 'PRO';
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  constructor(private router: Router) {}

  // Check if user is logged in
  isLoggedIn(): boolean {
    return localStorage.getItem('isLoggedIn') === 'true';
  }

  // Set login status
  setLoginStatus(status: boolean): void {
    localStorage.setItem('isLoggedIn', status.toString());
  }

  // Get member info
  getMemberInfo(): MemberInfo {
    return {
      name: localStorage.getItem('memberName') || 'Thành viên',
      id: localStorage.getItem('memberId') || 'GM-2024-001',
      email: localStorage.getItem('memberEmail') || '',
      status: (localStorage.getItem('memberStatus') as 'MEMBER' | 'ELITE' | 'PRO') || 'MEMBER'
    };
  }

  // Set member info
  setMemberInfo(info: MemberInfo): void {
    localStorage.setItem('memberName', info.name || '');
    localStorage.setItem('memberId', info.id || '');
    localStorage.setItem('memberEmail', info.email || '');
    localStorage.setItem('memberStatus', info.status || 'MEMBER');
  }

  // Get current user (alias for getMemberInfo)
  getCurrentUser(): MemberInfo | null {
    if (!this.isLoggedIn()) {
      return null;
    }
    return this.getMemberInfo();
  }

  // Login function
  login(memberInfo: MemberInfo): void {
    this.setMemberInfo(memberInfo);
    this.setLoginStatus(true);
  }

  // Logout function
  logout(): void {
    localStorage.removeItem('isLoggedIn');
    localStorage.removeItem('memberName');
    localStorage.removeItem('memberId');
    localStorage.removeItem('memberEmail');
    localStorage.removeItem('memberStatus');
    
    // Redirect to homepage after logout
    this.router.navigate(['/']);
  }
}
