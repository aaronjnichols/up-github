export interface PTODelegate {
  id: number;
  employeeNumber: string;
  supervisorNumber: string;
  createdDate: Date;
  isCalendar: boolean;
  isNotified: boolean;
  employeeName: string;
  supervisorName: string;
}
