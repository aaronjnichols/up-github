import { getTestBed } from '@angular/core/testing';
import {
  BrowserDynamicTestingModule,
  platformBrowserDynamicTesting,
} from '@angular/platform-browser-dynamic/testing';
import { AllEnterpriseModule, LicenseManager, ModuleRegistry } from 'ag-grid-enterprise';
import { afterEach, vi } from 'vitest';
import { AG_GRID_LICENSE_KEY } from './app/constants/ag-grid-license-key';

ModuleRegistry.registerModules([AllEnterpriseModule]);
LicenseManager.setLicenseKey(AG_GRID_LICENSE_KEY);

vi.mock('pdfjs-dist', () => {
  return {
    GlobalWorkerOptions: { workerSrc: '' },
    getDocument: vi.fn().mockImplementation(() => {
      return {
        promise: Promise.resolve({
          destroy: vi.fn(),
          numPages: 1,
          getPage: vi.fn().mockResolvedValue({
            getViewport: vi.fn().mockReturnValue({
              height: 100,
              scale: 1,
              width: 100,
            }),
            render: vi.fn().mockReturnValue({
              promise: Promise.resolve(),
            }),
          }),
        }),
      };
    }),
  };
});

try {
  getTestBed().initTestEnvironment(BrowserDynamicTestingModule, platformBrowserDynamicTesting());
} catch {
  // Already initialized by Angular CLI
}

afterEach(() => {
  try {
    getTestBed().resetTestingModule();
  } catch {
    // No-op if no active testing module
  }
  vi.clearAllMocks();
  vi.useRealTimers();
});

Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: vi.fn().mockImplementation((query) => ({
    matches: false,
    media: query,
    onchange: null,
    addListener: vi.fn(),
    removeListener: vi.fn(),
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    dispatchEvent: vi.fn(),
  })),
});

if (typeof HTMLDialogElement === 'undefined') {
  class MockHTMLDialogElement extends HTMLElement {
    open = false;

    showModal() {
      this.open = true;
      this.setAttribute('open', '');
    }

    close() {
      this.open = false;
      this.removeAttribute('open');
    }
  }

  (globalThis as unknown as { HTMLDialogElement: typeof MockHTMLDialogElement }).HTMLDialogElement =
    MockHTMLDialogElement;
}

Object.defineProperty(HTMLElement.prototype, 'showModal', {
  writable: true,
  configurable: true,
  value: function (this: HTMLElement) {
    (this as unknown as { open: boolean }).open = true;
    this.setAttribute('open', '');
  },
});

Object.defineProperty(HTMLElement.prototype, 'close', {
  writable: true,
  configurable: true,
  value: function (this: HTMLElement) {
    (this as unknown as { open: boolean }).open = false;
    this.removeAttribute('open');
  },
});

Object.defineProperty(HTMLElement.prototype, 'showPopover', {
  writable: true,
  configurable: true,
  value: function (this: HTMLElement) {
    this.setAttribute('popover-open', '');
  },
});

Object.defineProperty(HTMLElement.prototype, 'hidePopover', {
  writable: true,
  configurable: true,
  value: function (this: HTMLElement) {
    this.removeAttribute('popover-open');
  },
});

Object.defineProperty(HTMLCanvasElement.prototype, 'getContext', {
  writable: true,
  configurable: true,
  value: function () {
    return {
      fillRect: vi.fn(),
      clearRect: vi.fn(),
      getImageData: vi.fn(),
      putImageData: vi.fn(),
      createImageData: vi.fn(),
      setTransform: vi.fn(),
      drawImage: vi.fn(),
      save: vi.fn(),
      restore: vi.fn(),
      beginPath: vi.fn(),
      moveTo: vi.fn(),
      lineTo: vi.fn(),
      clip: vi.fn(),
      rect: vi.fn(),
      arc: vi.fn(),
      fill: vi.fn(),
      stroke: vi.fn(),
      measureText: vi.fn().mockReturnValue({ width: 0 }),
      transform: vi.fn(),
      translate: vi.fn(),
      scale: vi.fn(),
      rotate: vi.fn(),
    };
  },
});

class MockDOMMatrix {
  a = 1;
  b = 0;
  c = 0;
  d = 1;
  e = 0;
  f = 0;
  m11 = 1;
  m12 = 0;
  m13 = 0;
  m14 = 0;
  m21 = 0;
  m22 = 1;
  m23 = 0;
  m24 = 0;
  m31 = 0;
  m32 = 0;
  m33 = 1;
  m34 = 0;
  m41 = 0;
  m42 = 0;
  m43 = 0;
  m44 = 1;
  is2D = true;
  isIdentity = true;

  constructor() {
    // Mock implementation
  }

  multiply() {
    return this;
  }
  translate() {
    return this;
  }
  scale() {
    return this;
  }
  rotate() {
    return this;
  }
  inverse() {
    return this;
  }
  transformPoint() {
    return { x: 0, y: 0, z: 0, w: 1 };
  }
}

(globalThis as unknown as { DOMMatrix: typeof MockDOMMatrix }).DOMMatrix = MockDOMMatrix;

