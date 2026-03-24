import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchRequestRunbookCard } from './title-research-request-runbook-card';

describe('TitleResearchRequestRunbookCard', () => {
  let fixture: ComponentFixture<TitleResearchRequestRunbookCard>;
  let component: TitleResearchRequestRunbookCard;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchRequestRunbookCard],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchRequestRunbookCard);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should render the export copy', () => {
    expect(fixture.nativeElement.textContent).toContain('Download the full request runbook');
  });

  it('should emit when download is requested', () => {
    const emitSpy = vi.spyOn(component.runbookRequested, 'emit');

    fixture.nativeElement.querySelector('button').click();

    expect(emitSpy).toHaveBeenCalled();
  });
});
