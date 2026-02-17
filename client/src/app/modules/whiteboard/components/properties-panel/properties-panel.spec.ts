import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormsModule } from '@angular/forms';
import { HistoryService } from '../../services/history.service';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { PropertiesPanel } from './properties-panel';

describe('PropertiesPanel', () => {
  let component: PropertiesPanel;
  let fixture: ComponentFixture<PropertiesPanel>;
  let stateServiceMock: {
    selectedElements: ReturnType<typeof signal>;
    currentBoard: ReturnType<typeof signal>;
    snapToGrid: ReturnType<typeof signal>;
    showGrid: ReturnType<typeof signal>;
    gridSize: ReturnType<typeof signal>;
    updateBoardName: ReturnType<typeof vi.fn>;
    updateElement: ReturnType<typeof vi.fn>;
  };
  let historyServiceMock: {
    record: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    stateServiceMock = {
      selectedElements: signal([]),
      currentBoard: signal({ name: 'Test Board' }),
      snapToGrid: signal(true),
      showGrid: signal(true),
      gridSize: signal(10),
      updateBoardName: vi.fn(),
      updateElement: vi.fn(),
    };

    historyServiceMock = {
      record: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [PropertiesPanel, FormsModule],
      providers: [
        { provide: WhiteboardStateService, useValue: stateServiceMock },
        { provide: HistoryService, useValue: historyServiceMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PropertiesPanel);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should show board properties when no elements selected', () => {
    const boardNameInput = fixture.nativeElement.querySelector('input[type="text"]');
    expect(boardNameInput).toBeTruthy();
    expect(boardNameInput.value).toBe('Test Board');
  });

  it('should show element properties when elements selected', () => {
    stateServiceMock.selectedElements.set([
      { id: '1', type: 'rectangle', style: { strokeColor: '#000000' } },
    ]);
    fixture.detectChanges();

    const strokeColorInput = fixture.nativeElement.querySelector('input[type="color"]');
    expect(strokeColorInput).toBeTruthy();
  });

  it('should have correct host classes', () => {
    const host = fixture.nativeElement as HTMLElement;
    expect(host.classList.contains('w-80')).toBe(true);
    expect(host.classList.contains('flex-none')).toBe(true);
    expect(host.classList.contains('rounded-2xl')).toBe(true);
    expect(host.classList.contains('backdrop-blur')).toBe(true);
  });
});
