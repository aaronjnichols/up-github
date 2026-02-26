import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  OnInit,
  signal,
} from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { JSONContent } from '@tiptap/core';

import { Avatar } from 'app/components/avatar/avatar';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { UserViewModel } from 'app/services/current-user/viewmodels/user-viewmodel';
import { CommentService } from '../../services/comment-service';
import {
  CommentCreatedEvent,
  CommentDeletedEvent,
  CommentUpdatedEvent,
  TaskTrackerSignalRService,
} from '../../services/task-tracker-signalr.service';
import { TaskComment } from '../../viewmodels/task';

@Component({
  selector: 'app-task-comment-feed',
  imports: [Avatar, Button, CommonModule, FormsModule, Icon, ReactiveFormsModule, RichTextEditor],
  template: `
    <div class="mb-4 text-left">
      <button
        type="button"
        class="flex w-full items-center justify-between rounded-lg bg-base-200/30 px-4 py-2.5 text-left transition-colors hover:bg-base-200/50"
        (click)="commentsExpanded.set(!commentsExpanded())">
        <div class="flex items-center gap-2">
          <app-icon iconCode="chat_bubble_outline" class="text-base text-base-content/50" />
          <span class="text-sm font-semibold text-base-content/70">Comments</span>
          <span class="badge border-none badge-ghost bg-base-300/50 badge-sm text-[10px] font-bold">
            {{ comments().length }}
          </span>
        </div>
        <div class="flex items-center gap-2">
          @if (isLoading()) {
            <span class="loading loading-xs loading-spinner text-base-content/30"></span>
          }
          <app-icon
            [iconCode]="commentsExpanded() ? 'expand_less' : 'expand_more'"
            class="text-base-content/50" />
        </div>
      </button>

      @if (commentsExpanded()) {
        <div class="animate-in fade-in slide-in-from-top-2 mt-4 duration-200">
          <!-- Add Comment -->
          <div
            class="mb-6 overflow-hidden rounded-xl border border-base-content/10 bg-base-100 shadow-sm">
            <app-rich-text-editor
              [(ngModel)]="newCommentContent"
              [minHeight]="100"
              placeholder="Write a comment..."
              class="border-none" />
            <div class="flex justify-end bg-base-200/30 px-4 py-2">
              <app-button
                text="Comment"
                size="Small"
                [disabled]="!newCommentContent() || isAdding()"
                [loading]="isAdding()"
                (click)="addComment()" />
            </div>
          </div>

          <!-- Comment List -->
          <div class="max-h-[32rem] overflow-y-auto pr-2">
            <div class="space-y-4">
              @for (comment of sortedComments(); track comment.id) {
                <div class="group relative flex gap-3">
                  <div class="mt-1 shrink-0">
                    <app-avatar
                      [photoUrl]="comment.author.photoUrl"
                      [displayName]="comment.author.displayName"
                      [size]="32"
                      class="bg-primary/10 text-primary shadow-sm" />
                  </div>
                  <div class="flex-1 space-y-1">
                    <div class="flex items-center justify-between gap-2">
                      <div class="flex items-center gap-2">
                        <span class="text-xs font-bold">{{ comment.author.displayName }}</span>
                        <span class="text-[10px] text-base-content/40">
                          {{ comment.createdAtUtc | date: 'MMM d, h:mm a' }}
                        </span>
                        @if (comment.modifiedAtUtc && !comment.isDeleted) {
                          <span class="text-[10px] text-base-content/30 italic">(edited)</span>
                        }
                      </div>

                      @if (isMyComment(comment) && !comment.isDeleted) {
                        <div
                          class="flex items-center gap-1 opacity-0 transition-opacity group-hover:opacity-100">
                          <button
                            type="button"
                            class="btn h-6 w-6 p-0 text-base-content/40 btn-ghost btn-xs hover:text-primary"
                            (click)="startEditing(comment)">
                            <app-icon iconCode="edit" class="text-xs" />
                          </button>
                          <button
                            type="button"
                            class="btn h-6 w-6 p-0 text-base-content/40 btn-ghost btn-xs hover:text-error"
                            (click)="deleteComment(comment)">
                            <app-icon iconCode="delete" class="text-xs" />
                          </button>
                        </div>
                      }
                    </div>

                    <div class="relative">
                      @if (editingCommentId() === comment.id) {
                        <div
                          class="mt-2 overflow-hidden rounded-lg border border-primary/20 bg-base-100 shadow-md">
                          <app-rich-text-editor
                            [(ngModel)]="editCommentContent"
                            [minHeight]="80"
                            class="border-none" />
                          <div class="flex justify-end gap-2 bg-base-200/30 px-3 py-2">
                            <app-button
                              text="Cancel"
                              size="Small"
                              color="Ghost"
                              (click)="cancelEditing()" />
                            <app-button
                              text="Save"
                              size="Small"
                              [disabled]="!editCommentContent() || isSaving()"
                              [loading]="isSaving()"
                              (click)="saveEdit(comment)" />
                          </div>
                        </div>
                      } @else if (comment.isDeleted) {
                        <p class="py-1 text-[11px] text-base-content/30 italic">
                          This comment was deleted by
                          {{ comment.deletedByDisplayName || 'the author' }}.
                        </p>
                      } @else {
                        <app-rich-text-editor
                          [value]="$any(parseContent(comment.content))"
                          [readOnly]="true"
                          [showFooter]="false"
                          [minHeight]="0"
                          class="no-padding disable-contrast-highlight" />
                      }
                    </div>
                  </div>
                </div>
              } @empty {
                @if (!isLoading()) {
                  <div class="flex flex-col items-center justify-center py-12 text-center">
                    <div class="mb-3 rounded-full bg-base-200/50 p-4 text-base-content/20">
                      <app-icon iconCode="chat_bubble_outline" class="text-3xl" />
                    </div>
                    <p class="text-xs font-medium text-base-content/40">
                      No comments yet. Start the conversation!
                    </p>
                  </div>
                }
              }
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [
    `
      .comment-content ::ng-deep p {
        margin-top: 0.25rem;
        margin-bottom: 0.25rem;
      }
      .comment-content ::ng-deep p:first-child {
        margin-top: 0;
      }
      .comment-content ::ng-deep p:last-child {
        margin-bottom: 0;
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskCommentFeed implements OnInit {
  private readonly commentService = inject(CommentService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly signalRService = inject(TaskTrackerSignalRService);
  private readonly destroyRef = inject(DestroyRef);

  readonly taskId = input.required<number>();
  readonly projectId = input<number | null>(null);

  protected readonly commentsExpanded = signal(false);

  protected readonly comments = signal<TaskComment[]>([]);
  protected readonly sortedComments = computed(() =>
    [...this.comments()].sort((a, b) => b.createdAtUtc - a.createdAtUtc),
  );
  protected readonly isLoading = signal(false);
  protected readonly isAdding = signal(false);
  protected readonly isSaving = signal(false);

  protected readonly newCommentContent = signal<string | JSONContent | null>(null);
  protected readonly editingCommentId = signal<number | null>(null);
  protected readonly editCommentContent = signal<string | JSONContent | null>(null);

  protected currentUser: UserViewModel | null = null;

  ngOnInit() {
    this.loadComments();
    this.currentUserService.getUser().subscribe((user) => {
      this.currentUser = user;
    });

    const unsubscribe = this.signalRService.setupDataEventHandlers({
      onCommentCreated: (event: CommentCreatedEvent) => {
        if (event.taskId === this.taskId()) {
          this.comments.update((comments) => [...comments, event.comment]);
        }
      },
      onCommentUpdated: (event: CommentUpdatedEvent) => {
        if (event.taskId === this.taskId()) {
          this.comments.update((comments) =>
            comments.map((c) => (c.id === event.comment.id ? event.comment : c)),
          );
        }
      },
      onCommentDeleted: (event: CommentDeletedEvent) => {
        if (event.taskId === this.taskId()) {
          this.comments.update((comments) => comments.filter((c) => c.id !== event.comment.id));
        }
      },
    });

    this.destroyRef.onDestroy(() => unsubscribe());
  }

  protected isMyComment(comment: TaskComment): boolean {
    return this.currentUser?.id === comment.author.id;
  }

  protected loadComments() {
    this.isLoading.set(true);
    this.commentService.getComments(this.taskId()).subscribe({
      next: (comments) => {
        this.comments.set(comments);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false),
    });
  }

  protected addComment() {
    const content = this.getContentString(this.newCommentContent());
    if (!content) return;

    this.isAdding.set(true);
    this.commentService.createComment(this.taskId(), content).subscribe({
      next: () => {
        this.newCommentContent.set(null);
        this.isAdding.set(false);
      },
      error: () => this.isAdding.set(false),
    });
  }

  protected startEditing(comment: TaskComment) {
    this.editingCommentId.set(comment.id);
    this.editCommentContent.set(this.parseContent(comment.content));
  }

  protected cancelEditing() {
    this.editingCommentId.set(null);
    this.editCommentContent.set(null);
  }

  protected saveEdit(comment: TaskComment) {
    const content = this.getContentString(this.editCommentContent());
    if (!content) return;

    this.isSaving.set(true);
    this.commentService.updateComment(this.taskId(), comment.id, content).subscribe({
      next: () => {
        this.cancelEditing();
        this.isSaving.set(false);
      },
      error: () => this.isSaving.set(false),
    });
  }

  protected deleteComment(comment: TaskComment) {
    if (!confirm('Are you sure you want to delete this comment?')) return;

    this.commentService.deleteComment(this.taskId(), comment.id).subscribe();
  }

  private getContentString(content: string | JSONContent | null): string | null {
    if (!content) return null;
    if (typeof content === 'string') return content.trim();
    return JSON.stringify(content);
  }

  protected parseContent(content: string): string | JSONContent {
    if (content.startsWith('{')) {
      try {
        return JSON.parse(content);
      } catch {
        return content;
      }
    }
    return content;
  }
}
