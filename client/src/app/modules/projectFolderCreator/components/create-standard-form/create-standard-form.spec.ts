import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CreateStandardFormComponent } from 'app/modules/projectFolderCreator/components/create-standard-form/create-standard-form';
import { FileService } from 'app/modules/projectFolderCreator/services/file.service';
import { FolderService } from 'app/modules/projectFolderCreator/services/folder.service';
import { StandardService } from 'app/modules/projectFolderCreator/services/standard.service';
import { of, throwError } from 'rxjs';
import testProviders from 'test-providers';
import type { MockedObject } from 'vitest';

describe('CreateStandardFormComponent', () => {
  let component: CreateStandardFormComponent;
  let fixture: ComponentFixture<CreateStandardFormComponent>;
  let mockStandardService: Partial<MockedObject<StandardService>>;
  let mockFolderService: Partial<MockedObject<FolderService>>;
  let mockFileService: Partial<MockedObject<FileService>>;

  beforeEach(async () => {
    mockStandardService = {
      create: vi.fn(),
    } as Partial<MockedObject<StandardService>>;
    mockFolderService = {
      create: vi.fn(),
    } as Partial<MockedObject<FolderService>>;
    mockFileService = {
      create: vi.fn(),
    } as Partial<MockedObject<FileService>>;

    await TestBed.configureTestingModule({
      imports: [CreateStandardFormComponent],
      providers: [
        ...testProviders,
        { provide: StandardService, useValue: mockStandardService },
        { provide: FolderService, useValue: mockFolderService },
        { provide: FileService, useValue: mockFileService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CreateStandardFormComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('form validation', () => {
    it('should have invalid form when name is empty', () => {
      expect(component['form'].valid).toBeFalsy();
    });

    it('should have valid form when name is provided', () => {
      component['form'].controls.name.setValue('Test Standard');
      expect(component['form'].valid).toBeTruthy();
    });

    it('should display error message when name is touched and invalid', () => {
      const nameControl = component['form'].controls.name;
      nameControl.markAsTouched();
      fixture.detectChanges();

      const errorElement = fixture.nativeElement.querySelector('.text-error');
      expect(errorElement).toBeTruthy();
      expect(errorElement.textContent).toContain('Standard name is required');
    });

    it('should not display error message when name is valid', () => {
      component['form'].controls.name.setValue('Test Standard');
      component['form'].controls.name.markAsTouched();
      fixture.detectChanges();

      const errorElement = fixture.nativeElement.querySelector('.text-error');
      expect(errorElement).toBeFalsy();
    });
  });

  describe('hierarchy management', () => {
    it('should update folder hierarchy when onHierarchyChange is called', () => {
      const mockHierarchy = {
        name: 'root',
        relativePath: 'root',
        isFile: false,
        children: [],
      };

      component['onHierarchyChange'](mockHierarchy);
      expect(component['folderHierarchy']()).toEqual(mockHierarchy);
    });

    it('should update folder and file counts when onCountsChange is called', () => {
      component['onCountsChange']({ folders: 5, files: 10 });
      expect(component['folderCount']()).toBe(5);
      expect(component['fileCount']()).toBe(10);
    });

    it('should clear hierarchy on reset', () => {
      const mockHierarchy = {
        name: 'root',
        relativePath: 'root',
        isFile: false,
        children: [],
      };

      component['onHierarchyChange'](mockHierarchy);
      component['onCountsChange']({ folders: 5, files: 10 });

      component.reset();

      expect(component['folderHierarchy']()).toBeNull();
      expect(component['folderCount']()).toBe(0);
      expect(component['fileCount']()).toBe(0);
    });
  });

  describe('form submission', () => {
    it('should create standard and emit success when form is valid without hierarchy', async () => {
      const successSpy = vi.fn();
      component.success.subscribe(successSpy);

      mockStandardService.create!.mockReturnValue(of({ id: 1, name: 'Test Standard' }));

      component['form'].controls.name.setValue('Test Standard');
      await component['onSubmit']();

      expect(mockStandardService.create).toHaveBeenCalledWith({ name: 'Test Standard' });
      expect(successSpy).toHaveBeenCalled();
      expect(component['isSubmitting']()).toBe(false);
    });

    it('should not submit when form is invalid', async () => {
      const successSpy = vi.fn();
      component.success.subscribe(successSpy);

      await component['onSubmit']();

      expect(mockStandardService.create).not.toHaveBeenCalled();
      expect(successSpy).not.toHaveBeenCalled();
    });

    it('should set error message when standard creation fails', async () => {
      const errorResponse = new HttpErrorResponse({ error: 'Creation failed' });
      mockStandardService.create!.mockReturnValue(throwError(() => errorResponse));

      component['form'].controls.name.setValue('Test Standard');
      await component['onSubmit']();

      expect(component['errorMessageValue']()).toBe('Creation failed');
      expect(component['isSubmitting']()).toBe(false);
      expect(component['form'].enabled).toBeTruthy();
    });
  });

  describe('cancel', () => {
    it('should emit cancel event when cancel button is clicked', () => {
      const cancelSpy = vi.fn();
      component.cancelled.subscribe(cancelSpy);

      const cancelButton = fixture.nativeElement.querySelector('app-button');
      cancelButton.click();

      expect(cancelSpy).toHaveBeenCalled();
    });
  });

  describe('reset', () => {
    it('should reset form values', () => {
      component['form'].controls.name.setValue('Test Standard');
      component.reset();
      expect(component['form'].controls.name.value).toBeNull();
    });

    it('should reset error message', () => {
      component['errorMessageValue'].set('Test error');
      component.reset();
      expect(component['errorMessageValue']()).toBeNull();
    });
  });

  describe('error message display', () => {
    it('should display error message when errorMessageValue is set', () => {
      component['errorMessageValue'].set('Test error message');
      fixture.detectChanges();

      const errorAlert = fixture.nativeElement.querySelector('.alert-error');
      expect(errorAlert).toBeTruthy();
      expect(errorAlert.textContent).toContain('Test error message');
    });

    it('should clear error message when close button is clicked', () => {
      component['errorMessageValue'].set('Test error message');
      fixture.detectChanges();

      const closeButton = fixture.nativeElement.querySelector('.alert-error app-button');
      closeButton.click();
      fixture.detectChanges();

      expect(component['errorMessageValue']()).toBeNull();
    });
  });

  describe('upload progress', () => {
    it('should display upload progress when uploadProgress signal is set', () => {
      component['uploadProgress'].set('5 / 10 items');
      component['uploadProgressValue'].set(50);
      fixture.detectChanges();

      const progressText = fixture.nativeElement.querySelector(
        '.flex.justify-between.text-sm span:last-child',
      );
      expect(progressText.textContent).toBe('5 / 10 items');

      const progressBar = fixture.nativeElement.querySelector('progress');
      expect(progressBar.value).toBe(50);
    });

    it('should not display upload progress when uploadProgress is null', () => {
      component['uploadProgress'].set(null);
      fixture.detectChanges();

      const progressSection = fixture.nativeElement.querySelector('progress');
      expect(progressSection).toBeFalsy();
    });
  });

  describe('previewTreeNodes', () => {
    it('should return empty array when no hierarchy', () => {
      expect(component['previewTreeNodes']()).toEqual([]);
    });

    it('should convert hierarchy to tree nodes', () => {
      const mockHierarchy = {
        name: 'root',
        relativePath: 'root',
        isFile: false,
        children: [
          {
            name: 'folder1',
            relativePath: 'root/folder1',
            isFile: false,
            children: [],
          },
          {
            name: 'file1.txt',
            relativePath: 'root/file1.txt',
            isFile: true,
            children: [],
          },
        ],
      };

      component['onHierarchyChange'](mockHierarchy);
      const treeNodes = component['previewTreeNodes']();

      expect(treeNodes.length).toBe(2);
      expect(treeNodes[0].data.name).toBe('folder1');
      expect(treeNodes[1].data.name).toBe('file1.txt');
    });

    it('should label files with file icon', () => {
      const mockHierarchy = {
        name: 'root',
        relativePath: 'root',
        isFile: false,
        children: [
          {
            name: 'file.txt',
            relativePath: 'root/file.txt',
            isFile: true,
            children: [],
          },
        ],
      };

      component['onHierarchyChange'](mockHierarchy);
      const treeNodes = component['previewTreeNodes']();

      expect(treeNodes[0].label).toContain('📄');
    });

    it('should label folders with folder icon', () => {
      const mockHierarchy = {
        name: 'root',
        relativePath: 'root',
        isFile: false,
        children: [
          {
            name: 'folder',
            relativePath: 'root/folder',
            isFile: false,
            children: [],
          },
        ],
      };

      component['onHierarchyChange'](mockHierarchy);
      const treeNodes = component['previewTreeNodes']();

      expect(treeNodes[0].label).toContain('📁');
    });
  });
});
