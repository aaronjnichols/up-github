import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { ChartMetricViewModel, DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { ChartFormComponent } from './chart-form';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';

describe('ChartFormComponent', () => {
  let component: ChartFormComponent;
  let fixture: ComponentFixture<ChartFormComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChartFormComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(ChartFormComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('isOpen', true);
    fixture.componentRef.setInput('metrics', [] as ChartMetricViewModel[]);
    fixture.componentRef.setInput('metricNames', new Map<number, string>());
    fixture.componentRef.setInput('unitOfMeasures', new Map<number, string>());
    fixture.componentRef.setInput('dataPoints', [] as DataPointViewModel[]);
    fixture.componentRef.setInput('getChartTypeCode', () => 'bar');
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
