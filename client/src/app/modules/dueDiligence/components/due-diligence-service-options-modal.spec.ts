import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DueDiligenceServiceOptionsModal } from 'app/modules/dueDiligence/components/due-diligence-service-options-modal';
import { DueDiligenceServiceViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

describe('DueDiligenceServiceOptionsModal', () => {
  let component: DueDiligenceServiceOptionsModal;
  let fixture: ComponentFixture<DueDiligenceServiceOptionsModal>;

  const mockService: DueDiligenceServiceViewModel = {
    id: 10,
    code: 'FEMA_NFHL',
    name: 'FEMA National Flood Hazard Layer (NFHL)',
    description: 'desc',
    baseUrl: 'https://example.com',
    isActive: true,
    createdUtc: 0,
    createdBy: 'test',
    modifiedUtc: 0,
    modifiedBy: 'test',
    outputs: [],
    options: [
      {
        id: 11,
        serviceId: 10,
        typeCode: 'Boolean',
        code: 'FEMA_FIRM',
        name: 'FEMA FIRMs',
        defaultValue: 'True',
        metadata: '',
        isActive: true,
        createdUtc: 0,
        createdBy: 'test',
        modifiedUtc: 0,
        modifiedBy: 'test',
      },
    ],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DueDiligenceServiceOptionsModal],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceServiceOptionsModal);
    component = fixture.componentInstance;
    component.visible.set(true);
    fixture.componentRef.setInput('service', mockService);
  });

  it('renders uppercase boolean defaults as checked', () => {
    fixture.detectChanges();

    const checkbox = fixture.nativeElement.querySelector(
      'input[type="checkbox"]',
    ) as HTMLInputElement;

    expect(checkbox.checked).toBe(true);
  });

  it('uses the primary toggle styling for boolean options', () => {
    fixture.detectChanges();

    const checkbox = fixture.nativeElement.querySelector(
      'input[type="checkbox"]',
    ) as HTMLInputElement;

    expect(checkbox.className).toContain('toggle-primary');
  });
});
