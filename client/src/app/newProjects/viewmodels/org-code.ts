/**
 * The status of an organization code.
 * - `A`: Active
 * - `I`: Inactive
 * - `D`: Dormant
 */
export type OrgCodeStatus = 'A' | 'I' | 'D';

/**
 * Represents an organization code.
 */
export type OrgCode = {
  /**
   * The organization code.
   */
  code: string;

  /**
   * The level of the organization code.
   */
  orgLevel: number;

  /**
   * The label for the organization code level.
   */
  orgLevelLabel: string;

  /**
   * The display name for the organization code.
   */
  label: string;

  /**
   * The status of the org code
   */
  status: OrgCodeStatus;
};

export type OrgLevelNumber = 1 | 2 | 3 | 4 | 5;

export type OrgLevel = {
  level: OrgLevelNumber;
  label: string;
};

export type OrgLevelCode = {
  code: string;
  label: string;
};
