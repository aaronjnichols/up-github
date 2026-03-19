export function getTotalPages(totalItems, pageSize) {
  if (totalItems === 0) {
    return 0;
  }

  return Math.ceil(totalItems / pageSize);
}

export function getPageWindow(currentPage, totalPages, windowSize) {
  if (totalPages === 0) {
    return [];
  }

  const visiblePages = Math.min(windowSize, totalPages);
  const halfWindow = Math.floor(visiblePages / 2);
  let start = currentPage - halfWindow;
  let end = start + visiblePages - 1;

  if (start < 1) {
    start = 1;
    end = visiblePages;
  }

  if (end > totalPages) {
    end = totalPages;
    start = totalPages - visiblePages + 1;
  }

  return Array.from({ length: end - start + 1 }, (_, index) => start + index);
}
