import {
  ChangeDetectionStrategy,
  Component,
  OnDestroy,
  computed,
  effect,
  inject,
  input,
  output,
} from '@angular/core';
import { TourConfig, TourService } from 'app/services/tour-service/tour-service';

@Component({
  selector: 'app-tour-driver',
  template: '',
  providers: [TourService],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TourDriver implements OnDestroy {
  readonly tourService = inject(TourService);

  config = input.required<TourConfig>();
  autoPlay = input<boolean>(false);

  readonly currentStepIndex = computed(() => this.tourService.currentStepIndex());

  highlighted = output<number>();
  deselected = output<number>();
  destroyed = output<void>();

  constructor() {
    effect(() => {
      const config = this.config();
      this.tourService.configureTour({
        ...config,
        highlighted: (index: number) => this.highlighted.emit(index),
        deselected: (index: number) => this.deselected.emit(index),
        destroyed: () => this.destroyed.emit(),
      });
      if (this.autoPlay()) {
        this.startTour();
      }
    });
  }
  ngOnDestroy(): void {
    this.tourService.stopTour();
  }

  startTour(): void {
    this.tourService.startTour();
  }

  stopTour(): void {
    this.tourService.stopTour();
  }

  isActive(): boolean {
    return this.tourService.isActive();
  }

  getPopover(): HTMLElement | undefined {
    const driver = this.tourService.getDriver();
    if (driver && typeof driver.getPopover === 'function') {
      return driver.getPopover();
    }
    return undefined;
  }
}
