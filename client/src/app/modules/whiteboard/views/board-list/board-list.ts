import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { WhiteboardApiService } from '../../services/whiteboard-api.service';
import { WhiteboardBoard } from '../../viewmodels/whiteboard-board';

@Component({
  selector: 'app-board-list',
  imports: [Button, Icon],
  template: `
    <section class="min-h-[calc(100vh-4rem)] bg-base-200/40 p-4 md:p-6">
      <header class="mb-5 rounded-2xl border border-base-300 bg-base-100 p-5 shadow-sm md:p-6">
        <div>
          <div>
            <p class="mb-1 text-xs font-semibold tracking-[0.16em] text-primary uppercase">
              Collaborative Canvas
            </p>
            <h1 class="text-3xl font-bold tracking-tight md:text-4xl">Whiteboard Workspace</h1>
            <p class="mt-2 max-w-2xl text-sm text-base-content/70 md:text-base">
              Build diagrams, sketch ideas, and work with your team in a shared visual space.
            </p>
            <div class="mt-4 flex flex-wrap gap-2">
              <div class="rounded-xl border border-base-300 bg-base-200 px-3 py-2">
                <p class="text-[11px] font-semibold tracking-wide text-base-content/60 uppercase">
                  My Boards
                </p>
                <p class="text-xl font-bold">{{ myBoards().length }}</p>
              </div>
              <div class="rounded-xl border border-base-300 bg-base-200 px-3 py-2">
                <p class="text-[11px] font-semibold tracking-wide text-base-content/60 uppercase">
                  Shared Boards
                </p>
                <p class="text-xl font-bold">{{ sharedBoards().length }}</p>
              </div>
              <div class="rounded-xl border border-base-300 bg-base-200 px-3 py-2">
                <p class="text-[11px] font-semibold tracking-wide text-base-content/60 uppercase">
                  Total
                </p>
                <p class="text-xl font-bold">{{ boards().length }}</p>
              </div>
            </div>
          </div>
        </div>
      </header>

      @if (loading()) {
        <div class="grid justify-items-center gap-2 pt-16 text-base-content/70">
          <span class="loading loading-lg loading-spinner"></span>
          <p>Loading boards...</p>
        </div>
      } @else {
        <div class="grid gap-4 xl:grid-cols-2">
          <section class="rounded-2xl border border-base-300 bg-base-100 p-4 shadow-sm md:p-5">
            <header class="mb-3 flex items-start justify-between gap-3">
              <div>
                <p
                  class="text-[11px] font-semibold tracking-[0.14em] text-base-content/60 uppercase">
                  Owned by you
                </p>
                <h2 class="text-lg font-semibold">My Boards</h2>
              </div>
              <span class="badge badge-outline">{{ myBoards().length }}</span>
            </header>

            @if (myBoards().length > 0) {
              <div class="grid gap-3 sm:grid-cols-2">
                @for (board of myBoards(); track board.id) {
                  <article
                    class="cursor-pointer rounded-xl border border-base-300 bg-base-200/40 p-3 transition hover:border-primary/40"
                    tabindex="0"
                    (click)="openBoard(board.id)"
                    (keydown.enter)="openBoard(board.id)">
                    <div class="mb-2 flex items-start justify-between gap-2">
                      <h3 class="line-clamp-2 text-sm font-semibold md:text-base">
                        {{ board.name }}
                      </h3>
                      <button
                        class="btn btn-square btn-ghost btn-xs"
                        (click)="$event.stopPropagation(); showDeleteConfirmation(board)">
                        <app-icon [iconCode]="'delete'" class="text-error"></app-icon>
                      </button>
                    </div>
                    <p class="text-xs text-base-content/65">
                      Updated {{ formatDate(board.modifiedUtc) }}
                    </p>
                    <div class="mt-3 flex items-center justify-between text-xs">
                      <span class="badge badge-outline badge-info">Owner</span>
                      <app-icon [iconCode]="'arrow_forward'"></app-icon>
                    </div>
                  </article>
                }
              </div>
            } @else {
              <div
                class="grid min-h-32 place-items-center rounded-xl border border-dashed border-base-300 bg-base-200/40 text-sm text-base-content/65">
                <p>You do not own any boards yet.</p>
              </div>
            }
          </section>

          <section class="rounded-2xl border border-base-300 bg-base-100 p-4 shadow-sm md:p-5">
            <header class="mb-3 flex items-start justify-between gap-3">
              <div>
                <p
                  class="text-[11px] font-semibold tracking-[0.14em] text-base-content/60 uppercase">
                  Available to collaborate
                </p>
                <h2 class="text-lg font-semibold">Shared Boards</h2>
              </div>
              <span class="badge badge-outline">{{ sharedBoards().length }}</span>
            </header>

            @if (sharedBoards().length > 0) {
              <div class="grid gap-3 sm:grid-cols-2">
                @for (board of sharedBoards(); track board.id) {
                  <article
                    class="cursor-pointer rounded-xl border border-base-300 bg-base-200/40 p-3 transition hover:border-success/40"
                    tabindex="0"
                    (click)="openBoard(board.id)"
                    (keydown.enter)="openBoard(board.id)">
                    <div class="mb-2 flex items-start justify-between gap-2">
                      <h3 class="line-clamp-2 text-sm font-semibold md:text-base">
                        {{ board.name }}
                      </h3>
                      <div
                        class="flex h-7 w-7 items-center justify-center rounded-full bg-success/20 text-xs font-bold">
                        {{ getOwnerInitial(board) }}
                      </div>
                    </div>
                    <p class="text-xs text-base-content/65">
                      Owner {{ board.owner?.displayName || board.createdBy }}
                    </p>
                    <div class="mt-3 flex items-center justify-between gap-2 text-xs">
                      <span class="badge badge-outline badge-success">Shared</span>
                      <span class="truncate text-base-content/60">{{
                        formatDate(board.modifiedUtc)
                      }}</span>
                    </div>
                  </article>
                }
              </div>
            } @else {
              <div
                class="grid min-h-32 place-items-center rounded-xl border border-dashed border-base-300 bg-base-200/40 text-sm text-base-content/65">
                <p>No shared boards yet.</p>
              </div>
            }
          </section>
        </div>

        @if (boards().length === 0) {
          <section
            class="mt-5 grid justify-items-center gap-2 rounded-2xl border border-base-300 bg-base-100 p-8 text-center shadow-sm">
            <app-icon [iconCode]="'draw'" class="text-4xl text-primary"></app-icon>
            <h3 class="text-xl font-semibold">Create your first board</h3>
            <p class="max-w-md text-sm text-base-content/70">
              Start a workspace and invite teammates to collaborate in real time.
            </p>
            <button class="btn mt-1 btn-primary" (click)="createBoard()">
              <app-icon [iconCode]="'add'"></app-icon>
              New Board
            </button>
          </section>
        }
      }

      @if (boardToDelete(); as board) {
        <div class="modal-open modal">
          <div class="modal-box">
            <h3 class="text-lg font-bold">Delete Board</h3>
            <p class="py-3">Delete "{{ board.name }}"? This action cannot be undone.</p>
            <div class="modal-action">
              <button class="btn btn-ghost" (click)="cancelDelete()">Cancel</button>
              <button class="btn btn-error" (click)="confirmDelete()">Delete</button>
            </div>
          </div>
          <div
            class="modal-backdrop bg-black/20"
            role="button"
            tabindex="0"
            aria-label="Close confirmation"
            (click)="cancelDelete()"
            (keydown.escape)="cancelDelete()"></div>
        </div>
      }

      <app-button
        text="Create Board"
        icon="add"
        color="Primary"
        [fab]="true"
        (click)="createBoard()" />
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardList implements OnInit {
  private readonly apiService = inject(WhiteboardApiService);
  private readonly router = inject(Router);
  private readonly telemetryContextService = inject(TelemetryContextService);

  protected readonly boards = signal<WhiteboardBoard[]>([]);
  protected readonly loading = signal<boolean>(true);
  protected readonly boardToDelete = signal<WhiteboardBoard | null>(null);

  protected readonly myBoards = computed(() => {
    return this.boards().filter((board) => board.isOwner === true);
  });
  protected readonly sharedBoards = computed(() => {
    return this.boards().filter((board) => board.isOwner !== true);
  });

  ngOnInit(): void {
    this.loadBoards();
  }

  loadBoards(): void {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.LoadList', 'whiteboard');
    this.telemetryContextService.recordAction('submit', 'Loaded Whiteboard Board List');
    this.loading.set(true);
    this.apiService.getBoards().subscribe({
      next: (boards) => {
        this.boards.set(boards);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  createBoard(): void {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.Create', 'whiteboard');
    this.telemetryContextService.recordAction('save', 'Created Whiteboard Board');
    const name = `New Board ${new Date().toLocaleDateString()}`;
    this.apiService
      .createBoard({ name, elementsJson: '[]', viewportJson: '{}' })
      .subscribe((board) => {
        this.router.navigate(['/whiteboard', board.id]);
      });
  }

  openBoard(id: number): void {
    this.telemetryContextService.recordAction('click', 'Opened Whiteboard Board');
    this.router.navigate(['/whiteboard', id]);
  }

  showDeleteConfirmation(board: WhiteboardBoard): void {
    this.boardToDelete.set(board);
  }

  confirmDelete(): void {
    const board = this.boardToDelete();
    if (board) {
      this.telemetryContextService.setOperationContext('Whiteboard.Board.Delete', 'whiteboard');
      this.telemetryContextService.recordAction('submit', 'Deleted Whiteboard Board');
      this.apiService.deleteBoard(board.id).subscribe(() => {
        this.loadBoards();
        this.boardToDelete.set(null);
      });
    }
  }

  cancelDelete(): void {
    this.boardToDelete.set(null);
  }

  getOwnerInitial(board: WhiteboardBoard): string {
    const source = board.owner?.displayName || board.createdBy;
    if (!source) return '?';
    const parts = source.trim().split(/\s+/);
    if (parts.length >= 2) {
      return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
    }
    return source.substring(0, 2).toUpperCase();
  }

  formatDate(utc: number): string {
    return new Date(utc).toLocaleString();
  }
}
