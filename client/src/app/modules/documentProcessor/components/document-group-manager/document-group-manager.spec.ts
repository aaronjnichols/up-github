import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import {
  DocumentGroupResponse,
  DocumentResponse,
} from 'app/modules/documentProcessor/viewmodels/document-group.viewmodel';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { of } from 'rxjs';
import { DocumentGroupManager } from './document-group-manager';

describe('DocumentGroupManager', () => {
  let component: DocumentGroupManager;
  let fixture: ComponentFixture<DocumentGroupManager>;
  let documentProcessorService: DocumentProcessorService;

  const mockGroup: DocumentGroupResponse = {
    id: 1,
    code: 'test-code',
    name: 'Test Group',
    description: 'Test Description',
    isActive: true,
    createdUtc: 123456789,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DocumentGroupManager],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: DocumentProcessorService,
          useValue: {
            getDocuments: () => of([]),
            getDocumentGroupSecurityGroups: () => of([]),
            updateDocumentGroup: () => of(mockGroup),
            uploadFiles: () => of(void 0),
            finalizeDocumentGroup: () => of(void 0),
            deleteDocumentGroup: () => of(void 0),
          },
        },
        {
          provide: TelemetryContextService,
          useValue: {
            recordAction: vi.fn(),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DocumentGroupManager);
    component = fixture.componentInstance;
    documentProcessorService = TestBed.inject(DocumentProcessorService);
    fixture.componentRef.setInput('group', mockGroup);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize with group details', () => {
    expect(component['nameControl'].value).toBe(mockGroup.name);
    expect(component['descriptionControl'].value).toBe(mockGroup.description);
    expect(component['searchHintControl'].value).toBe('');
  });

  it('should toggle edit mode', () => {
    expect(component['isEditing']()).toBe(false);
    component['toggleEdit']();
    expect(component['isEditing']()).toBe(true);
    component['toggleEdit']();
    expect(component['isEditing']()).toBe(false);
  });

  it('should update group details', () => {
    const updatedGroup = { ...mockGroup, name: 'Updated Name', searchHint: null };
    vi.spyOn(documentProcessorService, 'updateDocumentGroup').mockReturnValue(of(updatedGroup));
    const groupUpdatedSpy = vi.spyOn(component.groupUpdated, 'emit');

    component['toggleEdit']();
    component['nameControl'].setValue('Updated Name');
    component['updateGroup']();

    expect(documentProcessorService.updateDocumentGroup).toHaveBeenCalledWith(mockGroup.code, {
      name: 'Updated Name',
      description: mockGroup.description,
      searchHint: null,
      isActive: mockGroup.isActive,
    });
    expect(groupUpdatedSpy).toHaveBeenCalledWith(updatedGroup);
    expect(component['isEditing']()).toBe(false);
  });

  it('should toggle add documents mode', () => {
    expect(component['isAddingDocuments']()).toBe(false);
    component['toggleAddDocuments']();
    expect(component['isAddingDocuments']()).toBe(true);
    component['toggleAddDocuments']();
    expect(component['isAddingDocuments']()).toBe(false);
  });

  it('should close add documents mode after successful upload', () => {
    vi.spyOn(documentProcessorService, 'uploadFiles').mockReturnValue(of(void 0));
    component['toggleAddDocuments']();
    component['selectedFiles'].set([new File([], 'test.txt')]);

    component['uploadFiles']();

    expect(component['isAddingDocuments']()).toBe(false);
    expect(component['selectedFiles']().length).toBe(0);
  });

  it('should compute hasUnprocessedDocuments correctly', () => {
    const docs = [
      { id: 1, chunkingStartUtc: 123 } as DocumentResponse,
      { id: 2, chunkingStartUtc: null } as DocumentResponse,
    ];
    component['documents'].set(docs);
    expect(component['hasUnprocessedDocuments']()).toBe(true);

    component['documents'].set([{ id: 1, chunkingStartUtc: 123 } as DocumentResponse]);
    expect(component['hasUnprocessedDocuments']()).toBe(false);
  });
});
