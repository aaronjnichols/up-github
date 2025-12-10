import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ColDef, GridApi } from 'ag-grid-community';
import { Button } from 'app/components/button/button';
import { ClipboardButtonCellRenderer } from 'app/components/clipboard-button/clipboard-button-cell-renderer';
import { Icon } from 'app/components/icon/icon';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { TourDriver } from 'app/components/tour-driver/tour-driver';
import { ProjectLocatorService } from 'app/modules/projectLocator/services/project-locator.service';
import { IndexSearchResult } from 'app/modules/projectLocator/viewmodels/indexSearchResult';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TourConfig } from 'app/services/tour-service/tour-service';

@Component({
  selector: 'app-project-locator-index',
  imports: [NavBar, Icon, PageComponent, Table, ReactiveFormsModule, Button, TourDriver],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar
          [pageTitle]="'Project Locator'"
          [showFeedback]="false"
          [showHelp]="true"
          (helpRequested)="isShowingTour.set(true)"
        />
      </ng-template>
      @if (isLoading() || hasResults() || hasSearched()) {
        <div class="flex h-full flex-col">
          <div class="flex w-full items-center justify-between gap-4 border-b border-base-300 p-4">
            <form [formGroup]="searchForm" (ngSubmit)="onSubmit()" class="flex-1">
              <div class="join w-full max-w-md">
                <input
                  type="text"
                  placeholder="Project or Folder Name"
                  formControlName="searchQuery"
                  class="input join-item input-bordered w-full"
                />
                <button type="submit" class="btn btn-primary join-item">
                  <span class="material-symbols-outlined">search</span>
                  Search
                </button>
              </div>
            </form>
            @if (isAdmin()) {
              <app-button
                text="Config"
                icon="search_gear"
                [color]="'Default'"
                (click)="navigateToAdmin()"
              />
            }
          </div>
          @if (isLoading()) {
            <div class="flex flex-1 items-center justify-center">
              <span class="loading loading-ring loading-xl"></span>
            </div>
          } @else if (hasResults()) {
            <div class="flex flex-1 flex-col py-2 px-1 overflow-hidden">
              <div class="tabs tabs-box flex flex-1">
                <label class="ml-px tab">
                  <input
                    type="radio"
                    [checked]="activeTab() === 'folders'"
                    (change)="activeTab.set('folders')"
                  />
                  <div class="flex items-center">
                    <app-icon iconCode="folder" class="inline-block mr-1" />
                    Folders ({{ folderCount() }})
                  </div>
                </label>
                <div class="tab-content">
                  @if (activeTab() === 'folders') {
                    <app-table
                      [rowData]="folders()"
                      [columnDefs]="columnDefs"
                      [fullScreen]="true"
                    />
                  }
                </div>
                <label class="tab">
                  <input
                    type="radio"
                    [checked]="activeTab() === 'files'"
                    (change)="activeTab.set('files')"
                  />
                  <div class="flex items-center">
                    <app-icon iconCode="files" class="inline-block mr-1" />
                    Files ({{ fileCount() }})
                  </div>
                </label>
                <div class="tab-content">
                  @if (activeTab() === 'files') {
                    <app-table [rowData]="files()" [columnDefs]="columnDefs" [fullScreen]="true" />
                  }
                </div>
              </div>
            </div>
          } @else {
            <div class="flex flex-1 items-center justify-center">
              <p class="text-lg text-base-content/60">No results found</p>
            </div>
          }
        </div>
      } @else {
        <div class="flex h-full items-center justify-center">
          <div class="flex w-full max-w-2xl px-4">
            <form [formGroup]="searchForm" (ngSubmit)="onSubmit()" class="w-full">
              <div class="join w-full">
                <input
                  id="search-input"
                  name="search-input"
                  type="text"
                  placeholder="Project or Folder Name"
                  formControlName="searchQuery"
                  class="input join-item input-bordered w-full"
                />
                <button
                  id="search-button"
                  name="search-button"
                  type="submit"
                  class="btn btn-primary join-item"
                >
                  <span class="material-symbols-outlined">search</span>
                  Search
                </button>
              </div>
            </form>
            @if (isAdmin()) {
              <app-button
                id="config-button"
                name="config-button"
                text="Config"
                icon="search_gear"
                classes="ml-2"
                [color]="'Default'"
                (click)="navigateToAdmin()"
              />
            }
          </div>
        </div>
      }
    </app-page>
    @if (isShowingTour()) {
      <app-tour-driver
        [config]="tourConfig()"
        [autoPlay]="true"
        (destroyed)="isShowingTour.set(false)"
      />
    }
  `,
})
export class ProjectLocatorIndex implements OnInit {
  private readonly projectLocatorService = inject(ProjectLocatorService);
  private readonly router = inject(Router);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);
  private readonly currentUserService = inject(CurrentUserService);

  gridApi: GridApi<IndexSearchResult> | null = null;
  searchForm = this.fb.group({
    searchQuery: ['', Validators.required],
  });

  isAdmin = signal(false);
  isLoading = signal(false);
  results = signal<IndexSearchResult[]>([]);
  hasSearched = signal(false);
  activeTab = signal<'folders' | 'files'>('folders');
  columnDefs: ColDef<IndexSearchResult>[] = [
    {
      colId: 'path',
      field: 'path',
      headerName: 'Path',
      flex: 1,
      filter: false,
      tooltipField: 'path',
    },
    {
      headerName: '',
      cellRenderer: ClipboardButtonCellRenderer,
      valueGetter: (params) => params.data?.path ?? '',
      width: 120,
      maxWidth: 120,
      filter: false,
      sortable: false,
      resizable: false,
      pinned: 'right',
      cellStyle: {
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
      },
    },
  ];
  isShowingTour = signal(false);

  folders = computed(() => this.results().filter((r) => !r.extension));
  files = computed(() => this.results().filter((r) => r.extension));
  folderCount = computed(() => this.folders().length);
  fileCount = computed(() => this.files().length);
  hasResults = computed(() => this.results().length > 0);
  tourConfig = computed<TourConfig>(() => {
    const tourConfig: TourConfig = {
      steps: [
        {
          popover: {
            title: 'Project Locator',
            description: 'Use the Project Locator to search for files and folders.',
            side: 'bottom',
          },
        },
        {
          element: '#search-input',
          popover: {
            title: 'Search Input',
            description: 'Enter the name of the folder or file you want to locate.',
            side: 'bottom',
          },
        },
        {
          element: '#search-button',
          popover: {
            title: 'Search Button',
            description: 'Click this button to execute the search.',
            side: 'bottom',
          },
        },
      ],
    };

    if (this.isAdmin()) {
      tourConfig.steps.push({
        element: '#config-button',
        popover: {
          title: 'Configuration',
          description:
            'As an admin, you can access the configuration settings for the Project Locator here.',
          side: 'left',
        },
      });
    }

    return tourConfig;
  });

  ngOnInit() {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('PROJECT_LOCATOR_ADMIN'));
    });

    this.activatedRoute.params.subscribe((params) => {
      const searchQuery = params['searchQuery'];
      if (searchQuery) {
        const decodedQuery = decodeURIComponent(searchQuery);
        this.searchForm.patchValue({ searchQuery: decodedQuery });
        this.executeSearch(decodedQuery);
      }
    });
  }

  onSubmit() {
    if (this.searchForm.valid) {
      const query = this.searchForm.get('searchQuery')?.value;
      if (query) {
        const trimmedQuery = query.trim();
        this.router.navigate(['/project-locator', trimmedQuery]);
        this.executeSearch(trimmedQuery);
      }
    }
  }

  private executeSearch(query: string) {
    this.isLoading.set(true);
    this.hasSearched.set(true);
    this.projectLocatorService.search(query).subscribe({
      next: (results) => {
        this.results.set(results);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
      },
    });
  }

  navigateToAdmin() {
    this.router.navigate(['project-locator', 'admin']);
  }

  copyToClipboard(path: string) {
    navigator.clipboard.writeText(path);
  }
}
