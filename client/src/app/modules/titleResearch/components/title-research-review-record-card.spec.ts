import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import {
  createTitleResearchRecordGroup,
  titleResearchFieldDefinitions,
} from './title-research-review.models';
import { TitleResearchReviewRecordCard } from './title-research-review-record-card';

describe('TitleResearchReviewRecordCard', () => {
  let fixture: ComponentFixture<TitleResearchReviewRecordCard>;
  let component: TitleResearchReviewRecordCard;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchReviewRecordCard],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchReviewRecordCard);
    component = fixture.componentInstance;
    fixture.componentRef.setInput(
      'recordGroup',
      createTitleResearchRecordGroup({
        instrument: 'Instrument A',
      }),
    );
    fixture.componentRef.setInput('recordIndex', 0);
    fixture.componentRef.setInput('fieldDefinitions', titleResearchFieldDefinitions);
    fixture.componentRef.setInput('activeFieldKey', 'instrument');
    fixture.detectChanges();
  });

  it('should highlight the selected field', () => {
    expect(fixture.nativeElement.textContent).toContain('Instrument');
    expect(fixture.nativeElement.querySelector('.border-primary')).not.toBeNull();
  });

  it('should emit remove and field selection events', () => {
    const removeSpy = vi.spyOn(component.removeRequested, 'emit');
    const selectSpy = vi.spyOn(component.fieldSelected, 'emit');

    fixture.nativeElement.querySelector('.border-primary').dispatchEvent(new FocusEvent('focusin'));
    fixture.nativeElement.querySelector('button').click();

    expect(selectSpy).toHaveBeenCalledWith({ recordIndex: 0, fieldKey: 'instrument' });
    expect(removeSpy).toHaveBeenCalledWith(0);
  });
});
