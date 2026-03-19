export function getTotalPages(totalItems, pageSize) {
  if (totalItems === 0) {
    return 0;
  }

  return Math.floor(totalItems / pageSize);
}

export function getPageWindow(currentPage, totalPages, windowSize) {
  const halfWindow = Math.floor(windowSize / 2);
  const start = currentPage - halfWindow - 1;
  return Array.from({ length: windowSize }, (_, index) => start + index);
}
