import { NO_ERRORS_SCHEMA, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ObservatoryActivityLog } from 'app/modules/observatory/models/observatory-activity-log';
import { ObservatoryService } from 'app/modules/observatory/services/observatory-service';
import { ObservatoryIndex } from 'app/modules/observatory/views/index/index';
import { of, throwError } from 'rxjs';
import type { MockedObject } from 'vitest';

type ObservatoryIndexTestAccess = {
  showHistorical: () => boolean;
  onHistoricalChanged: (checked: boolean) => void;
  loadLogs: (forceRefresh?: boolean) => void;
  columnDefs: () => { field?: string }[];
  logs: () => ObservatoryActivityLog[];
  errorMessage: () => string;
  isLoading: () => boolean;
};

describe('ObservatoryIndex', () => {
  let component: ObservatoryIndex;
  let fixture: ComponentFixture<ObservatoryIndex>;
  let observatoryService: MockedObject<ObservatoryService>;
  let componentAccess: ObservatoryIndexTestAccess;

  beforeEach(async () => {
    const observatoryServiceMock = {
      getLogs: vi.fn().mockReturnValue(of([])),
    };

    await TestBed.configureTestingModule({
      imports: [ObservatoryIndex],
      providers: [
        provideZonelessChangeDetection(),
        { provide: ObservatoryService, useValue: observatoryServiceMock },
      ],
      schemas: [NO_ERRORS_SCHEMA],
    })
      .overrideComponent(ObservatoryIndex, {
        set: {
          imports: [],
          schemas: [NO_ERRORS_SCHEMA],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(ObservatoryIndex);
    component = fixture.componentInstance;
    componentAccess = component as unknown as ObservatoryIndexTestAccess;
    observatoryService = TestBed.inject(ObservatoryService) as MockedObject<ObservatoryService>;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load active logs on init', () => {
    fixture.detectChanges();

    expect(observatoryService.getLogs).toHaveBeenCalledWith(false, false);
    expect(componentAccess.showHistorical()).toBe(false);
  });

  it('should load historical logs when toggled on', () => {
    fixture.detectChanges();
    (observatoryService.getLogs as ReturnType<typeof vi.fn>).mockClear();

    componentAccess.onHistoricalChanged(true);

    expect(componentAccess.showHistorical()).toBe(true);
    expect(observatoryService.getLogs).toHaveBeenCalledWith(true, false);
  });

  it('should hide ended columns for active logs', () => {
    const fields = componentAccess.columnDefs().map((x) => x.field);

    expect(fields).not.toContain('ended');
    expect(fields).not.toContain('endReason');
  });

  it('should show ended columns for historical logs', () => {
    componentAccess.onHistoricalChanged(true);

    const fields = componentAccess.columnDefs().map((x) => x.field);

    expect(fields).toContain('ended');
    expect(fields).toContain('endReason');
  });

  it('should set error message when load fails', () => {
    (observatoryService.getLogs as ReturnType<typeof vi.fn>).mockReturnValue(
      throwError(() => new Error('failure')),
    );

    componentAccess.loadLogs();

    expect(componentAccess.logs()).toEqual([]);
    expect(componentAccess.errorMessage()).toBe('Unable to load observatory activity logs.');
    expect(componentAccess.isLoading()).toBe(false);
  });
});
