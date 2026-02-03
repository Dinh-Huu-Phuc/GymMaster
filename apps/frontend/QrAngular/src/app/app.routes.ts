import { Routes } from '@angular/router';
import { FaceScannerComponent } from './qr-scanner/face-scanner.component';
import { FaceRegisterStaffComponent } from './face-register-staff/face-register-staff.component';

export const routes: Routes = [
  { path: '', component: FaceScannerComponent },
  { path: 'face-register-staff', component: FaceRegisterStaffComponent },
  { path: '**', redirectTo: '', pathMatch: 'full' }
];
