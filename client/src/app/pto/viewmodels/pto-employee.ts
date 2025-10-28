import { PTORequest } from './pto-request';

export interface PTOEmployee {
  employeeNumber: string;
  firstName: string;
  lastName: string;
  email: string;
  supervisorNumber: string;
  supervisorFirstName: string;
  supervisorLastName: string;
  status: string;
  office: string;
  ptoAccrualRate: number;
  ptoBalance: number;
  ytdptoTaken: number;
  ytdptoStandard: number;
  ytdptoOther: number;
  ytdHolidaysTaken: number;
  utilizationTarget: number;
  utilizationActual: number;
  utilizationDelta: number;
  ptoPercentOfStandard: number;
  ptoScheduled: number;
  ptoUsedAndScheduled: number;
  ptoRequests: PTORequest[];
}
