import { provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { SignalRService } from 'app/services/signalr/signalr.service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { TaskTrackerStore } from '../../services/store';
import { TaskTrackerLayout } from './layout';

describe('TaskTrackerLayout', () => {
  let component: TaskTrackerLayout;
  let fixture: ComponentFixture<TaskTrackerLayout>;
  let projects: ReturnType<typeof signal<{ id: number }[]>>;
  let connectionState: ReturnType<typeof signal<'connected' | 'reconnecting'>>;
  let routerMock: {
    navigate: ReturnType<typeof vi.fn>;
  };
  let storeMock: {
    applyTemplate: ReturnType<typeof vi.fn>;
    createProject: ReturnType<typeof vi.fn>;
    disposeSignalR: ReturnType<typeof vi.fn>;
    handleReconnect: ReturnType<typeof vi.fn>;
    initSignalR: ReturnType<typeof vi.fn>;
    joinNewProjectGroup: ReturnType<typeof vi.fn>;
    loadHierarchy: ReturnType<typeof vi.fn>;
    loadMyProjects: ReturnType<typeof vi.fn>;
    loadTemplates: ReturnType<typeof vi.fn>;
    projects: typeof projects;
  };

  beforeEach(async () => {
    projects = signal<{ id: number }[]>([]);
    connectionState = signal<'connected' | 'reconnecting'>('connected');
    routerMock = {
      navigate: vi.fn(() => Promise.resolve(true)),
    };
    storeMock = {
      applyTemplate: vi.fn(() => of({ id: 11 })),
      createProject: vi.fn(() => of({ id: 10 })),
      disposeSignalR: vi.fn(() => Promise.resolve()),
      handleReconnect: vi.fn(() => Promise.resolve()),
      initSignalR: vi.fn(() => Promise.resolve()),
      joinNewProjectGroup: vi.fn(() => Promise.resolve()),
      loadHierarchy: vi.fn(),
      loadMyProjects: vi.fn(),
      loadTemplates: vi.fn(),
      projects,
    };

    await TestBed.configureTestingModule({
      imports: [TaskTrackerLayout],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: TaskTrackerStore,
          useValue: storeMock,
        },
        {
          provide: SignalRService,
          useValue: {
            connectionState,
          },
        },
        {
          provide: Router,
          useValue: routerMock,
        },
      ],
    })
      .overrideComponent(TaskTrackerLayout, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(TaskTrackerLayout);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should load initial data and initialize signalr on create', () => {
    expect(storeMock.loadMyProjects).toHaveBeenCalledOnce();
    expect(storeMock.loadHierarchy).toHaveBeenCalledOnce();
    expect(storeMock.loadTemplates).toHaveBeenCalledOnce();
    expect(storeMock.initSignalR).toHaveBeenCalledOnce();
  });

  it('should join a project group when a new project appears after initialization', async () => {
    storeMock.joinNewProjectGroup.mockClear();

    projects.set([{ id: 42 }]);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(storeMock.joinNewProjectGroup).toHaveBeenCalledWith(42);
  });

  it('should handle reconnect when the signalr connection recovers', async () => {
    storeMock.handleReconnect.mockClear();

    connectionState.set('reconnecting');
    fixture.detectChanges();
    connectionState.set('connected');
    fixture.detectChanges();
    await fixture.whenStable();

    expect(storeMock.handleReconnect).toHaveBeenCalledOnce();
  });

  it('should dispose signalr on destroy', async () => {
    fixture.destroy();
    await fixture.whenStable();

    expect(storeMock.disposeSignalR).toHaveBeenCalledOnce();
  });

  it('should create a project when no template is selected', () => {
    component['showProjectModal'].set(true);

    component['onProjectFormSubmit']({
      description: 'Project description',
      name: 'Project Alpha',
      templateId: null,
    });

    expect(storeMock.createProject).toHaveBeenCalledWith({
      description: 'Project description',
      name: 'Project Alpha',
      templateId: null,
    });
    expect(component['showProjectModal']()).toBe(false);
    expect(routerMock.navigate).toHaveBeenCalledWith(['/task-tracker', 'projects', 10]);
  });

  it('should apply a template when a template id is provided', () => {
    component['showProjectModal'].set(true);

    component['onProjectFormSubmit']({
      description: 'From template',
      name: 'Templated Project',
      templateId: 7,
    });

    expect(storeMock.applyTemplate).toHaveBeenCalledWith(7, 'Templated Project', 'From template');
    expect(component['showProjectModal']()).toBe(false);
    expect(routerMock.navigate).toHaveBeenCalledWith(['/task-tracker', 'projects', 11]);
  });
});
