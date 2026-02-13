import { Component, input, provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Icon } from 'app/components/icon/icon';
import { HistoryService } from '../../services/history.service';
import { HistoryPanel } from './history-panel';

@Component({
  selector: 'app-icon',
  template: '',
})
class MockIconComponent {
  readonly iconCode = input.required<string>();
}

describe('HistoryPanel', () => {
  let component: HistoryPanel;
  let fixture: ComponentFixture<HistoryPanel>;
  let historyServiceMock: {
    undoStack: ReturnType<typeof signal>;
    redoStack: ReturnType<typeof signal>;
    jumpTo: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    historyServiceMock = {
      undoStack: signal([{ id: '1', label: 'Action 1', timestamp: Date.now() }]),
      redoStack: signal([]),
      jumpTo: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [HistoryPanel],
      providers: [
        provideZonelessChangeDetection(),
        { provide: HistoryService, useValue: historyServiceMock },
      ],
    })
      .overrideComponent(HistoryPanel, {
        remove: { imports: [Icon] },
        add: { imports: [MockIconComponent] },
      })
      .compileComponents();

    fixture = TestBed.createComponent(HistoryPanel);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should show history items', () => {
    const items = fixture.nativeElement.querySelectorAll('li[role="option"]');
    // Root state + 1 action
    expect(items.length).toBe(2);
  });

  it('should call jumpTo when clicking an action', () => {
    const actionButton = fixture.nativeElement.querySelectorAll('button')[1];
    actionButton.click();
    expect(historyServiceMock.jumpTo).toHaveBeenCalledWith('1');
  });
});
