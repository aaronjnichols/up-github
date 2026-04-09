import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchRequestSummaryCard } from './title-research-request-summary-card';

describe('TitleResearchRequestSummaryCard', () => {
  let fixture: ComponentFixture<TitleResearchRequestSummaryCard>;
  let component: TitleResearchRequestSummaryCard;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchRequestSummaryCard],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchRequestSummaryCard);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('request', {
      id: 12,
      name: 'Parcel Request',
      status: 'FAILED',
      requestSetCount: 2,
      fileCount: 5,
      completedFileCount: 4,
      failedFileCount: 1,
      createdUtc: 0,
      createdBy: 'owner',
      modifiedUtc: 0,
      modifiedBy: 'owner',
    });
    fixture.componentRef.setInput('isLoading', true);
    fixture.componentRef.setInput('isDisabled', true);
    fixture.detectChanges();
  });

  it('should render the request summary details', () => {
    expect(fixture.nativeElement.textContent).toContain('Parcel Request');
    expect(fixture.nativeElement.textContent).toContain('Completed with Errors');
    expect(fixture.nativeElement.textContent).toContain('2 set(s)');
    expect(fixture.nativeElement.textContent).toContain('5 file(s)');
    expect(fixture.nativeElement.textContent).toContain('1 failed');
    expect(fixture.nativeElement.textContent).toContain('Created');
    expect(fixture.nativeElement.textContent).toContain('owner');
  });

  it('should emit the request id when view details is clicked', () => {
    fixture.componentRef.setInput('isLoading', false);
    fixture.componentRef.setInput('isDisabled', false);
    fixture.detectChanges();

    const emitSpy = vi.spyOn(component.requestOpened, 'emit');
    const button = fixture.nativeElement.querySelector('button') as HTMLButtonElement;

    button.click();

    expect(emitSpy).toHaveBeenCalledWith(12);
  });
});
