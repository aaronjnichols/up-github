import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { IFrameRenderer } from 'app/components/iframe-renderer/iframe-renderer';
import { credentialsInterceptor } from 'app/services/credentials-interceptor';
import { NavigationService } from 'app/services/navigation-service';

describe('IFrameRenderer', () => {
  let component: IFrameRenderer;
  let fixture: ComponentFixture<IFrameRenderer>;
  let mockNavigationService: Partial<NavigationService>;

  beforeEach(async () => {
    mockNavigationService = {
      lookUpURL: vi.fn().mockReturnValue(''),
    };
    await TestBed.configureTestingModule({
      imports: [IFrameRenderer],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([credentialsInterceptor])),
        provideHttpClientTesting(),
        { provide: NavigationService, useValue: mockNavigationService },
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(IFrameRenderer);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
