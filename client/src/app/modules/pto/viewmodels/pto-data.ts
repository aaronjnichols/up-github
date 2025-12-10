import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

export type PTOData = {
  ptoEmployees: PTOEmployee[];
  ptoApproved: PTORequest[];
  ptoPending: PTORequest[];
  ptoHistory: PTOHistory[];
};
