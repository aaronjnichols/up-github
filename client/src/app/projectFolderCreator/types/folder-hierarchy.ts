export type FolderHierarchyNode = {
  name: string;
  isFile: boolean;
  children: FolderHierarchyNode[];
  relativePath: string;
  fileData?: ArrayBuffer;
};
