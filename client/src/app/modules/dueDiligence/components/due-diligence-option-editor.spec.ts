import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DueDiligenceOptionEditor } from './due-diligence-option-editor';

describe('DueDiligenceOptionEditor', () => {
  let fixture: ComponentFixture<DueDiligenceOptionEditor>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DueDiligenceOptionEditor],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceOptionEditor);
  });

  it('shows a plain-language label for boolean options without internal codes', () => {
    fixture.componentRef.setInput('option', {
      id: 1,
      serviceId: 1,
      typeCode: 'Boolean',
      code: 'INCLUDE_BUFFER',
      name: 'Include Buffer',
      defaultValue: 'false',
      isActive: true,
      createdUtc: 0,
      createdBy: 'test',
      modifiedUtc: 0,
      modifiedBy: 'test',
    });

    fixture.detectChanges();

    const textContent = fixture.nativeElement.textContent as string;
    expect(textContent).toContain('Include Buffer');
    expect(textContent).toContain('On / Off');
    expect(textContent).not.toContain('INCLUDE_BUFFER');
    expect(textContent).not.toContain('Boolean');
  });
});
