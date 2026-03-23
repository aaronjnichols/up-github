import { provideHttpClient } from '@angular/common/http';
import { NO_ERRORS_SCHEMA, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import Demo from './index';

function createMockPage() {
  return {
    getOperatorList: vi.fn().mockResolvedValue({ argsArray: [], fnArray: [] }),
    getTextContent: vi.fn().mockResolvedValue({ items: [] }),
    getViewport: vi.fn().mockReturnValue({
      convertToViewportPoint: (x: number, y: number) => [x, y],
      height: 100,
      scale: 1,
      width: 100,
    }),
    render: vi.fn().mockReturnValue({
      promise: Promise.resolve(),
    }),
  };
}

const { getPage } = vi.hoisted(() => ({
  getPage: vi.fn(),
}));

vi.mock('pdfjs-dist', () => {
  return {
    OPS: {
      paintImageMaskXObject: 83,
      paintImageXObject: 85,
      paintInlineImageXObject: 86,
      restore: 122,
      save: 10,
      transform: 12,
    },
    GlobalWorkerOptions: { workerSrc: '' },
    getDocument: vi.fn().mockReturnValue({
      promise: Promise.resolve({
        destroy: vi.fn(),
        numPages: 1,
        getPage,
      }),
    }),
  };
});

describe('Demo', () => {
  let fixture: ComponentFixture<Demo>;
  let createObjectUrlSpy: ReturnType<typeof vi.spyOn>;
  let revokeObjectUrlSpy: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    getPage.mockClear();
    getPage.mockResolvedValue(createMockPage());
    createObjectUrlSpy = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:test-demo.pdf');
    revokeObjectUrlSpy = vi.spyOn(URL, 'revokeObjectURL').mockImplementation((url) => void url);

    await TestBed.configureTestingModule({
      imports: [Demo],
      providers: [provideHttpClient(), provideZonelessChangeDetection()],
    })
      .overrideComponent(Demo, {
        set: {
          imports: [],
          schemas: [NO_ERRORS_SCHEMA],
          template: `
            <section>
              <h2>PDF Viewer Component</h2>
              <app-pdf-viewer></app-pdf-viewer>
              <pre>{{ pdfViewerCode }}</pre>
            </section>
          `,
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(Demo);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  afterEach(() => {
    createObjectUrlSpy.mockRestore();
    revokeObjectUrlSpy.mockRestore();
  });

  it('should render the PDF viewer showcase section', () => {
    expect(fixture.nativeElement.textContent).toContain('PDF Viewer Component');
    expect(fixture.componentInstance['demoPdfUrl']).toBe('blob:test-demo.pdf');
    expect(fixture.componentInstance['pdfViewerCode']).toContain(
      '<app-pdf-viewer [url]="demoPdfUrl" />',
    );
  });

  it('should revoke the generated PDF URL on destroy', () => {
    fixture.destroy();

    expect(revokeObjectUrlSpy).toHaveBeenCalledWith('blob:test-demo.pdf');
  });

  it('should expose grouped demo navigation metadata', () => {
    const demoGroups = fixture.componentInstance['demoGroups']();

    expect(demoGroups.map((group) => group.id)).toEqual([
      'actions-feedback',
      'inputs-pickers',
      'navigation-structure',
      'data-documents',
      'design-tokens',
    ]);
    expect(demoGroups.flatMap((group) => group.items.map((item) => item.id))).toContain('buttons');
    expect(demoGroups.flatMap((group) => group.items.map((item) => item.id))).toContain(
      'rich-text-editor',
    );
  });

  it('should filter demos by the search query', () => {
    fixture.componentInstance['demoSearchControl'].setValue('table');

    expect(fixture.componentInstance['filteredDemoGroups']().map((group) => group.id)).toEqual([
      'data-documents',
    ]);
    expect(
      fixture.componentInstance['filteredDemoGroups']()[0].items.map((item) => item.id),
    ).toEqual(['tables']);
    expect(fixture.componentInstance['demoGroupCount']()).toBe(1);
    expect(fixture.componentInstance['demoEntryCount']()).toBe(1);
    expect(fixture.componentInstance['isDemoVisible']('tables')).toBe(true);
    expect(fixture.componentInstance['isDemoVisible']('buttons')).toBe(false);
  });

  it('should scroll to a requested section without changing routes', () => {
    const section = document.createElement('section');
    section.id = 'design-tokens';
    const scrollIntoView = vi.fn();
    section.scrollIntoView = scrollIntoView;
    document.body.appendChild(section);
    const initialPathname = window.location.pathname;

    fixture.componentInstance['scrollToSection']('design-tokens');

    expect(scrollIntoView).toHaveBeenCalledWith({ behavior: 'smooth', block: 'start' });
    expect(window.location.pathname).toBe(initialPathname);
    expect(window.location.hash).toBe('#design-tokens');

    section.remove();
  });
});
