import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
import { CanvasEventHandlerService } from '../../services/canvas-event-handler.service';
import { CanvasInteractionService } from '../../services/canvas-interaction.service';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { WhiteboardElement } from '../../viewmodels/whiteboard-element';
import { CanvasRenderer } from './canvas-renderer';

type CanvasRendererTestApi = {
  getArrowHeadSize(strokeWidth: number | undefined): number;
  renderElement(ctx: CanvasRenderingContext2D, el: WhiteboardElement): void;
  renderArrowHead(
    ctx: CanvasRenderingContext2D,
    x: number,
    y: number,
    angle: number,
    type: string,
    size: number,
  ): void;
  renderLine(ctx: CanvasRenderingContext2D, el: WhiteboardElement): void;
};

describe('CanvasRenderer', () => {
  let fixture: ComponentFixture<CanvasRenderer>;
  let component: CanvasRenderer;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      Object.defineProperty(globalThis, 'ResizeObserver', {
        configurable: true,
        writable: true,
        value: class {
          observe(): void {
            return;
          }
          disconnect(): void {
            return;
          }
        },
      });
    }

    await TestBed.configureTestingModule({
      imports: [CanvasRenderer],
      providers: [
        {
          provide: WhiteboardStateService,
          useValue: {
            elements: signal([]),
            viewport: signal({ x: 0, y: 0, zoom: 1 }),
            showGrid: signal(false),
            gridSize: signal(10),
            selectedElementIds: signal(new Set<string>()),
            selectedElements: signal([]),
          },
        },
        {
          provide: CanvasEventHandlerService,
          useValue: {
            state: signal({
              isDragging: false,
              isPanning: false,
              isErasing: false,
              isSelecting: false,
              activeHandle: null,
              activeElement: null,
              drawingPoints: [],
              elementsBeforeAction: [],
              selectionStart: null,
              selectionEnd: null,
              selectionStartIds: [],
              lastMousePos: { x: 0, y: 0 },
            }),
            connectionPreview: signal(null),
            getSelectionBox: vi.fn(() => null),
          },
        },
        {
          provide: CanvasInteractionService,
          useValue: {
            getLocalPoint: vi.fn(
              (element: WhiteboardElement, worldPoint: { x: number; y: number }) => ({
                x: worldPoint.x - element.x,
                y: worldPoint.y - element.y,
              }),
            ),
            getAnchorPoint: vi.fn(
              (element: WhiteboardElement, localOffsetX: number, localOffsetY: number) => ({
                x: element.x + localOffsetX,
                y: element.y + localOffsetY,
              }),
            ),
          },
        },
        {
          provide: ThemeSwitcher,
          useValue: {
            selectedTheme: signal<'light' | 'dark'>('light'),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CanvasRenderer);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    fixture.destroy();
  });

  it('should scale arrowheads with stroke width', () => {
    const testApi = component as unknown as CanvasRendererTestApi;
    const renderArrowHead = vi
      .spyOn(testApi, 'renderArrowHead')
      .mockImplementation(() => undefined);
    const ctx = {
      beginPath: vi.fn(),
      moveTo: vi.fn(),
      lineTo: vi.fn(),
      stroke: vi.fn(),
    } as unknown as CanvasRenderingContext2D;
    const element = {
      id: 'arrow-1',
      type: 'arrow',
      x: 0,
      y: 0,
      width: 100,
      height: 0,
      rotation: 0,
      zIndex: 0,
      style: {
        strokeColor: '#000000',
        strokeWidth: 6,
        endArrowHead: 'arrow',
      },
      data: {},
    } as WhiteboardElement;

    testApi.renderLine(ctx, element);

    expect(renderArrowHead).toHaveBeenCalledWith(ctx, 100, 0, expect.any(Number), 'arrow', 24);
  });

  it('should keep the default arrowhead size for thin arrows', () => {
    const testApi = component as unknown as CanvasRendererTestApi;

    expect(testApi.getArrowHeadSize(1)).toBe(12);
    expect(testApi.getArrowHeadSize(2)).toBe(12);
  });

  it('renders rich text content even when plain text is empty', () => {
    const testApi = component as unknown as CanvasRendererTestApi;
    const ctx = {
      save: vi.fn(),
      restore: vi.fn(),
      translate: vi.fn(),
      rotate: vi.fn(),
      setLineDash: vi.fn(),
      drawImage: vi.fn(),
      fillRect: vi.fn(),
      strokeRect: vi.fn(),
      beginPath: vi.fn(),
      fill: vi.fn(),
      stroke: vi.fn(),
      fillText: vi.fn(),
      clearRect: vi.fn(),
    } as unknown as CanvasRenderingContext2D;
    const renderRichText = vi
      .spyOn(
        testApi as CanvasRendererTestApi & { renderRichText: (...args: unknown[]) => boolean },
        'renderRichText',
      )
      .mockReturnValue(true);
    const element = {
      id: 'text-1',
      type: 'text',
      x: 0,
      y: 0,
      width: 120,
      height: 80,
      rotation: 0,
      zIndex: 0,
      style: {
        strokeColor: '#000000',
        fillColor: 'transparent',
        strokeWidth: 1,
        fontSize: 16,
        fontFamily: 'sans-serif',
      },
      data: {
        text: '',
        richHtml: '<p><img src="data:image/png;base64,abc" /></p>',
      },
    } as WhiteboardElement;

    testApi.renderElement(ctx, element);

    expect(renderRichText).toHaveBeenCalledWith(ctx, element, element.data);
  });
});
