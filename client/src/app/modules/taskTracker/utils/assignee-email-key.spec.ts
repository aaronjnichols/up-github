import { toAssigneeEmailKey } from './assignee-email-key';

describe('toAssigneeEmailKey', () => {
  it('should normalize the local part for different domains', () => {
    expect(toAssigneeEmailKey('anichols@atwell-group.com')).toBe('anichols');
    expect(toAssigneeEmailKey('anichols@atwell.com')).toBe('anichols');
  });

  it('should normalize casing and trim whitespace', () => {
    expect(toAssigneeEmailKey('  ANichols@Atwell-Group.com  ')).toBe('anichols');
  });

  it('should return normalized input when @ is not present', () => {
    expect(toAssigneeEmailKey('  anichols  ')).toBe('anichols');
  });
});
