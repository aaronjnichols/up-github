export type UserInfo = {
  id: string;
  email: string;
  displayName: string;
  jobTitle?: string;
  department?: string;
  officeLocation?: string;
  photoUrl?: string;
};

export type UserSearchResult = UserInfo;

export type UserMember = {
  userId: string;
  email: string;
  displayName: string;
  photoUrl?: string;
  role?: string;
};
