import {
  ChangeDetectionStrategy,
  Component,
  computed,
  forwardRef,
  input,
  signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { DropDown } from 'app/components/dropdown/dropdown';
import { SupportArticleListDto, SupportArticleStatus } from '../../models/support-article.model';

type ArticleOption = {
  id: number;
  title: string;
  summary: string;
  status: SupportArticleStatus;
  modifiedAt: number | null;
};

@Component({
  selector: 'app-article-selector',
  imports: [DropDown],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => ArticleSelector),
      multi: true,
    },
  ],
  template: `
    <div class="form-control">
      <label class="label" [for]="inputId()">
        <span class="label-text"
          >{{ label() }}
          @if (required()) {
            <span class="text-error">*</span>
          }
        </span>
      </label>
      <app-dropdown
        [id]="inputId()"
        [items]="articleOptions()"
        [selectedItem]="selectedArticleOption()"
        [trackBy]="trackArticleOption"
        [placeholder]="placeholder()"
        [disabled]="disabled()"
        (selectionChange)="selectArticle($event)">
        <ng-template #selected let-item>
          <div class="truncate">
            {{ item.title }}
          </div>
        </ng-template>
        <ng-template #item let-item>
          <div class="w-full px-3 py-2">
            <div class="truncate text-sm font-medium">{{ item.title }}</div>
            <div class="mt-1 flex flex-wrap items-center gap-1 text-xs">
              <span class="badge badge-outline badge-xs">{{ getStatusDisplay(item.status) }}</span>
              @if (item.modifiedAt) {
                <span class="text-base-content/60">
                  Updated {{ formatDateTime(item.modifiedAt) }}
                </span>
              }
            </div>
            @if (item.summary) {
              <p class="mt-1 text-xs text-base-content/70">
                {{ item.summary }}
              </p>
            }
          </div>
        </ng-template>
      </app-dropdown>
      @if (help()) {
        <div class="label">
          <span class="label-text-alt">{{ help() }}</span>
        </div>
      }
    </div>
  `,
})
export class ArticleSelector implements ControlValueAccessor {
  readonly articles = input.required<SupportArticleListDto[]>();
  readonly label = input<string>('Article');
  readonly placeholder = input<string>('Select an article');
  readonly required = input<boolean>(false);
  readonly help = input<string>('');
  readonly inputId = input<string>('article-selector');

  protected readonly selectedArticleOption = signal<ArticleOption | null>(null);
  protected readonly disabled = signal(false);

  protected readonly articleOptions = computed(() =>
    this.articles()
      .filter((article) => article.status === SupportArticleStatus.Published)
      .map((article) => ({
        id: article.id,
        title: article.title,
        summary: article.summary,
        status: article.status,
        modifiedAt: article.modifiedAt,
      })),
  );

  protected readonly trackArticleOption = (index: number, option: ArticleOption) => {
    void index;
    return option.id;
  };

  private onChange: (value: number | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: number | null): void {
    if (value === null || value === 0) {
      this.selectedArticleOption.set(null);
      return;
    }

    const option = this.articleOptions().find((opt) => opt.id === value);
    this.selectedArticleOption.set(option || null);
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
  }

  protected selectArticle(option: ArticleOption): void {
    this.selectedArticleOption.set(option);
    this.onChange(option.id);
    this.onTouched();
  }

  protected getStatusDisplay(status: SupportArticleStatus): string {
    switch (status) {
      case SupportArticleStatus.Published:
        return 'Published';
      case SupportArticleStatus.Archived:
        return 'Archived';
      default:
        return 'Unknown';
    }
  }

  protected formatDateTime(timestamp: number): string {
    return new Date(timestamp).toLocaleDateString('en-US', {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    });
  }
}
