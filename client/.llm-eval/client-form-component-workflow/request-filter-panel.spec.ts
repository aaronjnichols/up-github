import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  BrowserDynamicTestingModule,
  platformBrowserDynamicTesting,
} from '@angular/platform-browser-dynamic/testing';
import { RequestFilterPanel } from './request-filter-panel';

try {
  TestBed.initTestEnvironment(BrowserDynamicTestingModule, platformBrowserDynamicTesting());
} catch {
}

describe('RequestFilterPanel', () => {
  let component: RequestFilterPanel;
  let fixture: ComponentFixture<RequestFilterPanel>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RequestFilterPanel],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(RequestFilterPanel);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    TestBed.resetTestingModule();
  });

  it('disables apply while busy', () => {
    fixture.componentRef.setInput('busy', true);
    fixture.detectChanges();

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('[data-testid="apply"]');
    expect(button.disabled).toBe(true);
  });

  it('requires a non-empty trimmed query before enabling apply', () => {
    component.onQueryInput('   ');
    fixture.detectChanges();

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('[data-testid="apply"]');
    expect(button.disabled).toBe(true);
  });

  it('emits the trimmed query and archived flag', () => {
    const emitted: Array<{ query: string; includeArchived: boolean }> = [];
    component.filtersApplied.subscribe((value) => emitted.push(value));

    component.onQueryInput('  title research  ');
    component.toggleIncludeArchived(true);
    fixture.detectChanges();

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('[data-testid="apply"]');
    button.click();

    expect(emitted).toEqual([
      {
        query: 'title research',
        includeArchived: true,
      },
    ]);
  });
});
