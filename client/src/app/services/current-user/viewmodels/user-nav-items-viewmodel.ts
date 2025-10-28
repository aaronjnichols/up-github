import { IconCode } from '../../../components/icon/icon';

export interface UserNavItemViewModel {
  name: string;
  address: string;
  description?: string;
  iconCode: IconCode;
  code: string;
}
