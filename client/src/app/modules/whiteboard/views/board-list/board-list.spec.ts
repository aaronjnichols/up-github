import { Component, input, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { Icon } from 'app/components/icon/icon';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { of } from 'rxjs';
import { WhiteboardApiService } from '../../services/whiteboard-api.service';
import { WhiteboardBoard } from '../../viewmodels/whiteboard-board';
import { BoardList } from './board-list';

@Component({
  selector: 'app-icon',
  template: '',
  standalone: true,
})
class MockIconComponent {
  readonly iconCode = input.required<string>();
}

describe('BoardList', () => {
  let component: BoardList;
  let fixture: ComponentFixture<BoardList>;
  let apiServiceMock: {
    getBoards: ReturnType<typeof vi.fn>;
    createBoard: ReturnType<typeof vi.fn>;
    deleteBoard: ReturnType<typeof vi.fn>;
  };
  let routerMock: {
    navigate: ReturnType<typeof vi.fn>;
  };
  let telemetryContextServiceMock: {
    recordAction: ReturnType<typeof vi.fn>;
    setOperationContext: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    apiServiceMock = {
      getBoards: vi.fn().mockReturnValue(of([])),
      createBoard: vi.fn(),
      deleteBoard: vi.fn(),
    };

    routerMock = {
      navigate: vi.fn(),
    };
    telemetryContextServiceMock = {
      recordAction: vi.fn(),
      setOperationContext: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [BoardList],
      providers: [
        provideZonelessChangeDetection(),
        { provide: WhiteboardApiService, useValue: apiServiceMock },
        { provide: Router, useValue: routerMock },
        { provide: TelemetryContextService, useValue: telemetryContextServiceMock },
      ],
    })
      .overrideComponent(BoardList, {
        remove: { imports: [Icon] },
        add: { imports: [MockIconComponent] },
      })
      .compileComponents();

    fixture = TestBed.createComponent(BoardList);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load boards on init', () => {
    expect(apiServiceMock.getBoards).toHaveBeenCalled();
  });

  it('should display hero section with description', () => {
    const heroSection = fixture.nativeElement.querySelector('header.rounded-2xl');
    expect(heroSection).toBeTruthy();
    expect(heroSection.textContent).toContain('Whiteboard Workspace');
    expect(heroSection.textContent).toContain('Build diagrams, sketch ideas');
  });

  it('should display board summary cards', () => {
    const features = fixture.nativeElement.querySelectorAll('header.rounded-2xl .rounded-xl');
    expect(features.length).toBeGreaterThanOrEqual(3);
    expect(features[0].textContent).toContain('My Boards');
    expect(features[1].textContent).toContain('Shared Boards');
    expect(features[2].textContent).toContain('Total');
  });

  it('should navigate to board when clicking open', () => {
    const boards = [
      { id: 1, name: 'Board 1', isOwner: true, modifiedUtc: Date.now() },
    ] as WhiteboardBoard[];
    apiServiceMock.getBoards.mockReturnValue(of(boards));
    component.loadBoards();
    fixture.detectChanges();

    const boardCard = fixture.nativeElement.querySelector('article.cursor-pointer');
    boardCard.click();
    expect(routerMock.navigate).toHaveBeenCalledWith(['/whiteboard', 1]);
  });

  it('should display empty state with call to action', () => {
    apiServiceMock.getBoards.mockReturnValue(of([]));
    component.loadBoards();
    fixture.detectChanges();

    const emptyState = fixture.nativeElement.querySelector('section.mt-5.rounded-2xl');
    expect(emptyState).toBeTruthy();
    expect(emptyState.textContent).toContain('Create your first board');
    expect(emptyState.textContent).toContain('Start a workspace and invite teammates');
  });

  it('should split owned and shared boards', () => {
    const boards = [
      { id: 1, name: 'My Board', isOwner: true, createdBy: 'amay', modifiedUtc: Date.now() },
      {
        id: 2,
        name: 'Shared Board',
        isOwner: false,
        createdBy: 'other-user',
        modifiedUtc: Date.now(),
      },
    ] as WhiteboardBoard[];
    apiServiceMock.getBoards.mockReturnValue(of(boards));
    component.loadBoards();
    fixture.detectChanges();

    const headingElements = Array.from(fixture.nativeElement.querySelectorAll('h2')) as Element[];
    const headings = headingElements.map((el) => el.textContent?.trim());
    expect(headings).toContain('My Boards');
    expect(headings).toContain('Shared Boards');
    expect(fixture.nativeElement.textContent).toContain('My Board');
    expect(fixture.nativeElement.textContent).toContain('Shared Board');
    expect(fixture.nativeElement.textContent).toContain('Owner other-user');
  });
});
