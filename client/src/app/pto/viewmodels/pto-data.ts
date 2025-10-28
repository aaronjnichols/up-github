import { PTOEmployee } from './pto-employee';
import { PTOHistory } from './pto-history';
import { PTORequest } from './pto-request';

export interface PTOData {
  ptoEmployees: PTOEmployee[];
  ptoApproved: PTORequest[];
  ptoPending: PTORequest[];
  ptoHistory: PTOHistory[];
}
