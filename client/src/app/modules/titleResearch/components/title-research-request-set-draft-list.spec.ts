import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FileUploadEndpointConfig } from 'app/components/file-upload/file-upload.models';
import { vi } from 'vitest';
import { TitleResearchRequestSetDraftList } from './title-research-request-set-draft-list';

describe('TitleResearchRequestSetDraftList', () => {
  let fixture: ComponentFixture<TitleResearchRequestSetDraftList>;
  let component: TitleResearchRequestSetDraftList;

  const endpoint: FileUploadEndpointConfig = {
    url: '/title-research/request-set-draft',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchRequestSetDraftList],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchRequestSetDraftList);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('requestSets', [
      { localId: 'set-1', correlationKey: 'Parcel A', files: [] },
    ]);
    fixture.componentRef.setInput('requestSetFileUploadEndpoint', endpoint);
    fixture.componentRef.setInput('totalDraftFiles', 0);
    fixture.componentRef.setInput('canSubmit', false);
    fixture.detectChanges();
  });

  it('should render request set totals and disable submit when invalid', () => {
    expect(fixture.nativeElement.textContent).toContain('Request sets');
    expect(fixture.nativeElement.textContent).toContain('1 total');
    expect(component.canSubmit()).toBe(false);
  });

  it('should emit submitRequested when the submit button is clicked', () => {
    const emitSpy = vi.spyOn(component.submitRequested, 'emit');
    fixture.componentRef.setInput('canSubmit', true);
    fixture.detectChanges();

    const submitButton = fixture.nativeElement.querySelectorAll('button');
    submitButton[submitButton.length - 1].click();

    expect(emitSpy).toHaveBeenCalled();
  });
});
