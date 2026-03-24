import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { EmailSubscriptionDialog } from 'app/modules/newProjects/components/email-subscription-dialog';
import { EmailSubscriptionService } from 'app/modules/newProjects/services/email-subscription';
import { EmailSubscriptionViewModel } from 'app/modules/newProjects/viewmodels/email-subscription';

describe('EmailSubscriptionDialog', () => {
  let component: EmailSubscriptionDialog;
  let fixture: ComponentFixture<EmailSubscriptionDialog>;

  const emailSubscriptionServiceMock = {
    create: vi.fn(() => of({})),
    update: vi.fn(() => of({})),
    toggle: vi.fn(() => of({})),
    delete: vi.fn(() => of(undefined)),
  };

  const existingSubscription: EmailSubscriptionViewModel = {
    id: 42,
    moduleCode: 'NewProjects',
    subject: 'Weekly New Projects',
    filterConfig: {
      chargeType: 'P',
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'Alpha' },
      },
      profitCenters: ['PC-From-Subscription'],
      orgLevels: {},
    },
    subscriberDisplayName: 'Test User',
    isActive: true,
    rollingWindowDays: 7,
    timeZoneId: 'Etc/UTC',
    schedule: {
      type: 'weekly',
      daysOfWeek: [1],
      hour: 9,
      minute: 30,
    },
    createdUtc: Date.now(),
    modifiedUtc: Date.now(),
    consecutiveFailures: 0,
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    await TestBed.configureTestingModule({
      imports: [EmailSubscriptionDialog],
      providers: [
        provideZonelessChangeDetection(),
        { provide: EmailSubscriptionService, useValue: emailSubscriptionServiceMock },
      ],
    }).compileComponents();
  });

  function createDialog(
    existing: EmailSubscriptionViewModel | null,
    chargeType = 'R',
    currentFilterConfig: {
      agGridFilterModel: Record<string, unknown>;
      agGridFieldLabels?: Record<string, string>;
      profitCenters: string[];
      orgLevels: Record<number, unknown[]>;
      orgLevelLabels: Record<number, string>;
    } = {
      agGridFilterModel: {},
      agGridFieldLabels: {},
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    },
  ): void {
    fixture = TestBed.createComponent(EmailSubscriptionDialog);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('visible', true);
    fixture.componentRef.setInput('currentFilterConfig', currentFilterConfig);
    fixture.componentRef.setInput('chargeType', chargeType);
    fixture.componentRef.setInput('existingSubscription', existing);
    fixture.detectChanges();
  }

  it('should create', () => {
    createDialog(null);
    expect(component).toBeTruthy();
  });

  it('should not toggle when no subscription exists', () => {
    createDialog(null);

    (component as unknown as { toggleActive: () => void }).toggleActive();

    expect(emailSubscriptionServiceMock.toggle).not.toHaveBeenCalled();
  });

  it('should deactivate via toggle and emit saved', () => {
    createDialog(existingSubscription);
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);

    const savedSpy = vi.fn();
    component.saved.subscribe(savedSpy);

    (component as unknown as { toggleActive: () => void }).toggleActive();
    fixture.detectChanges();

    expect(emailSubscriptionServiceMock.toggle).toHaveBeenCalledWith(42);
    expect(savedSpy).toHaveBeenCalledTimes(1);
    expect(component.visible()).toBe(false);
  });

  it('should delete subscription and emit saved', () => {
    createDialog(existingSubscription);
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);

    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const savedSpy = vi.fn();
    component.saved.subscribe(savedSpy);

    (component as unknown as { deleteSubscription: () => void }).deleteSubscription();
    fixture.detectChanges();

    expect(emailSubscriptionServiceMock.delete).toHaveBeenCalledWith(42);
    expect(savedSpy).toHaveBeenCalledTimes(1);
    expect(component.visible()).toBe(false);
    confirmSpy.mockRestore();
  });

  it('should not delete when confirm is canceled', () => {
    createDialog(existingSubscription);

    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);

    (component as unknown as { deleteSubscription: () => void }).deleteSubscription();

    expect(emailSubscriptionServiceMock.delete).not.toHaveBeenCalled();
    confirmSpy.mockRestore();
  });

  it('should use New Signed Projects subject for project subscription create', () => {
    createDialog(null, 'R');
    vi.spyOn(component, 'chargeType').mockReturnValue('R');
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {},
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });

    (component as unknown as { save: () => void }).save();

    expect(emailSubscriptionServiceMock.create).toHaveBeenCalledWith(
      expect.objectContaining({ subject: 'New Signed Projects' }),
    );
  });

  it('should use New Proposals subject for proposal subscription update', () => {
    createDialog(existingSubscription, 'P');
    vi.spyOn(component, 'chargeType').mockReturnValue('P');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {},
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });
    (
      component as unknown as { toggleChangeSelection: (id: string, selected: boolean) => void }
    ).toggleChangeSelection('profitCenters', true);

    (component as unknown as { save: () => void }).save();

    expect(emailSubscriptionServiceMock.update).toHaveBeenCalledWith(
      42,
      expect.objectContaining({ subject: 'New Proposals' }),
    );
  });

  it('should use saved subscription filters in edit mode summary', () => {
    createDialog(existingSubscription, 'R');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'FromCurrentPage' },
      },
      profitCenters: ['PC-From-Page'],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const summary = (
      component as unknown as { savedFilterSummary: () => { label: string; value: string }[] }
    ).savedFilterSummary();
    const profitCenters = summary.find((item) => item.label === 'Profit Centers');

    expect(profitCenters?.value).toBe('PC-From-Subscription');
  });

  it('should not include content type in filter summaries', () => {
    createDialog(existingSubscription, 'R');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {},
      profitCenters: ['PC-From-Page'],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const savedSummary = (
      component as unknown as { savedFilterSummary: () => { label: string; value: string }[] }
    ).savedFilterSummary();
    const currentSummary = (
      component as unknown as { currentFilterSummary: () => { label: string; value: string }[] }
    ).currentFilterSummary();

    expect(savedSummary.some((item) => item.label === 'Content type')).toBe(false);
    expect(currentSummary.some((item) => item.label === 'Content type')).toBe(false);
  });

  it('should use saved filterConfigJson filters in edit mode summary', () => {
    createDialog(
      {
        ...existingSubscription,
        filterConfig: undefined,
        filterConfigJson:
          '{"chargeType":"P","agGridFilterModel":{"projectName":{"filterType":"text","type":"contains","filter":"FromJson"}},"profitCenters":["PC-From-Json"],"orgLevels":{}}',
      },
      'R',
    );
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'FromCurrentPage' },
      },
      profitCenters: ['PC-From-Page'],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const summary = (
      component as unknown as { savedFilterSummary: () => { label: string; value: string }[] }
    ).savedFilterSummary();
    const profitCenters = summary.find((item) => item.label === 'Profit Centers');

    expect(profitCenters?.value).toBe('PC-From-Json');
  });

  it('should use ag-grid field labels in filter summary', () => {
    createDialog(null, 'R', {
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'Alpha' },
      },
      agGridFieldLabels: {
        projectName: 'Project Title',
      },
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const summary = (
      component as unknown as { savedFilterSummary: () => { label: string; value: string }[] }
    ).savedFilterSummary();

    expect(summary.some((item) => item.label === 'Project Title')).toBe(true);
  });

  it('should reset the form defaults after closing an existing subscription', () => {
    createDialog(existingSubscription, 'P');

    fixture.componentRef.setInput('visible', false);
    fixture.detectChanges();
    fixture.componentRef.setInput('existingSubscription', null);
    fixture.componentRef.setInput('chargeType', 'R');
    fixture.componentRef.setInput('visible', true);
    fixture.detectChanges();

    const form = (
      component as unknown as {
        form: {
          getRawValue: () => {
            scheduleType: string;
            deliveryTime: { hour: number; minute: number };
            isActive: boolean;
          };
        };
      }
    ).form;
    const formValue = form.getRawValue();

    expect(formValue.scheduleType).toBe('daily');
    expect(formValue.deliveryTime.hour).toBe(8);
    expect(formValue.deliveryTime.minute).toBe(0);
    expect(formValue.isActive).toBe(true);
  });

  it('should ignore empty and delimiter-only set filter entries in filter summary', () => {
    createDialog(null, 'R', {
      agGridFilterModel: {
        client: {
          filterType: 'set',
          values: ['', '  ', ',', ';', 'Client A', ' Client B '],
        },
      },
      agGridFieldLabels: {
        client: 'Client',
      },
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const summary = (
      component as unknown as { savedFilterSummary: () => { label: string; value: string }[] }
    ).savedFilterSummary();
    const clientFilter = summary.find((item) => item.label === 'Client');

    expect(clientFilter?.value).toBe('Client A; Client B');
  });

  it('should render set filter values with semicolons so contact names remain readable', () => {
    createDialog(null, 'R', {
      agGridFilterModel: {
        contact: {
          filterType: 'set',
          values: ['Doe, Jane', ', Smith, John'],
        },
      },
      agGridFieldLabels: {
        contact: 'Contact',
      },
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const summary = (
      component as unknown as { savedFilterSummary: () => { label: string; value: string }[] }
    ).savedFilterSummary();
    const contactFilter = summary.find((item) => item.label === 'Contact');

    expect(contactFilter?.value).toBe('Doe, Jane; Smith, John');
  });

  it('should trim leading delimiters and split packed contact names in text filters', () => {
    createDialog(null, 'R', {
      agGridFilterModel: {
        contact: {
          filterType: 'text',
          type: 'contains',
          filter: ', Doe, Jane, Smith, John',
        },
      },
      agGridFieldLabels: {
        contact: 'Contact',
      },
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const summary = (
      component as unknown as { savedFilterSummary: () => { label: string; value: string }[] }
    ).savedFilterSummary();
    const contactFilter = summary.find((item) => item.label === 'Contact');

    expect(contactFilter?.value).toBe('contains "Doe, Jane; Smith, John"');
  });

  it('should apply all filter differences by default on update in edit mode', () => {
    createDialog(existingSubscription, 'R');
    vi.spyOn(component, 'chargeType').mockReturnValue('R');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'FromCurrentPage' },
      },
      profitCenters: ['PC-From-Page'],
      orgLevels: {},
      orgLevelLabels: {},
    });
    const form = (component as unknown as { form: { patchValue: (value: unknown) => void } }).form;
    form.patchValue({ isActive: false });
    fixture.detectChanges();

    (component as unknown as { save: () => void }).save();

    expect(emailSubscriptionServiceMock.update).toHaveBeenCalledWith(
      42,
      expect.objectContaining({
        subject: 'New Proposals',
        filterConfig: expect.objectContaining({
          profitCenters: ['PC-From-Page'],
          chargeType: 'P',
        }),
      }),
    );
  });

  it('should expose differences between saved and current filters in edit mode', () => {
    createDialog(existingSubscription, 'R');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'FromCurrentPage' },
      },
      profitCenters: ['PC-From-Page'],
      orgLevels: {},
      orgLevelLabels: {},
    });

    const changes = (
      component as unknown as { availableFilterChanges: () => { id: string }[] }
    ).availableFilterChanges();

    expect(changes.some((x) => x.id === 'profitCenters')).toBe(true);
    expect(changes.some((x) => x.id === 'grid:projectName')).toBe(true);
  });

  it('should classify filter comparisons as added, removed, changed, and unchanged', () => {
    createDialog(existingSubscription, 'R');
    fixture.componentRef.setInput('currentFilterConfig', {
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'FromCurrentPage' },
        office: { filterType: 'text', type: 'equals', filter: 'Southfield' },
      },
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });
    fixture.detectChanges();

    const comparisons = (
      component as unknown as {
        filterComparisons: () => { id: string; status: string }[];
      }
    ).filterComparisons();

    expect(comparisons.find((x) => x.id === 'profitCenters')?.status).toBe('removed');
    expect(comparisons.find((x) => x.id === 'grid:projectName')?.status).toBe('changed');
    expect(comparisons.find((x) => x.id === 'grid:office')?.status).toBe('added');
  });

  it('should include matching filters as unchanged comparisons', () => {
    createDialog(existingSubscription, 'R');
    fixture.componentRef.setInput('currentFilterConfig', {
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'Alpha' },
      },
      profitCenters: ['PC-From-Subscription'],
      orgLevels: {},
      orgLevelLabels: {},
    });
    fixture.detectChanges();

    const unchangedComparisons = (
      component as unknown as {
        unchangedFilterComparisons: () => { id: string }[];
      }
    ).unchangedFilterComparisons();

    expect(unchangedComparisons.some((x) => x.id === 'profitCenters')).toBe(true);
    expect(unchangedComparisons.some((x) => x.id === 'grid:projectName')).toBe(true);
  });

  it('should apply selected filter differences on update in edit mode', () => {
    createDialog(existingSubscription, 'R');
    vi.spyOn(component, 'chargeType').mockReturnValue('R');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'FromCurrentPage' },
      },
      profitCenters: ['PC-From-Page'],
      orgLevels: {},
      orgLevelLabels: {},
    });

    (
      component as unknown as { toggleChangeSelection: (id: string, selected: boolean) => void }
    ).toggleChangeSelection('profitCenters', true);
    (component as unknown as { save: () => void }).save();

    expect(emailSubscriptionServiceMock.update).toHaveBeenCalledWith(
      42,
      expect.objectContaining({
        filterConfig: expect.objectContaining({
          profitCenters: ['PC-From-Page'],
          chargeType: 'P',
        }),
      }),
    );
  });

  it('should disable save in edit mode when there are no changes', () => {
    createDialog(existingSubscription, 'R', {
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'Alpha' },
      },
      profitCenters: ['PC-From-Subscription'],
      orgLevels: {},
      orgLevelLabels: {},
    });
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    const form = (component as unknown as { form: { patchValue: (value: unknown) => void } }).form;
    form.patchValue({
      scheduleType: existingSubscription.schedule.type,
      deliveryTime: {
        hour: existingSubscription.schedule.hour,
        minute: existingSubscription.schedule.minute,
      },
      isActive: existingSubscription.isActive,
    });
    fixture.detectChanges();

    const canSave = (component as unknown as { canSave: () => boolean }).canSave();

    expect(canSave).toBe(false);
  });

  it('should select all available filter differences by default in edit mode', () => {
    createDialog(existingSubscription, 'R');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'FromCurrentPage' },
      },
      profitCenters: ['PC-From-Page'],
      orgLevels: {},
      orgLevelLabels: {},
    });
    fixture.detectChanges();

    const selectedChangeIds = (
      component as unknown as { selectedChangeIds: () => Set<string> }
    ).selectedChangeIds();

    expect(selectedChangeIds.has('profitCenters')).toBe(true);
    expect(selectedChangeIds.has('grid:projectName')).toBe(true);
  });

  it('should enable save in edit mode when a form value changes', () => {
    createDialog(existingSubscription, 'R');
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);

    const form = (component as unknown as { form: { patchValue: (value: unknown) => void } }).form;
    form.patchValue({ isActive: false });
    fixture.detectChanges();

    const canSave = (component as unknown as { canSave: () => boolean }).canSave();

    expect(canSave).toBe(true);
  });

  it('should keep active toggle change and allow save when there are no filter differences', () => {
    createDialog(existingSubscription, 'R', {
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'Alpha' },
      },
      profitCenters: ['PC-From-Subscription'],
      orgLevels: {},
      orgLevelLabels: {},
    });
    vi.spyOn(component, 'existingSubscription').mockReturnValue(existingSubscription);

    const form = (
      component as unknown as {
        form: {
          patchValue: (value: unknown) => void;
          getRawValue: () => { isActive: boolean };
        };
      }
    ).form;
    form.patchValue({ isActive: false });
    fixture.detectChanges();
    fixture.componentRef.setInput('currentFilterConfig', {
      agGridFilterModel: {
        projectName: { filterType: 'text', type: 'contains', filter: 'Alpha' },
      },
      profitCenters: ['PC-From-Subscription'],
      orgLevels: {},
      orgLevelLabels: {},
    });
    fixture.detectChanges();

    const canSave = (component as unknown as { canSave: () => boolean }).canSave();
    const isActive = form.getRawValue().isActive;

    expect(isActive).toBe(false);
    expect(canSave).toBe(true);
  });

  it('should normalize lowercase proposal charge type for subject mapping', () => {
    createDialog(null, 'p');
    vi.spyOn(component, 'chargeType').mockReturnValue(' p ');
    vi.spyOn(component, 'currentFilterConfig').mockReturnValue({
      agGridFilterModel: {},
      profitCenters: [],
      orgLevels: {},
      orgLevelLabels: {},
    });

    (component as unknown as { save: () => void }).save();

    expect(emailSubscriptionServiceMock.create).toHaveBeenCalledWith(
      expect.objectContaining({ subject: 'New Proposals' }),
    );
  });
});
