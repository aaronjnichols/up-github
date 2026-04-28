import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DueDiligenceReportPromptProfilesService } from 'app/modules/dueDiligence/services/due-diligence-report-prompt-profiles.service';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
import {
  DueDiligencePromptViewModel,
  DueDiligenceReportPromptProfileViewModel,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-report-prompt-profile';
import { DueDiligenceAdmin } from 'app/modules/dueDiligence/views/admin';
import { of, Subject } from 'rxjs';
import type { MockedObject } from 'vitest';

describe('DueDiligenceAdmin', () => {
  let component: DueDiligenceAdmin;
  let fixture: ComponentFixture<DueDiligenceAdmin>;
  let dueDiligenceReportPromptProfilesService: MockedObject<DueDiligenceReportPromptProfilesService>;

  beforeEach(async () => {
    const dueDiligenceServicesServiceSpy = {
      getAllServices: vi.fn().mockReturnValue(of([])),
    };
    const dueDiligenceReportPromptProfilesServiceSpy = {
      getAllProfiles: vi.fn().mockReturnValue(of([])),
      createProfile: vi.fn(),
      updateProfile: vi.fn(),
      createPrompt: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [DueDiligenceAdmin],
      providers: [
        { provide: DueDiligenceServicesService, useValue: dueDiligenceServicesServiceSpy },
        {
          provide: DueDiligenceReportPromptProfilesService,
          useValue: dueDiligenceReportPromptProfilesServiceSpy,
        },
        provideRouter([]),
      ],
    }).compileComponents();

    dueDiligenceReportPromptProfilesService = TestBed.inject(
      DueDiligenceReportPromptProfilesService,
    ) as MockedObject<DueDiligenceReportPromptProfilesService>;

    fixture = TestBed.createComponent(DueDiligenceAdmin);
    component = fixture.componentInstance;
  });

  it('does not apply a saved prompt response to a newly selected profile', () => {
    const saveResult = new Subject<DueDiligencePromptViewModel>();
    const profileA = createProfile(1, 'A', 'Template A', 'A original');
    const profileB = createProfile(2, 'B', 'Template B', 'B original');
    dueDiligenceReportPromptProfilesService.createPrompt.mockReturnValue(saveResult.asObservable());

    component['profiles'].set([profileA, profileB]);
    component['selectedProfileId'].set(profileA.id);
    component['promptEditors'].set([
      {
        ...profileA.prompts[0],
        draftPrompt: 'A changed',
      },
    ]);

    component['savePrompt']('SYSTEM');
    component['selectProfile'](profileB.id);

    saveResult.next({
      ...profileA.prompts[0],
      id: 101,
      prompt: 'A saved',
      modifiedUtc: 20,
      modifiedBy: 'admin',
    });
    saveResult.complete();

    expect(dueDiligenceReportPromptProfilesService.createPrompt).toHaveBeenCalledWith(1, {
      promptType: 'SYSTEM',
      prompt: 'A changed',
    });
    expect(component['selectedProfileId']()).toBe(2);
    expect(component['promptEditors']()[0]).toMatchObject({
      promptProfileId: 2,
      prompt: 'B original',
      draftPrompt: 'B original',
    });
    expect(component['profiles']().find((profile) => profile.id === 1)?.prompts[0]).toMatchObject({
      promptProfileId: 1,
      prompt: 'A saved',
    });
  });
});

function createProfile(
  id: number,
  code: string,
  name: string,
  prompt: string,
): DueDiligenceReportPromptProfileViewModel {
  return {
    id,
    code,
    name,
    description: `${name} description`,
    isActive: true,
    hasRequiredPrompts: false,
    createdUtc: 0,
    createdBy: 'test',
    modifiedUtc: 0,
    modifiedBy: 'test',
    prompts: [
      {
        id: id * 10,
        promptProfileId: id,
        promptProfileCode: code,
        promptType: 'SYSTEM',
        prompt,
        createdUtc: 0,
        createdBy: 'test',
        modifiedUtc: 0,
        modifiedBy: 'test',
      },
    ],
  };
}
