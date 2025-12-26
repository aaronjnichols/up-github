import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import { of } from 'rxjs';
import type { MockedObject } from 'vitest';
import { DocumentSearch } from './document-search';

describe('DocumentSearch', () => {
  let service: Partial<MockedObject<DocumentProcessorService>>;

  beforeEach(async () => {
    service = {
      searchDocuments: vi.fn(),
    } as Partial<MockedObject<DocumentProcessorService>>;

    await TestBed.configureTestingModule({
      imports: [DocumentSearch],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        { provide: DocumentProcessorService, useValue: service },
      ],
    }).compileComponents();
  });

  it('should create', () => {
    const fixture = TestBed.createComponent(DocumentSearch);
    const component = fixture.componentInstance;
    expect(component).toBeTruthy();
  });

  it('should display warning when no citations are found', () => {
    const fixture = TestBed.createComponent(DocumentSearch);
    const component = fixture.componentInstance;

    service.searchDocuments!.mockReturnValue(
      of({
        answer: 'Test answer',
        chunks: [],
      }),
    );

    component['query'].set('test query');
    component['search']();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('No citations were found for this answer.');
  });
});
