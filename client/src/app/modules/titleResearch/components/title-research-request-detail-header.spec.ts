import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchRequestDetailHeader } from './title-research-request-detail-header';

describe('TitleResearchRequestDetailHeader', () => {
  let fixture: ComponentFixture<TitleResearchRequestDetailHeader>;
  let component: TitleResearchRequestDetailHeader;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchRequestDetailHeader],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchRequestDetailHeader);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('request', {
      id: 42,
      name: 'Request 42',
      status: 'FAILED',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      completedFileCount: 3,
      failedFileCount: 2,
      requestSets: [],
    });
    fixture.componentRef.setInput('formattedCreatedAt', '1/1/1970, 12:00:00 AM');
    fixture.detectChanges();
  });

  it('should render request metadata', () => {
    expect(fixture.nativeElement.textContent).toContain('Request 42');
    expect(fixture.nativeElement.textContent).toContain('Completed with Errors');
    expect(fixture.nativeElement.textContent).toContain('2 failed');
    expect(fixture.nativeElement.textContent).toContain('Created 1/1/1970, 12:00:00 AM by owner');
  });

  it('should emit refresh and back actions', () => {
    const refreshSpy = vi.spyOn(component.refreshRequested, 'emit');
    const backSpy = vi.spyOn(component.backRequested, 'emit');

    const buttons = fixture.nativeElement.querySelectorAll('button');
    buttons[0].click();
    buttons[1].click();

    expect(backSpy).toHaveBeenCalled();
    expect(refreshSpy).toHaveBeenCalledWith(42);
  });
});
