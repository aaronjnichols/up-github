export type DeployRequest = {
  packageId: string;
  targetId: string;
};

export type PDQPackage = {
  id: string;
  latestPackageVersionId: string;
  latestVersion: string;
  name: string;
  publisher: string;
  source: string;
};

export type PDQDevice = {
  id: string;
  name: string;
  ipAddress?: string;
  osFullName?: string;
  osVersion?: string;
  os?: string;
  currentUser?: string;
  lastUser?: string;
  manufacturer?: string;
  model?: string;
  serialNumber?: string;
};

export type Deployment = {
  id: number;
  packageId: string;
  packageName: string;
  packageVersion: string;
  computerId: string;
  computerName: string;
  deploymentStatus: string;
  scheduledDate?: number;
  deploymentDateUtc?: number;
  completedDateUtc?: number;
  errorMessage?: string;
  pdqDeploymentId?: string;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};
