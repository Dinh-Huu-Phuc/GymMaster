export interface CommissionDto {
  id: number;
  bookingId: number;
  trainerId: number;
  trainerName: string;
  sessionPrice: number;
  gymRevenue: number;
  ptCommission: number;
  completedAt: string;
  completedByName: string;
}

export interface CommissionDetail {
  id: number;
  completedAt: string;
  trainerName: string;
  memberName: string;
  sessionPrice: number;
  gymRevenue: number;
  ptCommission: number;
  status: string;
}

export interface CommissionByPT {
  trainerId: number;
  trainerName: string;
  totalSessions: number;
  totalRevenue: number;
  totalCommission: number;
}

export interface CommissionByMonth {
  year: number;
  month: number;
  totalSessions: number;
  totalRevenue: number;
  totalGymRevenue: number;
  totalPTCommission: number;
}

export interface CommissionFilter {
  fromDate?: string;
  toDate?: string;
  trainerId?: number;
  month?: string;
}
