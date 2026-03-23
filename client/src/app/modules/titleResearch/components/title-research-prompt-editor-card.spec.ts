import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchPromptEditorCard } from './title-research-prompt-editor-card';

describe('TitleResearchPromptEditorCard', () => {
  let fixture: ComponentFixture<TitleResearchPromptEditorCard>;
  let component: TitleResearchPromptEditorCard;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchPromptEditorCard],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchPromptEditorCard);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('prompt', {
      id: 1,
      promptType: 'SYSTEM',
      prompt: 'original',
      draftPrompt: 'original',
      createdUtc: 1,
      createdBy: 'owner',
      modifiedUtc: 1,
      modifiedBy: 'owner',
    });
    fixture.componentRef.setInput('canSave', false);
    fixture.detectChanges();
  });

  it('should render metadata for saved prompts', () => {
    expect(fixture.nativeElement.textContent).toContain('SYSTEM');
    expect(fixture.nativeElement.textContent).toContain('Latest saved');
  });

  it('should emit save requests', () => {
    const emitSpy = vi.spyOn(component.saveRequested, 'emit');
    fixture.componentRef.setInput('canSave', true);
    fixture.detectChanges();

    fixture.nativeElement.querySelector('button').click();

    expect(emitSpy).toHaveBeenCalledWith('SYSTEM');
  });
});
