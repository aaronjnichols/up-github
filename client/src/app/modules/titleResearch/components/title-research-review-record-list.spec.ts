import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormArray, FormGroup } from '@angular/forms';
import { TitleResearchReviewRecordList } from './title-research-review-record-list';
import {
  createTitleResearchRecordGroup,
  titleResearchFieldDefinitions,
  TitleResearchRecordForm,
  TitleResearchRecordsForm,
} from './title-research-review.models';

describe('TitleResearchReviewRecordList', () => {
  let fixture: ComponentFixture<TitleResearchReviewRecordList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchReviewRecordList],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchReviewRecordList);
  });

  it('should render an empty-state message when no records remain', () => {
    const form: TitleResearchRecordsForm = new FormGroup({
      records: new FormArray<TitleResearchRecordForm>([]),
    });

    fixture.componentRef.setInput('form', form);
    fixture.componentRef.setInput('recordsArray', form.controls.records);
    fixture.componentRef.setInput('fieldDefinitions', titleResearchFieldDefinitions);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('All extracted rows were removed.');
  });

  it('should render record cards when records exist', () => {
    const form: TitleResearchRecordsForm = new FormGroup({
      records: new FormArray([createTitleResearchRecordGroup({ instrument: 'Instrument A' })]),
    });

    fixture.componentRef.setInput('form', form);
    fixture.componentRef.setInput('recordsArray', form.controls.records);
    fixture.componentRef.setInput('fieldDefinitions', titleResearchFieldDefinitions);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Record 1');
  });
});
