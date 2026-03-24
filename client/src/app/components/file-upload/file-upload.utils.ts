import {
  FileUploadEndpointConfig,
  FileValidationOptions,
  QueuedUploadFile,
  ResolvedUploadFile,
} from './file-upload.models';

type WebkitRelativePathFile = File & {
  webkitRelativePath?: string;
};

type FileSystemEntryLike = {
  fullPath?: string;
  isDirectory: boolean;
  isFile: boolean;
  name: string;
};

type FileSystemFileEntryLike = FileSystemEntryLike & {
  file: (
    successCallback: (file: File) => void,
    errorCallback?: (error: DOMException) => void,
  ) => void;
};

type FileSystemDirectoryEntryLike = FileSystemEntryLike & {
  createReader: () => {
    readEntries: (
      successCallback: (entries: FileSystemEntryLike[]) => void,
      errorCallback?: (error: DOMException) => void,
    ) => void;
  };
};

type DataTransferItemWithEntry = DataTransferItem & {
  webkitGetAsEntry?: () => FileSystemEntryLike | null;
};

export function createQueuedUploadFile(
  file: File,
  relativePath: string | null,
  status: QueuedUploadFile['status'],
  errorMessage: string | null = null,
): QueuedUploadFile {
  return {
    id: crypto.randomUUID(),
    file,
    name: file.name,
    size: file.size,
    type: file.type,
    relativePath,
    progress: 0,
    status,
    errorMessage,
    response: null,
  };
}

export function validateResolvedFile(
  resolvedFile: ResolvedUploadFile,
  options: FileValidationOptions,
): string | null {
  if (options.remainingSlots !== null && options.remainingSlots <= 0) {
    return 'Maximum file count reached';
  }

  if (options.maxFileSizeBytes !== null && resolvedFile.file.size > options.maxFileSizeBytes) {
    return `File exceeds the maximum size of ${formatFileSize(options.maxFileSizeBytes)}`;
  }

  if (options.accept && !isAcceptedFileType(resolvedFile.file, options.accept)) {
    return 'File type is not allowed';
  }

  return null;
}

export function buildUploadFormData(
  files: QueuedUploadFile[],
  endpoint: FileUploadEndpointConfig,
): FormData {
  const formData = new FormData();
  const fileFieldName = endpoint.fileFieldName ?? 'files';
  const additionalFields = endpoint.additionalFields;

  if (typeof additionalFields === 'function') {
    files.forEach((file, index) => {
      formData.append(fileFieldName, file.file, file.name);
      const fields = additionalFields(file, index);
      Object.entries(fields).forEach(([key, value]) => {
        formData.append(key, value);
      });
    });
    return formData;
  }

  files.forEach((file) => {
    formData.append(fileFieldName, file.file, file.name);
  });

  Object.entries(additionalFields ?? {}).forEach(([key, value]) => {
    formData.append(key, value);
  });

  return formData;
}

export async function resolveFilesFromInput(
  fileList: FileList | null,
): Promise<ResolvedUploadFile[]> {
  if (!fileList) {
    return [];
  }

  return Array.from(fileList).map((file) => {
    const webkitRelativePath = (file as WebkitRelativePathFile).webkitRelativePath;
    return {
      file,
      relativePath: webkitRelativePath ? webkitRelativePath : null,
    };
  });
}

export async function resolveFilesFromDropItems(
  items: DataTransferItemList | DataTransferItem[],
  allowDirectories: boolean,
): Promise<ResolvedUploadFile[]> {
  const resolvedFiles: ResolvedUploadFile[] = [];

  for (const item of Array.from(items)) {
    const dataTransferItem = item as DataTransferItemWithEntry;
    const entry = dataTransferItem.webkitGetAsEntry?.();

    if (entry) {
      if (entry.isDirectory) {
        if (!allowDirectories) {
          continue;
        }

        resolvedFiles.push(
          ...(await readDirectoryEntry(entry as unknown as FileSystemDirectoryEntryLike, '')),
        );
        continue;
      }

      if (entry.isFile) {
        const file = await readFileEntry(entry as unknown as FileSystemFileEntryLike);
        resolvedFiles.push({
          file,
          relativePath: trimRelativePath(entry.fullPath ?? file.name),
        });
        continue;
      }
    }

    const file = item.getAsFile();
    if (file) {
      resolvedFiles.push({
        file,
        relativePath: null,
      });
    }
  }

  return resolvedFiles;
}

