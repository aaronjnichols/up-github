import { Injectable } from '@angular/core';

export enum CacheKeys {
  NavbarItems = 'navbar_items',
  NewProjectsProjectsSelectedProfitCenters = 'new-projects_projects_selected-profit-centers',
  NewProjectsProjectsLevelOneOrgCodes = 'new-projects_projects_level-one-org-codes',
  NewProjectsProjectsLevelTwoOrgCodes = 'new-projects_projects_level-two-org-codes',
  NewProjectsProjectsLevelThreeOrgCodes = 'new-projects_projects_level-three-org-codes',
  NewProjectsProjectsLevelFourOrgCodes = 'new-projects_projects_level-four-org-codes',
  NewProjectsProjectsLevelFiveOrgCodes = 'new-projects_projects_level-five-org-codes',
  NewProjectsProjectsGridColumnState = 'new-projects_projects_grid-column-state',
  NewProjectsProjectsGridFilterModel = 'new-projects_projects_grid-filter-model',
  NewProjectsProposalsSelectedProfitCenters = 'new-projects_proposals_selected-profit-centers',
  NewProjectsProposalsLevelOneOrgCodes = 'new-projects_proposals_level-one-org-codes',
  NewProjectsProposalsLevelTwoOrgCodes = 'new-projects_proposals_level-two-org-codes',
  NewProjectsProposalsLevelThreeOrgCodes = 'new-projects_proposals_level-three-org-codes',
  NewProjectsProposalsLevelFourOrgCodes = 'new-projects_proposals_level-four-org-codes',
  NewProjectsProposalsLevelFiveOrgCodes = 'new-projects_proposals_level-five-org-codes',
  NewProjectsProposalsGridColumnState = 'new-projects_proposals_grid-column-state',
  NewProjectsProposalsGridFilterModel = 'new-projects_proposals_grid-filter-model',
}

@Injectable({
  providedIn: 'root',
})
export class CacheService {
  store(key: CacheKeys, value: unknown) {
    localStorage.setItem(key, JSON.stringify(value));
  }

  retrieve<T>(key: CacheKeys): T | null {
    const item = localStorage.getItem(key);
    return item ? (JSON.parse(item) as T) : null;
  }
}
