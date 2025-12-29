export type UserClaims =
  | 'DOCUMENTPROCESSOR_ADMIN'
  | 'DOCUMENTPROCESSOR_USER'
  | 'ESGDASHBOARD_ADMIN'
  | 'PROJECTFOLDERCREATOR_ADMIN'
  | 'PROJECTFOLDERCREATOR_USER'
  | 'PROJECTLOCATOR_ADMIN'
  | 'PTO_ADMIN'
  | 'ROLE_ADMIN'
  | 'ROLE_USER';

export type UserViewModel = {
  name: string;
  claims: UserClaims[];
};
