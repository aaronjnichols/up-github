import {
  Component,
  CUSTOM_ELEMENTS_SCHEMA,
  provideZonelessChangeDetection,
  signal,
} from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { WhiteboardElement } from '../../viewmodels/whiteboard-element';
import { InlineTextEditor } from './inline-text-editor';

@Component({
  template: `
    @if (show) {
      <app-inline-text-editor
        [element]="element"
        [initialText]="initialText"
        (finished)="onFinished($event)"
        (cancelled)="onCancelled()" />
    }
  `,
  imports: [InlineTextEditor],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
})
class TestHost {
  element: WhiteboardElement = {
    id: '1',
    type: 'text',
    x: 100,
    y: 100,
    width: 100,
    height: 30,
    rotation: 0,
    zIndex: 0,
    style: { fontSize: 16, fontFamily: 'sans-serif', strokeColor: 'black' },
    data: { text: 'test' },
  } as WhiteboardElement;
  initialText = 'test';
  show = true;

  onFinished = vi.fn();
  onCancelled = vi.fn();
}

describe('InlineTextEditor', () => {
  let fixture: ComponentFixture<TestHost>;
  let host: TestHost;
  let stateServiceSpy: {
    viewport: ReturnType<typeof signal>;
    elements: ReturnType<typeof signal>;
    updateElement: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    stateServiceSpy = {
      viewport: signal({ x: 0, y: 0, zoom: 1 }),
      elements: signal([]),
      updateElement: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [TestHost],
      providers: [
        provideZonelessChangeDetection(),
        { provide: WhiteboardStateService, useValue: stateServiceSpy },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TestHost);
    host = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(fixture.nativeElement.querySelector('app-inline-text-editor')).toBeTruthy();
  });

  it('should use sticky editor styling when editing sticky notes', () => {
    fixture.destroy();
    fixture = TestBed.createComponent(TestHost);
    host = fixture.componentInstance;
    host.element = {
      ...host.element,
      type: 'sticky',
      style: {
        ...host.element.style,
        fillColor: '#fef08a',
      },
      data: { text: 'Double click to edit' },
    } as WhiteboardElement;
    host.initialText = 'Double click to edit';
    fixture.detectChanges();

    const textarea = fixture.nativeElement.querySelector('textarea') as HTMLTextAreaElement;

    expect(textarea.style.textAlign).toBe('left');
    expect(textarea.style.lineHeight).toContain('px');
    expect(textarea.style.background).toContain('rgb(254, 240, 138)');
  });
});
