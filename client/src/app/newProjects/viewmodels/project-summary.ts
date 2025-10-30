/**
 * Defines the type of charge code.
 * - `R`: Represents a regular project charge code.
 * - `P`: Represents a proposal charge code.
 */
export type ChargeType = 'R' | 'P';

/**
 * Represents a summary of a project.
 */
export interface ProjectSummary {
  /**
   * The project manager.
   */
  projectManager: string;

  /**
   * The contact person for the project.
   */
  contact: string;

  /**
   * The client for the project.
   */
  client: string;

  /**
   * The project identifier.
   */
  project: string;

  /**
   * The name of the project.
   */
  projectName: string;

  /**
   * The location of the project.
   */
  location: string;

  /**
   * The contract identifier.
   */
  contract: number;

  /**
   * The project description.
   */
  description: string;

  /**
   * The stage date of the project.
   */
  stageDate: string;

  /**
   * The charge type of the project.
   */
  chargeType: ChargeType;
}
