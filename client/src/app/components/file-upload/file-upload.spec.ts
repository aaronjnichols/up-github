import { HttpEventType } from '@angular/common/http';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FileUpload } from 'app/components/file-upload/file-upload';
import {
  FileUploadEndpointConfig,
  QueuedUploadFile,
} from 'app/components/file-upload/file-upload.models';

type DataTransferItemWithEntry = {
  getAsFile: () => File | null;
  webkitGetAsEntry?: () => FileSystemEntry | null;
};

type FileSystemEntryLike = {
  fullPath?: string;
  isDirectory: boolean;
  isFile: boolean;
  name: string;
};

type FileSystemFileEntryLike = FileSystemEntryLike & {
  file: (successCallback: (file: File) => void) => void;
};

type FileSystemDirectoryEntryLike = FileSystemEntryLike & {
  createReader: () => {
    readEntries: (successCallback: (entries: FileSystemEntryLike[]) => void) => void;
  };
};

describe('FileUpload', () => {
  let component: FileUpload;
  let fixture: ComponentFixture<FileUpload>;
  let httpTestingController: HttpTestingController;

  const endpoint: FileUploadEndpointConfig = {
    url: '/api/uploads',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FileUpload],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(FileUpload);
    component = fixture.componentInstance;
    httpTestingController = TestBed.inject(HttpTestingController);
    fixture.componentRef.setInput('endpoint', endpoint);
    fixture.detectChanges();
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  it('adds files from the native file input to the queue', async () => {
    const file = new File(['a'], 'alpha.txt', { type: 'text/plain' });
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    Object.defineProperty(input, 'files', {
      configurable: true,
      value: createFileList([file]),
    });

    input.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(getQueue()[0].name).toBe('alpha.txt');
    expect(getQueue()[0].status).toBe('queued');
  });

  it('adds files from drag and drop to the queue', async () => {
    const file = new File(['a'], 'alpha.txt', { type: 'text/plain' });

    await component['onDrop'](createDropEvent([createFileItem(file)]));
    fixture.detectChanges();

    expect(getQueue()[0].name).toBe('alpha.txt');
    expect(getQueue()[0].status).toBe('queued');
  });

  it('adds multiple files from dataTransfer.files during drag and drop', async () => {
    const alpha = new File(['a'], 'alpha.txt', { type: 'text/plain' });
    const beta = new File(['b'], 'beta.txt', { type: 'text/plain' });

    await component['onDrop'](createDropEvent([], [alpha, beta]));
    fixture.detectChanges();

    expect(getQueue()).toHaveLength(2);
    expect(getQueue().map((file) => file.name)).toEqual(['alpha.txt', 'beta.txt']);
  });

  it('flattens folder drops and preserves relative paths', async () => {
    fixture.componentRef.setInput('allowDirectories', true);
    fixture.detectChanges();

    const file = new File(['a'], 'nested.txt', { type: 'text/plain' });
    const directory = createDirectoryEntry('root', [
      createDirectoryEntry('child', [createFileEntry('nested.txt', file)]),
    ]);

    await component['onDrop'](createDropEvent([createDirectoryItem(directory)]));
    fixture.detectChanges();

    expect(getQueue()[0].relativePath).toBe('root/child/nested.txt');
  });

  it('ignores folder drops when directories are not allowed', async () => {
    const file = new File(['a'], 'nested.txt', { type: 'text/plain' });
    const directory = createDirectoryEntry('root', [
      createDirectoryEntry('child', [createFileEntry('nested.txt', file)]),
    ]);

    await component['onDrop'](createDropEvent([createDirectoryItem(directory)]));
    fixture.detectChanges();

    expect(getQueue()).toHaveLength(0);
  });

  it('rejects files that do not match accept rules', async () => {
    fixture.componentRef.setInput('accept', '.pdf');
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    expect(getQueue()[0].status).toBe('rejected');
    expect(getQueue()[0].errorMessage).toBe('File type is not allowed');
  });

  it('rejects files that exceed the max file size', async () => {
    fixture.componentRef.setInput('maxFileSizeBytes', 1);
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([createFileItem(new File(['ab'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    expect(getQueue()[0].status).toBe('rejected');
    expect(getQueue()[0].errorMessage).toContain('maximum size');
  });

  it('rejects files beyond max file count', async () => {
    fixture.componentRef.setInput('maxFiles', 1);
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([
        createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' })),
        createFileItem(new File(['b'], 'beta.txt', { type: 'text/plain' })),
      ]),
    );

    expect(getQueue()[0].status).toBe('queued');
    expect(getQueue()[1].status).toBe('rejected');
    expect(getQueue()[1].errorMessage).toBe('Maximum file count reached');
  });

  it('queues files without uploading in manual mode', async () => {
    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    expect(getQueue()[0].status).toBe('queued');
  });

  it('starts uploading immediately in auto mode', async () => {
    fixture.componentRef.setInput('startMode', 'auto');
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    const request = httpTestingController.expectOne('/api/uploads');
    expect(request.request.method).toBe('POST');
    request.flush({ ok: true });

    expect(getQueue()[0].status).toBe('success');
  });

  it('uploads files per file with the configured field name', async () => {
    fixture.componentRef.setInput('endpoint', {
      url: '/api/uploads',
      fileFieldName: 'file',
    });
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([
        createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' })),
        createFileItem(new File(['b'], 'beta.txt', { type: 'text/plain' })),
      ]),
    );

    component['startUpload']();

    const requests = httpTestingController.match('/api/uploads');
    expect(requests).toHaveLength(2);
    expect((requests[0].request.body as FormData).getAll('file')).toHaveLength(1);
    expect((requests[1].request.body as FormData).getAll('file')).toHaveLength(1);
    requests[0].flush({ id: 1 });
    requests[1].flush({ id: 2 });

    expect(getQueue().every((file) => file.status === 'success')).toBe(true);
  });

  it('uploads files in a single batch when batch mode is all-files', async () => {
    fixture.componentRef.setInput('endpoint', {
      url: '/api/uploads',
      batchMode: 'all-files',
    });
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([
        createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' })),
        createFileItem(new File(['b'], 'beta.txt', { type: 'text/plain' })),
      ]),
    );

    component['startUpload']();

    const request = httpTestingController.expectOne('/api/uploads');
    expect((request.request.body as FormData).getAll('files')).toHaveLength(2);
    request.flush({ ids: [1, 2] });

    expect(getQueue().every((file) => file.status === 'success')).toBe(true);
  });

  it('appends static additional fields to the request body', async () => {
    fixture.componentRef.setInput('endpoint', {
      url: '/api/uploads',
      additionalFields: {
        containerName: 'docs',
      },
    });
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    component['startUpload']();

    const request = httpTestingController.expectOne('/api/uploads');
    expect((request.request.body as FormData).get('containerName')).toBe('docs');
    request.flush({ ok: true });
  });

  it('appends callback additional fields to the request body', async () => {
    fixture.componentRef.setInput('endpoint', {
      url: '/api/uploads',
      additionalFields: (file: QueuedUploadFile) => ({
        path: file.name,
      }),
    });
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    component['startUpload']();

    const request = httpTestingController.expectOne('/api/uploads');
    expect((request.request.body as FormData).get('path')).toBe('alpha.txt');
    request.flush({ ok: true });
  });

  it('updates progress while uploading', async () => {
    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    component['startUpload']();

    const request = httpTestingController.expectOne('/api/uploads');
    request.event({
      type: HttpEventType.UploadProgress,
      loaded: 50,
      total: 100,
    });

    expect(getQueue()[0].progress).toBe(50);

    request.flush({ ok: true });
  });

  it('stores raw response payloads on success', async () => {
    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    component['startUpload']();

    const request = httpTestingController.expectOne('/api/uploads');
    request.flush({ id: 42, uri: 'x' });

    expect(getQueue()[0].response).toEqual({ id: 42, uri: 'x' });
  });

  it('emits failed uploads and marks files as error', async () => {
    let failedFiles: QueuedUploadFile[] = [];
    component.uploadFailed.subscribe((event) => {
      failedFiles = event.files;
    });

    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );

    component['startUpload']();

    const request = httpTestingController.expectOne('/api/uploads');
    request.flush({ message: 'bad' }, { status: 500, statusText: 'Server Error' });

    expect(getQueue()[0].status).toBe('error');
    expect(failedFiles).toHaveLength(1);
  });

  it('removes individual files and clears the queue', async () => {
    await component['onDrop'](
      createDropEvent([
        createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' })),
        createFileItem(new File(['b'], 'beta.txt', { type: 'text/plain' })),
      ]),
    );

    component['removeFile'](getQueue()[0].id);
    expect(getQueue()).toHaveLength(1);

    component['clearFiles']();
    expect(getQueue()).toHaveLength(0);
  });

  it('prevents adding or uploading when disabled', async () => {
    fixture.componentRef.setInput('disabled', true);
    fixture.detectChanges();

    await component['onDrop'](
      createDropEvent([createFileItem(new File(['a'], 'alpha.txt', { type: 'text/plain' }))]),
    );
    component['startUpload']();

    expect(getQueue()).toHaveLength(0);
  });

  function getQueue(): QueuedUploadFile[] {
    return component['queue']();
  }
});

function createDropEvent(items: DataTransferItemWithEntry[], files: File[] = []): DragEvent {
  return {
    preventDefault: () => undefined,
    dataTransfer: {
      files: createFileList(files),
      items: items as unknown as DataTransferItemList,
    } as DataTransfer,
  } as DragEvent;
}

function createFileList(files: File[]): FileList {
  const fileList = {
    length: files.length,
    item: (index: number) => files[index] ?? null,
  } as FileList;

  files.forEach((file, index) => {
    Object.defineProperty(fileList, index, {
      configurable: true,
      enumerable: true,
      value: file,
    });
  });

  return fileList;
}

function createFileItem(file: File): DataTransferItemWithEntry {
  return {
    getAsFile: () => file,
  };
}

function createDirectoryItem(entry: FileSystemDirectoryEntryLike): DataTransferItemWithEntry {
  return {
    getAsFile: () => null,
    webkitGetAsEntry: () => entry as unknown as FileSystemEntry,
  };
}

function createFileEntry(name: string, file: File): FileSystemFileEntryLike {
  return {
    isDirectory: false,
    isFile: true,
    name,
    file: (successCallback) => successCallback(file),
  };
}

function createDirectoryEntry(
  name: string,
  entries: FileSystemEntryLike[],
): FileSystemDirectoryEntryLike {
  return {
    isDirectory: true,
    isFile: false,
    name,
    createReader: () => ({
      readEntries: (() => {
        let hasReturnedEntries = false;
        return (successCallback: (nextEntries: FileSystemEntryLike[]) => void) => {
          if (hasReturnedEntries) {
            successCallback([]);
            return;
          }

          hasReturnedEntries = true;
          successCallback(entries);
        };
      })(),
    }),
  };
}
