import { computed, Injectable, signal } from '@angular/core';
import { driver, DriveStep } from 'driver.js';

export type TourStep = DriveStep & {
  modalConfig?: {
    containerSelector: string;
    contentSelector: string;
    visibilitySignalSetter: (visible: boolean) => void;
  };
};

export type TourConfig = {
  animate?: boolean;
  showProgress?: boolean;
  showButtons?: string[];
  steps: TourStep[];
  highlighted?: (index: number) => void;
  deselected?: (index: number) => void;
  destroyed?: () => void;
};

export type DriverInstance = {
  setConfig: (config: Record<string, unknown>) => void;
  drive: (stepIndex?: number) => void;
  isActive: (() => boolean) | boolean;
  destroy: () => void;
  getPopover?: () => HTMLElement | undefined;
};

@Injectable()
export class TourService {
  private readonly driverInstance: DriverInstance = driver({
    animate: true,
    showProgress: true,
    showButtons: ['next', 'previous', 'close'],
    steps: [],
  });

  currentStepIndex = signal<number>(0);

  readonly isActive = computed(() =>
    typeof this.driverInstance.isActive === 'function'
      ? (this.driverInstance.isActive as () => boolean)()
      : Boolean(this.driverInstance.isActive),
  );

  configureTour(config: TourConfig): void {
    const configuredSteps = config.steps;
    this.driverInstance.setConfig({
      steps: config.steps,
      animate: config.animate ?? true,
      showProgress: config.showProgress ?? true,
      showButtons: config.showButtons ?? ['next', 'previous', 'close'],
      onHighlighted: (element?: Element | null, step?: unknown) => {
        let index: number | undefined = -1;
        if (step) {
          const incoming = step as Partial<DriveStep> & Record<string, unknown>;
          index = configuredSteps.findIndex((x) => {
            if (x.element && incoming.element && x.element === incoming.element) {
              return true;
            }

            if (x.popover?.title && incoming.popover?.title) {
              return x.popover.title === incoming.popover.title;
            }

            return false;
          });
        }

        this.currentStepIndex.set(index);
        config.highlighted?.(index);
      },
      onDeselected: () => {
        config.deselected?.(this.currentStepIndex());
      },
      onDestroyed: () => {
        this.currentStepIndex.set(0);
        config.destroyed?.();
      },
    });
  }

  startTour(): void {
    this.driverInstance.drive();
  }

  stopTour(): void {
    this.driverInstance.destroy();
  }

  getCurrentStep(): number {
    return this.currentStepIndex();
  }

  getDriver(): DriverInstance {
    return this.driverInstance;
  }
}
