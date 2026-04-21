import { provideHttpClient } from '@angular/common/http';
import { NO_ERRORS_SCHEMA, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ToastService } from 'app/components/toast/toast.service';
import { vi } from 'vitest';
import { breakingErrorMockContracts, type BreakingErrorMockKind } from './breaking-error-mocks';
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

function expectBreakingErrorMockContract(kind: BreakingErrorMockKind, call: [string, RequestInit]) {
  const contract = breakingErrorMockContracts[kind];
  const [url, options] = call;
  expect(options.method).toBe('POST');
  const parsedUrl = new URL(url);
  expect(parsedUrl.pathname).toContain('/logs');
  const scenario = parsedUrl.searchParams.get('scenario');
  expect(scenario).toBeTruthy();
  expect(scenario).toContain('test');
  expect(parsedUrl.searchParams.get('testType')).toBe(contract.testType);
  const queryTimestampUtc = Number(parsedUrl.searchParams.get('timestampUtc'));
  expect(Number.isFinite(queryTimestampUtc)).toBe(true);
  expect(queryTimestampUtc).toBeGreaterThan(0);
  const body = JSON.parse(options.body as string);
  expect(body).toMatchObject({
    data: {
      category: contract.category,
      errorCode: contract.errorCode,
      isBreaking: true,
      mockType: contract.mockType,
      operationName: contract.operationName,
      source: contract.source,
      status: contract.status,
    },
    level: 'error',
  });
  expect(body.data.requestId).toContain(`demo-${kind}-`);
  expect(body.data.requestIdSource).toBe('demo-module');
  expect(body.data.testScenario).toBe(scenario);
  expect(body.data.timestampUtc).toBe(queryTimestampUtc);
  expect(typeof body.message).toBe('string');
  expect(body.message.length).toBeGreaterThan(0);
  if (kind === 'frontend') {
    expect(body.data.httpStatusNotApplicable).toBe(true);
    expect(body.data.uiSurface).toBe('demo-module');
    expect(body.data.error).toMatchObject({
      name: 'Error',
    });
    expect(body.data.serverErrorTraceId).toContain('demo-frontend-trace-');
  } else {
    expect(body.data.method).toBe('GET');
    expect(body.data.url).toBe('/demo/mock/backend-error');
    expect(typeof body.data.serverErrorDetail).toBe('string');
    expect(typeof body.data.serverErrorMessage).toBe('string');
    expect(body.data.serverErrorTraceId).toContain('demo-trace-');
  }

  return { body, queryTimestampUtc, scenario };
}

describe('Demo', () => {
  let fixture: ComponentFixture<Demo>;
  let createObjectUrlSpy: ReturnType<typeof vi.spyOn>;
  let fetchSpy: ReturnType<typeof vi.fn>;
  let revokeObjectUrlSpy: ReturnType<typeof vi.spyOn>;
  let toastServiceSpy: {
    error: ReturnType<typeof vi.fn>;
    success: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    getPage.mockClear();
    getPage.mockResolvedValue(createMockPage());
    createObjectUrlSpy = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:test-demo.pdf');
    revokeObjectUrlSpy = vi.spyOn(URL, 'revokeObjectURL').mockImplementation((url) => void url);
    fetchSpy = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
    });
    vi.stubGlobal('fetch', fetchSpy);
    toastServiceSpy = {
      error: vi.fn(),
      success: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [Demo],
      providers: [
        provideHttpClient(),
        provideZonelessChangeDetection(),
        { provide: ToastService, useValue: toastServiceSpy },
      ],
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
    vi.unstubAllGlobals();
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

  it('should post a frontend runtime mock contract to /logs', async () => {
    await fixture.componentInstance['triggerFrontendBreakingErrorMock']();

    expect(fetchSpy).toHaveBeenCalledTimes(1);
    const { body, queryTimestampUtc, scenario } = expectBreakingErrorMockContract(
      'frontend',
      fetchSpy.mock.calls[0] as [string, RequestInit],
    );
    expect(fixture.componentInstance['breakingErrorMockResult']()).toMatchObject({
      category: breakingErrorMockContracts.frontend.category,
      errorCode: breakingErrorMockContracts.frontend.errorCode,
      kind: 'frontend',
      notificationExpectation: 'immediate-alert-email',
      posted: true,
      responseStatus: 200,
      status: breakingErrorMockContracts.frontend.status,
      testScenario: scenario,
      timestampUtc: queryTimestampUtc,
    });
    expect(fixture.componentInstance['breakingErrorMockResult']()?.message).toBe(body.message);
    expect(toastServiceSpy.success).toHaveBeenCalledWith(
      'Breaking Error Posted',
      expect.stringContaining('Frontend runtime mock posted to /logs (status 200).'),
    );
  });

  it('should post a backend http 500 mock contract to /logs', async () => {
    await fixture.componentInstance['triggerBackendBreakingErrorMock']();

    expect(fetchSpy).toHaveBeenCalledTimes(1);
    const { body, queryTimestampUtc, scenario } = expectBreakingErrorMockContract(
      'backend',
      fetchSpy.mock.calls[0] as [string, RequestInit],
    );
    expect(fixture.componentInstance['breakingErrorMockResult']()).toMatchObject({
      category: breakingErrorMockContracts.backend.category,
      errorCode: breakingErrorMockContracts.backend.errorCode,
      kind: 'backend',
      notificationExpectation: 'immediate-alert-email',
      posted: true,
      responseStatus: 200,
      status: breakingErrorMockContracts.backend.status,
      testScenario: scenario,
      timestampUtc: queryTimestampUtc,
    });
    expect(fixture.componentInstance['breakingErrorMockResult']()?.message).toBe(body.message);
    expect(toastServiceSpy.success).toHaveBeenCalledWith(
      'Breaking Error Posted',
      expect.stringContaining('Backend HTTP 500 mock posted to /logs (status 200).'),
    );
  });
});
