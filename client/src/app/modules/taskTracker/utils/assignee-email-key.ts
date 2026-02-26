export const toAssigneeEmailKey = (email: string) => {
  const normalizedEmail = email.trim().toLowerCase();
  const atIndex = normalizedEmail.indexOf('@');
  return atIndex > 0 ? normalizedEmail.slice(0, atIndex) : normalizedEmail;
};
