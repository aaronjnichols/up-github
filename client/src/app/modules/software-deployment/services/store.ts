import { Injectable, inject, signal } from '@angular/core';
import type { DeployRequest, Deployment, PDQDevice, PDQPackage } from '../viewmodels/deployment';
import { SoftwareDeploymentService } from './software-deployment.service';

@Injectable({
  providedIn: 'root',
})
export class Store {
  private readonly deploymentService = inject(SoftwareDeploymentService);

  readonly deployments = signal<Deployment[]>([]);
  readonly searchPackages = signal<PDQPackage[]>([]);
  readonly searchComputers = signal<PDQDevice[]>([]);
  readonly selectedPackage = signal<PDQPackage | null>(null);
  readonly selectedComputer = signal<PDQDevice | null>(null);
  readonly isLoadingDeployments = signal(false);
  readonly isSearchingPackages = signal(false);
  readonly isSearchingComputers = signal(false);
  readonly isDeploying = signal(false);
  readonly deploymentError = signal<string | null>(null);

  loadDeploymentHistory(): void {
    this.isLoadingDeployments.set(true);
    this.deploymentError.set(null);

    // Load history from the last 7 days by default
    const sevenDaysAgo = Date.now() - 7 * 24 * 60 * 60 * 1000;

    this.deploymentService.getDeploymentHistory(sevenDaysAgo).subscribe({
      next: (data) => {
        this.deployments.set(data);
        this.isLoadingDeployments.set(false);
      },
      error: () => {
        this.deploymentError.set('Failed to load deployment history');
        this.isLoadingDeployments.set(false);
      },
    });
  }

  performPackageSearch(name: string): void {
    if (!name) {
      this.searchPackages.set([]);
      return;
    }

    this.isSearchingPackages.set(true);
    this.deploymentService.searchPackages(name).subscribe({
      next: (data) => {
        this.searchPackages.set(data);
        this.isSearchingPackages.set(false);
      },
      error: () => {
        this.isSearchingPackages.set(false);
      },
    });
  }

  performComputerSearch(name: string): void {
    if (!name) {
      this.searchComputers.set([]);
      return;
    }

    this.isSearchingComputers.set(true);
    this.deploymentService.searchComputers(name).subscribe({
      next: (data) => {
        this.searchComputers.set(data);
        this.isSearchingComputers.set(false);
      },
      error: () => {
        this.isSearchingComputers.set(false);
      },
    });
  }

  selectPackage(pkg: PDQPackage | null): void {
    this.selectedPackage.set(pkg);
  }

  selectComputer(device: PDQDevice | null): void {
    this.selectedComputer.set(device);
  }

  deploy(): void {
    const pkg = this.selectedPackage();
    const computer = this.selectedComputer();

    if (!pkg || !computer) return;

    this.isDeploying.set(true);
    this.deploymentError.set(null);

    const request: DeployRequest = {
      packageId: pkg.id,
      targetId: computer.id,
    };

    this.deploymentService.deployPackage(request).subscribe({
      next: () => {
        this.isDeploying.set(false);
        this.selectedPackage.set(null);
        this.selectedComputer.set(null);
        this.searchPackages.set([]);
        this.searchComputers.set([]);
        this.loadDeploymentHistory();
      },
      error: (err) => {
        this.deploymentError.set(err.error || 'Failed to deploy package');
        this.isDeploying.set(false);
      },
    });
  }
}
