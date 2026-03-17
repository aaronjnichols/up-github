import { CUSTOM_ELEMENTS_SCHEMA, provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { ToolPalette } from './tool-palette';

describe('ToolPalette', () => {
  let component: ToolPalette;
  let fixture: ComponentFixture<ToolPalette>;
  let stateServiceMock: {
    currentTool: ReturnType<typeof signal>;
    setTool: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    stateServiceMock = {
      currentTool: signal('select'),
      setTool: vi.fn((tool: string) => stateServiceMock.currentTool.set(tool)),
    };

    await TestBed.configureTestingModule({
      imports: [ToolPalette],
      providers: [
        provideZonelessChangeDetection(),
        { provide: WhiteboardStateService, useValue: stateServiceMock },
      ],
      schemas: [CUSTOM_ELEMENTS_SCHEMA],
    }).compileComponents();

    fixture = TestBed.createComponent(ToolPalette);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should set tool when clicked', () => {
    const penButton = fixture.nativeElement.querySelector('button[title^="Pen"]');
    penButton.click();
    expect(stateServiceMock.setTool).toHaveBeenCalledWith('pen');
    expect(stateServiceMock.currentTool()).toBe('pen');
  });

  it('should highlight current tool', () => {
    stateServiceMock.currentTool.set('rectangle');
    fixture.detectChanges();
    const rectButton = fixture.nativeElement.querySelector('button[title^="Rectangle"]');
    expect(rectButton.classList.contains('btn-primary')).toBe(true);
  });
});
