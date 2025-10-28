export interface PTORequest {
  id: number | null;
  employeeNumber: string;
  firstName: string;
  lastName: string;
  email: string;
  supervisorNumber: string;
  supervisorFirstName: string;
  supervisorLastName: string;
  requestDate: Date;
  requestDateUnix: number;
  startDate: Date;
  startDateUnix: number;
  endDate: Date;
  endDateUnix: number;
  totalHours: number;
  employeeNotes: string | null;
  isApproved: boolean;
  approvedBy: string | null;
  approvedDate: Date | null;
  approvedDateUnix: number | null;
  approvedNotes: string | null;
  isDeleted: boolean;
  deletedDate: Date | null;
  deletedDateUnix: number | null;
  deletedNotes: string | null;
}
