import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { DueDiligenceIndex } from './index';

describe('DueDiligenceIndex', () => {
  let fixture: ComponentFixture<DueDiligenceIndex>;
  let component: DueDiligenceIndex;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DueDiligenceIndex],
      providers: [
        provideRouter([]),
        provideZonelessChangeDetection(),
        {
          provide: ActivatedRoute,
          useValue: {
            firstChild: {
              snapshot: {
                paramMap: {
                  get: (key: string) => (key === 'id' ? '42' : null),
                },
              },
              firstChild: null,
            },
            snapshot: {
              paramMap: {
                get: () => null,
              },
            },
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceIndex);
    component = fixture.componentInstance;
  });

  it('creates the due diligence route shell', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('derives the active request id from the deepest child route', () => {
    fixture.detectChanges();
    expect(component['activeRequestId']()).toBe(42);
  });
});
