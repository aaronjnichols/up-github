import { Component, input, provideZonelessChangeDetection, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Icon } from 'app/components/icon/icon';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { ToolPalette } from './tool-palette';

@Component({
  selector: 'app-icon',
  template: '',
})
class MockIconComponent {
  readonly iconCode = input.required<string>();
}

describe('ToolPalette', () => {
  let component: ToolPalette;
  let fixture: ComponentFixture<ToolPalette>;
  let stateServiceMock: {
    currentTool: ReturnType<typeof signal>;
  };

  beforeEach(async () => {
    stateServiceMock = {
      currentTool: signal('select'),
    };

    await TestBed.configureTestingModule({
      imports: [ToolPalette],
      providers: [
        provideZonelessChangeDetection(),
        { provide: WhiteboardStateService, useValue: stateServiceMock },
      ],
    })
      .overrideComponent(ToolPalette, {
        remove: { imports: [Icon] },
        add: { imports: [MockIconComponent] },
      })
      .compileComponents();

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
    expect(stateServiceMock.currentTool()).toBe('pen');
  });

  it('should highlight current tool', () => {
    stateServiceMock.currentTool.set('rectangle');
    fixture.detectChanges();
    const rectButton = fixture.nativeElement.querySelector('button[title^="Rectangle"]');
    expect(rectButton.classList.contains('btn-primary')).toBe(true);
  });
});
