import { provideZonelessChangeDetection, ɵSIGNAL as SIGNAL } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { SectionViewModel } from 'app/modules/dataDashboards/viewmodels';
import { of } from 'rxjs';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';
import { SectionFormComponent } from './section-form';

describe('SectionFormComponent', () => {
  let fixture: ComponentFixture<SectionFormComponent>;
  let component: SectionFormComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SectionFormComponent],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: DataDashboardService,
          useValue: {
            getDateOptionsBySection: vi.fn().mockReturnValue(of([])),
          },
        },
      ],
    }).compileComponents();
  });

  it('should create', () => {
    createFixture();
    expect(component).toBeTruthy();
  });

  it('should pass the shared toolbar config to the editor', () => {
    createFixture();
    expect(component['toolbarConfig']).toEqual(DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG);
  });

  it('should render the date option modal outside the section modal', () => {
    createFixture();
    const renderedHost = fixture.nativeElement as HTMLElement;
    const sectionModal = renderedHost.querySelector('app-modal');
    const dateOptionForm = renderedHost.querySelector('app-date-option-form');

    expect(sectionModal).not.toBeNull();
    expect(dateOptionForm).not.toBeNull();
    expect(sectionModal?.contains(dateOptionForm)).toBe(false);
  });

  it('should default dashboard range constraint to false', () => {
    createFixture();
    expect(component['sectionForm'].controls.constrainDateOptionsToDashboardRange.value).toBe(
      false,
    );
  });

  it('should load dashboard range constraint from an existing section', () => {
    createFixture({
      isEditing: true,
      section: {
        id: 12,
        dashboardId: 4,
        title: 'ERG Membership',
        description: null,
        content: null,
        displayOrder: 0,
        columnCount: 2,
        columnSpan: 1,
        columnOffset: 0,
        isCollapsible: false,
        isCollapsedByDefault: false,
        constrainDateOptionsToDashboardRange: true,
        isActive: true,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    });

    expect(component['sectionForm'].controls.constrainDateOptionsToDashboardRange.value).toBe(true);
  });

  it('should include dashboard range constraint in the saved section value', () => {
    createFixture();
    const emitSpy = vi.spyOn(component.save, 'emit');

    component['sectionForm'].controls.constrainDateOptionsToDashboardRange.setValue(true);
    component['onSubmit']();

    expect(emitSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        constrainDateOptionsToDashboardRange: true,
      }),
    );
  });

  function createFixture(
    overrides: {
      isOpen?: boolean;
      isEditing?: boolean;
      section?: SectionViewModel | null;
      dashboardColumnCount?: number;
    } = {},
  ): void {
    fixture = TestBed.createComponent(SectionFormComponent);
    component = fixture.componentInstance;
    setInputSignal(component.isOpen, overrides.isOpen ?? true);
    setInputSignal(component.isEditing, overrides.isEditing ?? false);
    setInputSignal(component.section, overrides.section ?? null);
    setInputSignal(component.dashboardColumnCount, overrides.dashboardColumnCount ?? 2);
    fixture.detectChanges();
  }

  function setInputSignal<T>(inputSignal: () => T, value: T): void {
    const node = (
      inputSignal as unknown as {
        [SIGNAL]: { applyValueToInputSignal: (node: unknown, value: T) => void };
      }
    )[SIGNAL];
    node.applyValueToInputSignal(node, value);
  }
});
