import { bootstrapApplication } from '@angular/platform-browser';
import { AllEnterpriseModule, LicenseManager, ModuleRegistry } from 'ag-grid-enterprise';
import { App } from './app/app';
import { appConfig } from './app/app.config';
import { loadRuntimeEnvironmentConfig } from './app/config/runtime-environment';
import { AG_GRID_LICENSE_KEY } from './app/constants/ag-grid-license-key';

ModuleRegistry.registerModules([AllEnterpriseModule]);
LicenseManager.setLicenseKey(AG_GRID_LICENSE_KEY);

async function main() {
  await loadRuntimeEnvironmentConfig();
  await bootstrapApplication(App, appConfig);
}

main().catch((err) => console.error(err));