export async function resolveFilesFromDrop(
  dataTransfer: DataTransfer | null,
): Promise<ResolvedUploadFile[]> {
  return resolveFilesFromDropWithDirectories(dataTransfer, true);
}

export async function resolveFilesFromDropWithDirectories(
  dataTransfer: DataTransfer | null,
  allowDirectories: boolean,
): Promise<ResolvedUploadFile[]> {
  if (!dataTransfer) {
    return [];
  }

  const items = Array.from(dataTransfer.items ?? []);
  if (items.length === 0) {
    return resolveFilesFromInput(dataTransfer.files);
  }

  const hasDirectoryEntry = items.some((item) => {
    const entry = (item as DataTransferItemWithEntry).webkitGetAsEntry?.();
    return entry?.isDirectory === true;
  });

  if (!hasDirectoryEntry) {
    const droppedFiles = await resolveFilesFromInput(dataTransfer.files);
    if (droppedFiles.length > 0) {
      return droppedFiles;
    }
  }

  return resolveFilesFromDropItems(items, allowDirectories);
}

export function formatFileSize(bytes: number): string {
  if (bytes < 1024) {
    return `${bytes} B`;
  }

  if (bytes < 1024 * 1024) {
    return `${Math.round((bytes / 1024) * 10) / 10} KB`;
  }

  if (bytes < 1024 * 1024 * 1024) {
    return `${Math.round((bytes / (1024 * 1024)) * 10) / 10} MB`;
  }

  return `${Math.round((bytes / (1024 * 1024 * 1024)) * 10) / 10} GB`;
}

function isAcceptedFileType(file: File, accept: string): boolean {
  const acceptValues = accept
    .split(',')
    .map((value) => value.trim().toLowerCase())
    .filter((value) => value.length > 0);

  if (acceptValues.length === 0) {
    return true;
  }

  const fileName = file.name.toLowerCase();
  const mimeType = file.type.toLowerCase();

  return acceptValues.some((value) => {
    if (value.startsWith('.')) {
      return fileName.endsWith(value);
    }

    if (value.endsWith('/*')) {
      const prefix = value.slice(0, value.length - 1);
      return mimeType.startsWith(prefix);
    }

    return mimeType === value;
  });
}

async function readDirectoryEntry(
  entry: FileSystemDirectoryEntryLike,
  parentPath: string,
): Promise<ResolvedUploadFile[]> {
  const directoryPath = [parentPath, entry.name].filter((value) => value.length > 0).join('/');
  const entries = await readAllDirectoryEntries(entry);
  const resolvedFiles: ResolvedUploadFile[] = [];

  for (const childEntry of entries) {
    if (childEntry.isDirectory) {
      resolvedFiles.push(
        ...(await readDirectoryEntry(childEntry as FileSystemDirectoryEntryLike, directoryPath)),
      );
      continue;
    }

    const file = await readFileEntry(childEntry as FileSystemFileEntryLike);
    resolvedFiles.push({
      file,
      relativePath: [directoryPath, file.name].filter((value) => value.length > 0).join('/'),
    });
  }

  return resolvedFiles;
}

function readAllDirectoryEntries(
  entry: FileSystemDirectoryEntryLike,
): Promise<FileSystemEntryLike[]> {
  return new Promise((resolve, reject) => {
    const reader = entry.createReader();
    const entries: FileSystemEntryLike[] = [];

    const readEntries = () => {
      reader.readEntries(
        (results) => {
          if (results.length === 0) {
            resolve(entries);
            return;
          }

          entries.push(...results);
          readEntries();
        },
        (error) => reject(error),
      );
    };

    readEntries();
  });
}

function readFileEntry(entry: FileSystemFileEntryLike): Promise<File> {
  return new Promise((resolve, reject) => {
    entry.file(
      (file) => resolve(file),
      (error) => reject(error),
    );
  });
}

function trimRelativePath(path: string): string | null {
  const trimmedPath = path.replace(/^\/+/, '');
  return trimmedPath.length > 0 ? trimmedPath : null;
}
