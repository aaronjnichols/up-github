import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';
import { SupportArticleService } from '../../services/support-article-service';
import { SupportIndex } from './index';

describe('SupportIndex', () => {
  let component: SupportIndex;
  let fixture: ComponentFixture<SupportIndex>;

  const mockArticles = [
    {
      id: 1,
      title: 'Test Article 1',
      summary: 'Test summary 1',
      status: 1,
      slug: 'test-article-1',
      createdAt: Date.now(),
      modifiedAt: Date.now(),
    },
    {
      id: 2,
      title: 'Test Article 2',
      summary: 'Test summary 2',
      status: 1,
      slug: 'test-article-2',
      createdAt: Date.now(),
      modifiedAt: Date.now(),
    },
  ];

  const mockUser = {
    claims: ['SUPPORT_ADMIN'],
    name: 'Test User',
  };

  const mockSupportArticleService = {
    getAll: () => of(mockArticles),
    getPublished: () => of(mockArticles),
    getById: () => of(null),
    create: () => of(null),
    update: () => of(null),
    delete: () => of(null),
  };

  const mockCurrentUserService = {
    getUser: () => of(mockUser),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SupportIndex],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        { provide: SupportArticleService, useValue: mockSupportArticleService },
        { provide: CurrentUserService, useValue: mockCurrentUserService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SupportIndex);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load all articles', () => {
    expect(component.articles().length).toBe(2);
  });

  it('should open article card modal', () => {
    component.openArticleCard(1);
    expect(component.showCardModal()).toBe(true);
    expect(component.selectedArticle()?.id).toBe(1);
  });

  it('should close article card modal', () => {
    component.openArticleCard(1);
    component.closeCardModal();
    expect(component.showCardModal()).toBe(false);
    expect(component.selectedArticle()).toBe(null);
  });
});