const originalAddEventListener = EventTarget.prototype.addEventListener;
EventTarget.prototype.addEventListener = function (
  type: string,
  listener: EventListenerOrEventListenerObject | null,
  options?: boolean | AddEventListenerOptions,
) {
  try {
    if (options && typeof options === 'object' && 'signal' in options) {
      if (!options.signal) {
        // eslint-disable-next-line @typescript-eslint/no-unused-vars
        const { signal, ...rest } = options;
        return originalAddEventListener.call(this, type, listener, rest);
      }
    }
    return originalAddEventListener.call(this, type, listener, options);
  } catch {
    return originalAddEventListener.call(this, type, listener);
  }
};

Object.defineProperty(window, 'ResizeObserver', {
  writable: true,
  value: class ResizeObserver {
    observe() {
      // Mock implementation
    }
    unobserve() {
      // Mock implementation
    }
    disconnect() {
      // Mock implementation
    }
  },
});

Object.defineProperty(window, 'IntersectionObserver', {
  writable: true,
  value: class IntersectionObserver {
    constructor() {
      // Mock implementation
    }
    observe() {
      // Mock implementation
    }
    unobserve() {
      // Mock implementation
    }
    disconnect() {
      // Mock implementation
    }
  },
});

type XHROpen = XMLHttpRequest['open'];
const originalXmlHttpRequestOpen: XHROpen = XMLHttpRequest.prototype.open;
XMLHttpRequest.prototype.open = function (
  method: string,
  url: string | URL,
  async?: boolean,
  username?: string | null,
  password?: string | null,
): void {
  const requestUrl = typeof url === 'string' ? url : url.toString();
  if (requestUrl.startsWith('https://localhost:7188/')) {
    throw new Error(`Unexpected real HTTP request in unit tests: ${requestUrl}`);
  }
  return originalXmlHttpRequestOpen.call(this, method, url, async ?? true, username, password);
};

const originalFetch = globalThis.fetch;
if (originalFetch) {
  globalThis.fetch = async (input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
    const requestUrl =
      typeof input === 'string' ? input : input instanceof URL ? input.toString() : input.url;
    if (
      requestUrl.startsWith('https://localhost:7188/') ||
      requestUrl.startsWith('http://localhost:7188/')
    ) {
      throw new Error(`Unexpected real HTTP request in unit tests: ${requestUrl}`);
    }
    return originalFetch(input, init);
  };
}

type CssGlobal = {
  escape: (value: string) => string;
  supports: (...args: unknown[]) => boolean;
};

const escapeCssSelector = (value: string): string => {
  const input = String(value);
  const length = input.length;
  let index = -1;
  let output = '';
  while (++index < length) {
    const codeUnit = input.charCodeAt(index);
    if (codeUnit === 0x0000) {
      output += '\uFFFD';
      continue;
    }
    if (
      (codeUnit >= 0x0001 && codeUnit <= 0x001f) ||
      codeUnit === 0x007f ||
      (index === 0 && codeUnit >= 0x0030 && codeUnit <= 0x0039) ||
      (index === 1 && codeUnit >= 0x0030 && codeUnit <= 0x0039 && input.charCodeAt(0) === 0x002d)
    ) {
      output += `\\${codeUnit.toString(16)} `;
      continue;
    }
    if (index === 0 && codeUnit === 0x002d && length === 1) {
      output += '\\-';
      continue;
    }
    if (
      codeUnit >= 0x0080 ||
      codeUnit === 0x002d ||
      codeUnit === 0x005f ||
      (codeUnit >= 0x0030 && codeUnit <= 0x0039) ||
      (codeUnit >= 0x0041 && codeUnit <= 0x005a) ||
      (codeUnit >= 0x0061 && codeUnit <= 0x007a)
    ) {
      output += input.charAt(index);
      continue;
    }
    output += `\\${input.charAt(index)}`;
  }
  return output;
};

if (typeof window.CSS === 'undefined') {
  (window as unknown as { CSS: CssGlobal }).CSS = {
    escape: escapeCssSelector,
    supports: () => false,
  };
} else if (typeof window.CSS.escape !== 'function') {
  (window.CSS as CssGlobal).escape = escapeCssSelector;
}

if (typeof window.CSS.escape !== 'function') {
  window.CSS.escape = (value: string) => value.replace(/[^a-zA-Z0-9_-]/g, '\\$&');
}

const originalConsoleError = console.error;
console.error = (...args: unknown[]) => {
  const message = args[0]?.toString() || '';
  if (
    message.includes('matchMedia') ||
    message.includes('AbortSignal') ||
    message.includes('ResizeObserver') ||
    message.includes('Not implemented: HTMLFormElement.prototype.requestSubmit') ||
    message.includes("Not implemented: HTMLCanvasElement's getContext()")
  ) {
    return;
  }
  originalConsoleError.apply(console, args);
};

const originalConsoleWarn = console.warn;
console.warn = (...args: unknown[]) => {
  const message = args[0]?.toString() || '';
  if (message.includes('matchMedia') || message.includes('AbortSignal')) {
    return;
  }
  originalConsoleWarn.apply(console, args);
};
