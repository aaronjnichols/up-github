import { Injectable } from '@angular/core';

export enum CacheKeys {
  NavbarItems = 'navbar_items',
  NewProjectsSelectedProfitCenters = 'new-projects_selected-profit-centers',
  NewProjectsLevelOneOrgCodes = 'new-projects_level-one-org-codes',
  NewProjectsLevelTwoOrgCodes = 'new-projects_level-two-org-codes',
  NewProjectsLevelThreeOrgCodes = 'new-projects_level-three-org-codes',
  NewProjectsLevelFourOrgCodes = 'new-projects_level-four-org-codes',
  NewProjectsLevelFiveOrgCodes = 'new-projects_level-five-org-codes',
  NewProjectsGridColumnState = 'new-projects_grid-column-state',
  NewProjectsGridFilterModel = 'new-projects_grid-filter-model',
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
