import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DueDiligenceProjectInfoCard } from 'app/modules/dueDiligence/components/due-diligence-project-info-card';

describe('DueDiligenceProjectInfoCard', () => {
  let component: DueDiligenceProjectInfoCard;
  let fixture: ComponentFixture<DueDiligenceProjectInfoCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DueDiligenceProjectInfoCard],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceProjectInfoCard);
    component = fixture.componentInstance;
  });

  it('renders the clearer map scale label', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(`Map Scale (1" = X', 0 = auto)`);
  });

  it('normalizes a positive map scale when committed', () => {
    component['form'].controls.mapScale.setValue('250');
    component['commitMapScale']();

    expect(component['form'].controls.mapScale.value).toBe('250');
  });

  it('normalizes invalid map scale values back to auto', () => {
    component['form'].controls.mapScale.setValue('-10');
    component['commitMapScale']();

    expect(component['form'].controls.mapScale.value).toBe('0');
    expect(component.value().mapScale).toBe('0');
  });
});
