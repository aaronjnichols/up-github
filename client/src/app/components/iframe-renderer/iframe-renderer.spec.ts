import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideZonelessChangeDetection } from '@angular/core';
import { credentialsInterceptor } from '../../services/credentials-interceptor';
import { NavigationService } from '../../services/navigation-service';
import { IFrameRenderer } from './iframe-renderer';

describe('IFrameRenderer', () => {
  let component: IFrameRenderer;
  let fixture: ComponentFixture<IFrameRenderer>;
  let mockNavigationService: Partial<NavigationService>;

  beforeEach(async () => {
    mockNavigationService = {
      lookUpURL: jasmine.createSpy('lookUpURL').and.returnValue(''),
    };
    await TestBed.configureTestingModule({
      imports: [IFrameRenderer],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([credentialsInterceptor])),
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
