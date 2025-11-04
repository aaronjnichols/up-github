export type PTOHistory = {
  id: string;
  employeeNumber: string;
  firstName: string;
  lastName: string;
  email: string;
  ptoStandard: number;
  ptoOther: number;
  transactionDate: Date;
  transactionDateUnix: number;
  timesheetComment: string;
};
