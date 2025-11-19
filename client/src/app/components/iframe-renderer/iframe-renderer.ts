import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';
import { NavigationService } from '../../services/navigation-service';
import { Iframe } from '../iframe/iframe';

@Component({
  selector: 'app-iframe-renderer',
  imports: [Iframe],
  template: `
    <div class="content container-fluid flex flex-auto">
      <div class="relative rounded-lg overflow-hidden border border-gray-200 h-full flex flex-auto">
        <app-iframe [src]="iframeUrl()!" class="flex-auto min-h-screen" />
      </div>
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
