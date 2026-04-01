import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DueDiligenceOutputOptionsModal } from 'app/modules/dueDiligence/components/due-diligence-output-options-modal';
import { DueDiligenceServiceViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';

describe('DueDiligenceOutputOptionsModal', () => {
  let component: DueDiligenceOutputOptionsModal;
  let fixture: ComponentFixture<DueDiligenceOutputOptionsModal>;

  const mockService: DueDiligenceServiceViewModel = {
    id: 5,
    code: 'USGS_TOPO',
    name: 'USGS Topography',
    description: 'desc',
    baseUrl: 'https://example.com',
    isActive: true,
    createdUtc: 0,
    createdBy: 'test',
    modifiedUtc: 0,
    modifiedBy: 'test',
    options: [],
    outputs: [
      {
        id: 20,
        serviceId: 5,
        code: 'TOPO_MAP',
        name: 'Topographic Map',
        isActive: true,
        createdUtc: 0,
        createdBy: 'test',
        modifiedUtc: 0,
        modifiedBy: 'test',
        options: [
          {
            id: 30,
            serviceOutputId: 20,
            typeCode: 'Boolean',
            code: 'SHOW_LABELS',
            name: 'Show Labels',
            defaultValue: 'True',
            isActive: true,
            createdUtc: 0,
            createdBy: 'test',
            modifiedUtc: 0,
            modifiedBy: 'test',
          },
        ],
      },
    ],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DueDiligenceOutputOptionsModal],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceOutputOptionsModal);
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
