import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { Iframe } from 'app/components/iframe/iframe';
import { NavigationService } from 'app/services/navigation-service';
import { map } from 'rxjs';

@Component({
  selector: 'app-iframe-renderer',
  imports: [Iframe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="content container-fluid relative flex flex-auto overflow-hidden">
      <app-iframe [src]="iframeUrl()" class="h-full w-full" />
    </div>
  `,
})
export class IFrameRenderer {
  private readonly route = inject(ActivatedRoute);
  private readonly navigationService = inject(NavigationService);

  private readonly firstUrlSegment = toSignal(
    this.route.url.pipe(map((segments) => segments[0]?.path)),
  );

  protected iframeUrl = computed(() => {
    const segment = this.firstUrlSegment();
    return segment ? this.navigationService.lookUpURL(segment) : '';
  });
}
