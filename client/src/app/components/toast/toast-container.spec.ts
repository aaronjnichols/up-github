import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ToastContainer } from './toast-container';
import { ToastService } from './toast.service';

describe('ToastContainer', () => {
  let component: ToastContainer;
  let fixture: ComponentFixture<ToastContainer>;
  let toastService: ToastService;

  beforeEach(async () => {
    vi.useFakeTimers();
    await TestBed.configureTestingModule({
      imports: [ToastContainer],
    }).compileComponents();

    fixture = TestBed.createComponent(ToastContainer);
    component = fixture.componentInstance;
    toastService = TestBed.inject(ToastService);
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.useRealTimers();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render toasts from service', () => {
    toastService.success('Test Toast');
    fixture.detectChanges();
    const toasts = fixture.nativeElement.querySelectorAll('app-toast');
    expect(toasts.length).toBe(1);
  });

  it('should limit visible toasts to 3', () => {
    toastService.success('Toast 1');
    toastService.success('Toast 2');
    toastService.success('Toast 3');
    toastService.success('Toast 4');
    fixture.detectChanges();
    const toasts = fixture.nativeElement.querySelectorAll('app-toast');
    expect(toasts.length).toBe(3);
  });

  it('should auto-dismiss toast after duration', () => {
    toastService.success('Test Toast', undefined, { duration: 1000 });
    fixture.detectChanges();
    expect(toastService.toasts().length).toBe(1);

    vi.advanceTimersByTime(1100);
    fixture.detectChanges();
    expect(toastService.toasts().length).toBe(0);
  });

  it('should dismiss toast when close button clicked', () => {
    toastService.success('Test Toast');
    fixture.detectChanges();
    const closeButton = fixture.nativeElement.querySelector('button');
    closeButton.click();
    fixture.detectChanges();
    expect(toastService.toasts().length).toBe(0);
  });
});
