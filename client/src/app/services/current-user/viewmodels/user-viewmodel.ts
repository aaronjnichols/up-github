export type UserClaims =
  | 'PROJECT_FOLDER_CREATOR_ADMIN'
  | 'PROJECT_FOLDER_CREATOR_USER'
  | 'PROJECT_LOCATOR_ADMIN'
  | 'PTO_ADMIN';

export type UserViewModel = {
  name: string;
  claims: UserClaims[];
};
