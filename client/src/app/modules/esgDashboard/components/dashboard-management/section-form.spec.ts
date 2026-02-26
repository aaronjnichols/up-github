import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';
import { SectionFormComponent } from './section-form';
describe('SectionFormComponent', () => {
  let component: SectionFormComponent;
  let fixture: ComponentFixture<SectionFormComponent>;

  beforeEach(async () => {
    const mockDataDashboardService = {
      getDateOptionsBySection: vi.fn().mockReturnValue(of([])),
    };

    await TestBed.configureTestingModule({
      imports: [SectionFormComponent],
      providers: [
        provideZonelessChangeDetection(),
        { provide: DataDashboardService, useValue: mockDataDashboardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SectionFormComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('isOpen', true);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should pass the shared toolbar config to the editor', () => {
    const editor = fixture.debugElement.query(By.directive(RichTextEditor))
      .componentInstance as RichTextEditor;
    expect(editor.toolbarConfig()).toEqual(DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG);
  });
});
