import { ChangeDetectionStrategy, Component, computed, inject, viewChild } from '@angular/core';
import { TourDriver } from 'app/components/tour-driver/tour-driver';
import { Store } from 'app/modules/pto/services/store';

@Component({
  selector: 'app-calendar-tour-driver',
  imports: [TourDriver],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: ` <app-tour-driver #tourDriver [config]="tourSteps()" /> `,
})
export class CalendarTourDriver {
  private readonly store = inject(Store);

  tourDriver = viewChild.required<TourDriver>('tourDriver');

  tourSteps = computed(() => {
    const generalSteps = this.getTourSteps();
    const supervisorSteps = this.getSupervisorTourSteps();

    if (this.store.isSupervisor() || this.store.isAdmin()) {
      return {
        ...generalSteps,
        steps: [...generalSteps.steps, ...supervisorSteps],
      };
    } else {
      return generalSteps;
    }
  });

  startTour(): void {
    this.tourDriver().startTour();
  }

  getTourSteps(): {
    animate: boolean;
    showProgress: boolean;
    showButtons: string[];
    steps: {
      element?: string;
      popover: { title: string; description: string; side?: 'top' | 'bottom' | 'left' | 'right' };
      modalConfig?: {
        containerSelector: string;
        contentSelector: string;
        visibilitySignalSetter: (visible: boolean) => void;
      };
    }[];
  } {
    return {
      animate: true,
      showProgress: true,
      showButtons: ['next', 'previous', 'close'],
      steps: [
        {
          popover: {
            title: 'PTO Calendar',
            description:
              'Welcome to your PTO Calendar! This is where you can view all of your PTO events.',
            side: 'bottom',
          },
        },
        {
          element: '#header',
          popover: {
            title: 'Menu',
            description: 'Here, you can select from the available page views.',
            side: 'bottom',
          },
        },
        {
          element: '#status-legend',
          popover: {
            title: 'Status Colors',
            description:
              'These colors indicate the event type. Historical events are verified by Vision timesheet data.',
            side: 'right',
          },
        },
        {
          element: '#calendar',
          popover: {
            title: 'Calendar',
            description:
              'This calendar shows all your PTO events. At the top, there are two sets of controls. ' +
              'On the left, you can toggle between weekly and month views. On the right, you can navigate your timeline. ' +
              '</br></br>' +
              'Click on an event to view its details! Attached files can be downloaded from this window for any future events.',
            side: 'top',
          },
        },
      ],
    };
  }

  private getSupervisorTourSteps(): {
    element?: string;
    popover: { title: string; description: string; side?: 'top' | 'bottom' | 'left' | 'right' };
    modalConfig?: {
      containerSelector: string;
      contentSelector: string;
      visibilitySignalSetter: (visible: boolean) => void;
    };
  }[] {
    return [
      {
        element: '#downstream-toggle',
        popover: {
          title: 'Downstream data toggle',
          description:
            'Toggle between viewing data for only direct reports or including all downstream team members.',
          side: 'left',
        },
      },
    ];
  }
}
