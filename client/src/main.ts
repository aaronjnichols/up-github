import { bootstrapApplication } from '@angular/platform-browser';
import { AllEnterpriseModule, LicenseManager, ModuleRegistry } from 'ag-grid-enterprise';
import { App } from './app/app';
import { appConfig } from './app/app.config';

ModuleRegistry.registerModules([AllEnterpriseModule]);
LicenseManager.setLicenseKey(
  'Using_this_{AG_Grid}_Enterprise_key_{AG-116893}_in_excess_of_the_licence_granted_is_not_permitted___Please_report_misuse_to_legal@ag-grid.com___For_help_with_changing_this_key_please_contact_info@ag-grid.com___{Atwell,_LLC}_is_granted_a_{Single_Application}_Developer_License_for_the_application_{Atwell_Unified_Platform}_only_for_{2}_Front-End_JavaScript_developers___All_Front-End_JavaScript_developers_working_on_{Atwell_Unified_Platform}_need_to_be_licensed___{Atwell_Unified_Platform}_has_not_been_granted_a_Deployment_License_Add-on___This_key_works_with_{AG_Grid}_Enterprise_versions_released_before_{29_December_2026}____[v3]_[01]_MTc5ODUwMjQwMDAwMA==d83d28e56964937df8098d13ad468bed',
);

bootstrapApplication(App, appConfig).catch((err) => console.error(err));
