import { OrgLevelNumber } from 'app/modules/newProjects/viewmodels/org-code';

/**
 * Represents a flattened organizational code.
 */
export type FlattenedOrgCode = {
  /**
   * The organization code.
   * - 'ECO'
   */
  code: string;

  /**
   * The parent organization code, if any.
   * - '00.AA'
   */
  parentCode?: string;

  /**
   * The full code representing the hierarchy.
   * - '00.AA.ECO'
   */
  fullCode: string;

  /**
   * The name of the organization code.
   * - 'Ecological'
   */
  name: string;

  /**
   * The full display name for the organization code.
   * - 'Atwell, LLC - Ann Arbor - Ecological'
   */
  fullName: string;

  /**
   * The level of the organization code in the hierarchy.
   */
  level: OrgLevelNumber;

  /**
   * The label for the organization code level.
   */
  levelLabel: string;

  /**
   * The status of the organization code.
   * - 'A' for active
   * - 'I' for inactive.
   */
  status: 'A' | 'I';
};
