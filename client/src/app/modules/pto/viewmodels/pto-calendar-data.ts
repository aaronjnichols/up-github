import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { PTOHoliday } from './pto-holiday';

export type PTOCalendarData = {
  histories: PTOHistory[];
  holidays: PTOHoliday[];
  requests: PTORequest[];
};
