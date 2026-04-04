declare module 'shpjs' {
  const shp: (
    input: ArrayBuffer | ArrayBufferView | Record<string, unknown> | string,
  ) => Promise<Record<string, unknown> | Record<string, unknown>[]>;

  export default shp;
}
