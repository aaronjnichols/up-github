/**
 * Defines the type of charge code.
 * - `R`: Represents a regular project charge code.
 * - `P`: Represents a proposal charge code.
 */
export type ChargeType = 'R' | 'P';

/**
 * Represents a summary of a project.
 */
export type ProjectSummary = {
  /**
   * The profit center associated with the project.
   */
  profitCenter: string;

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

  /**
   * The name of the Senior Vice President overseeing the project.
   */
  seniorVP: string;

  /**
   * The name of the Principal / Regional Vice President overseeing the project.
   */
  regionalVP: string;

  /**
   * The name of the VP / Sr Director overseeing the project.
   */
  seniorDirector: string;

  /**
   * The name of the Supervisor overseeing the project.
   */
  director: string;
};

export type ProjectSummaryWithProfitCenter = ProjectSummary & {
  level1?: string;
  level1Label?: string;
  level1Code?: string;
  level2?: string;
  level2Label?: string;
  level2Code?: string;
  level3?: string;
  level3Label?: string;
  level3Code?: string;
  level4?: string;
  level4Label?: string;
  level4Code?: string;
  level5?: string;
  level5Label?: string;
  level5Code?: string;
};
