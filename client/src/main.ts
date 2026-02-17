import { bootstrapApplication } from '@angular/platform-browser';
import { AllEnterpriseModule, LicenseManager, ModuleRegistry } from 'ag-grid-enterprise';
import { App } from './app/app';
import { appConfig } from './app/app.config';
import { AG_GRID_LICENSE_KEY } from './app/constants/ag-grid-license-key';

ModuleRegistry.registerModules([AllEnterpriseModule]);
LicenseManager.setLicenseKey(AG_GRID_LICENSE_KEY);

bootstrapApplication(App, appConfig).catch((err) => console.error(err));
