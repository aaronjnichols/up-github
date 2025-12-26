export type UserClaims =
  | 'DOCUMENT_PROCESSOR_ADMIN'
  | 'DOCUMENT_PROCESSOR_USER'
  | 'ESG_DASHBOARD_ADMIN'
  | 'PROJECT_FOLDER_CREATOR_ADMIN'
  | 'PROJECT_FOLDER_CREATOR_USER'
  | 'PROJECT_LOCATOR_ADMIN'
  | 'PTO_ADMIN'
  | 'ROLE_USER';

export type UserViewModel = {
  name: string;
  claims: UserClaims[];
};
