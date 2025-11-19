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
    <div class="content container-fluid flex flex-auto overflow-hidden relative">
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
